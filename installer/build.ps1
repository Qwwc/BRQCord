# Builds BRQCord for release: release/brqcord.asar + release/BRQCordInstaller.exe
# Usage: powershell -ExecutionPolicy Bypass -File installer/build.ps1 -Repo owner/BRQCord [-Support https://discord.gg/xxxx]
param([Parameter(Mandatory = $true)][string]$Repo, [string]$Support = "")

$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent
Set-Location $root

pnpm buildStandalone
if ($LASTEXITCODE -ne 0) { throw "pnpm buildStandalone failed" }

$out = Join-Path $root "release"
$obj = Join-Path $PSScriptRoot "obj"
New-Item -ItemType Directory -Force $out, $obj | Out-Null
Copy-Item (Join-Path $root "dist\desktop.asar") (Join-Path $out "brqcord.asar") -Force

# Icon file wrapping the PNG logo (ICO files may contain PNG data directly)
$png = [IO.File]::ReadAllBytes((Join-Path $root "src\brq\assets\brq-logo.png"))
$ico = New-Object IO.MemoryStream
$w = New-Object IO.BinaryWriter($ico)
$w.Write([UInt16]0); $w.Write([UInt16]1); $w.Write([UInt16]1)
$w.Write([byte]0); $w.Write([byte]0); $w.Write([byte]0); $w.Write([byte]0)
$w.Write([UInt16]1); $w.Write([UInt16]32); $w.Write([UInt32]$png.Length); $w.Write([UInt32]22)
$w.Write($png); $w.Flush()
[IO.File]::WriteAllBytes((Join-Path $obj "app.ico"), $ico.ToArray())

Set-Content -Encoding UTF8 (Join-Path $obj "Config.cs") "namespace BRQCord { static class Config { public const string Repo = `"$Repo`"; public const string SupportUrl = `"$Support`"; } }"

$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
& $csc /nologo /target:winexe /optimize+ /codepage:65001 `
    "/out:$out\BRQCordInstaller.exe" "/win32icon:$obj\app.ico" `
    "/resource:$root\src\brq\assets\brq-logo.png,logo.png" `
    /r:System.Windows.Forms.dll /r:System.Drawing.dll `
    (Join-Path $PSScriptRoot "BRQCordInstaller.cs") (Join-Path $PSScriptRoot "InstallerWindow.cs") (Join-Path $obj "Config.cs")
if ($LASTEXITCODE -ne 0) { throw "csc failed" }

Get-ChildItem $out | Select-Object Name, Length
