/*
 * BRQCord Installer
 * Copyright (c) 2026 BRQCord contributors
 * SPDX-License-Identifier: GPL-3.0-or-later
 */

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace BRQCord
{
    class Branch
    {
        public string Name;
        public string Folder;
        public string Exe;
        public string Root { get { return Path.Combine(Installer.LocalAppData, Folder); } }
        public bool Exists { get { return Directory.Exists(Root) && ResourceDirs().Any(); } }

        public IEnumerable<string> ResourceDirs()
        {
            if (!Directory.Exists(Root)) return Enumerable.Empty<string>();
            return Directory.GetDirectories(Root, "app-*")
                .Select(d => Path.Combine(d, "resources"))
                .Where(r => File.Exists(Path.Combine(r, "app.asar")) || File.Exists(Path.Combine(r, "_app.asar")) || Directory.Exists(Path.Combine(r, "app.asar")));
        }

        public bool IsInstalled()
        {
            return ResourceDirs().Any(r =>
            {
                var index = Path.Combine(r, "app.asar", "index.js");
                return File.Exists(index) && File.ReadAllText(index).IndexOf("brqcord.asar", StringComparison.OrdinalIgnoreCase) >= 0;
            });
        }
    }

    static class Installer
    {
        public static string LocalAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        public static string DataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BRQCord");
        public static string AsarPath { get { return Path.Combine(DataDir, "brqcord.asar"); } }
        public static string DownloadUrl { get { return "https://github.com/" + Config.Repo + "/releases/latest/download/brqcord.asar"; } }

        public static readonly Branch[] Branches =
        {
            new Branch { Name = "Discord", Folder = "Discord", Exe = "Discord" },
            new Branch { Name = "Discord PTB", Folder = "DiscordPTB", Exe = "DiscordPTB" },
            new Branch { Name = "Discord Canary", Folder = "DiscordCanary", Exe = "DiscordCanary" }
        };

        public static void GetMod(Action<string> log)
        {
            Directory.CreateDirectory(DataDir);
            var local = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "brqcord.asar");
            if (File.Exists(local))
            {
                log("Using brqcord.asar next to the installer");
                File.Copy(local, AsarPath, true);
                return;
            }

            log("Downloading the latest BRQCord...");
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
            var temp = AsarPath + ".download";
            using (var client = new WebClient())
            {
                client.Headers.Add("User-Agent", "BRQCord-Installer");
                client.DownloadFile(DownloadUrl, temp);
            }
            if (new FileInfo(temp).Length < 100000) throw new Exception("The downloaded file is too small, the release may be missing brqcord.asar.");
            if (File.Exists(AsarPath)) File.Delete(AsarPath);
            File.Move(temp, AsarPath);
        }

        static void CloseDiscord(Branch b, Action<string> log)
        {
            var procs = Process.GetProcessesByName(b.Exe);
            if (procs.Length == 0) return;
            log("Closing " + b.Name + "...");
            foreach (var p in procs) { try { p.Kill(); } catch { } }
            Thread.Sleep(1500);
        }

        static void DeletePath(string path)
        {
            if (Directory.Exists(path)) Directory.Delete(path, true);
            else if (File.Exists(path)) File.Delete(path);
        }

        public static void Install(Branch b, Action<string> log)
        {
            CloseDiscord(b, log);
            var stub = "require(" + JsonString(Path.Combine(AsarPath, "patcher.js")) + ");";
            foreach (var res in b.ResourceDirs())
            {
                var app = Path.Combine(res, "app.asar");
                var original = Path.Combine(res, "_app.asar");
                if (File.Exists(original)) DeletePath(app);
                else if (File.Exists(app)) File.Move(app, original);
                else continue;

                Directory.CreateDirectory(app);
                File.WriteAllText(Path.Combine(app, "package.json"), "{\"name\":\"discord\",\"main\":\"index.js\"}");
                File.WriteAllText(Path.Combine(app, "index.js"), stub);
                log("Patched " + b.Name + " (" + Path.GetFileName(Path.GetDirectoryName(res)) + ")");
            }
            StartDiscord(b);
        }

        public static void Uninstall(Branch b, Action<string> log)
        {
            CloseDiscord(b, log);
            foreach (var res in b.ResourceDirs())
            {
                var original = Path.Combine(res, "_app.asar");
                if (!File.Exists(original)) continue;
                DeletePath(Path.Combine(res, "app.asar"));
                File.Move(original, Path.Combine(res, "app.asar"));
                log("Restored " + b.Name + " (" + Path.GetFileName(Path.GetDirectoryName(res)) + ")");
            }
            StartDiscord(b);
        }

        static void StartDiscord(Branch b)
        {
            var update = Path.Combine(b.Root, "Update.exe");
            if (File.Exists(update)) Process.Start(update, "--processStart " + b.Exe + ".exe");
        }

        static string JsonString(string s)
        {
            return "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
        }
    }

    static class Program
    {
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

        [STAThread]
        static int Main(string[] args)
        {
            if (args.Length == 2 && args[0] == "--screenshot")
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                var window = new InstallerWindow { StartPosition = FormStartPosition.Manual, Location = new Point(-4000, -4000), ShowInTaskbar = false };
                window.Shown += (s, e) =>
                {
                    Application.DoEvents();
                    using (var bmp = new Bitmap(window.Width, window.Height))
                    {
                        window.DrawToBitmap(bmp, new Rectangle(Point.Empty, window.Size));
                        bmp.Save(args[1], System.Drawing.Imaging.ImageFormat.Png);
                    }
                    window.Close();
                };
                Application.Run(window);
                return 0;
            }

            if (args.Length > 0)
            {
                // Command line mode: --install / --uninstall [branch folder, e.g. DiscordPTB]
                if (args[0] != "--install" && args[0] != "--uninstall")
                {
                    Console.WriteLine("Usage: BRQCordInstaller.exe --install|--uninstall [DiscordPTB]");
                    return 2;
                }
                try
                {
                    var install = args[0] == "--install";
                    var branches = Installer.Branches.Where(b => b.Exists && (args.Length < 2 || b.Folder.Equals(args[1], StringComparison.OrdinalIgnoreCase))).ToList();
                    if (install) Installer.GetMod(Console.WriteLine);
                    foreach (var b in branches)
                    {
                        if (install) Installer.Install(b, Console.WriteLine);
                        else Installer.Uninstall(b, Console.WriteLine);
                    }
                    return 0;
                }
                catch (Exception ex)
                {
                    Console.WriteLine("Error: " + ex.Message);
                    return 1;
                }
            }

            try { SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new InstallerWindow());
            return 0;
        }
    }
}
