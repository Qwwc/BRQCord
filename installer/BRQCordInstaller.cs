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

    class MainForm : Form
    {
        static readonly Color Bg = Color.FromArgb(24, 16, 34);
        static readonly Color Card = Color.FromArgb(36, 25, 52);
        static readonly Color Purple = Color.FromArgb(142, 91, 216);
        static readonly Color Muted = Color.FromArgb(170, 160, 190);

        readonly List<CheckBox> boxes = new List<CheckBox>();
        readonly TextBox logBox;
        readonly ProgressBar progress;
        readonly Button installButton, uninstallButton;
        readonly Panel branchPanel;

        public MainForm()
        {
            Text = "BRQCord Installer";
            ClientSize = new Size(520, 600);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Bg;
            ForeColor = Color.White;
            Font = new Font("Segoe UI", 10f);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            var logo = new PictureBox
            {
                Image = Image.FromStream(typeof(MainForm).Assembly.GetManifestResourceStream("logo.png")),
                SizeMode = PictureBoxSizeMode.Zoom,
                Size = new Size(110, 110),
                Location = new Point((520 - 110) / 2, 18),
                BackColor = Color.Transparent
            };
            Controls.Add(logo);

            Controls.Add(CenteredLabel("BRQCord", new Font("Segoe UI", 22f, FontStyle.Bold), Color.White, 132, 44));
            Controls.Add(CenteredLabel("مود ديسكورد مبني على Vencord و Equicord", new Font("Segoe UI", 10f), Muted, 176, 24));

            Controls.Add(new Label { Text = "اختر نسخ ديسكورد:", Location = new Point(24, 214), Size = new Size(472, 24), RightToLeft = RightToLeft.Yes, TextAlign = ContentAlignment.MiddleRight, ForeColor = Muted });

            branchPanel = new Panel { Location = new Point(24, 242), Size = new Size(472, 120), BackColor = Card };
            Controls.Add(branchPanel);

            installButton = MakeButton("تثبيت / تحديث", Purple, new Point(268, 378));
            installButton.Click += (s, e) => Run(true);
            Controls.Add(installButton);

            uninstallButton = MakeButton("إزالة", Color.FromArgb(150, 40, 60), new Point(24, 378));
            uninstallButton.Click += (s, e) => Run(false);
            Controls.Add(uninstallButton);

            progress = new ProgressBar { Location = new Point(24, 436), Size = new Size(472, 8), Style = ProgressBarStyle.Marquee, Visible = false };
            Controls.Add(progress);

            logBox = new TextBox
            {
                Location = new Point(24, 452),
                Size = new Size(472, 104),
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = Card,
                ForeColor = Muted,
                BorderStyle = BorderStyle.None,
                Font = new Font("Consolas", 9f)
            };
            Controls.Add(logBox);

            var link = new LinkLabel { Text = "github.com/" + Config.Repo, Location = new Point(24, 566), Size = new Size(472, 22), TextAlign = ContentAlignment.MiddleCenter, LinkColor = Purple, ActiveLinkColor = Color.White };
            link.LinkClicked += (s, e) => Process.Start("https://github.com/" + Config.Repo);
            Controls.Add(link);

            RefreshBranches();
        }

        static Label CenteredLabel(string text, Font font, Color color, int y, int height)
        {
            return new Label { Text = text, Font = font, ForeColor = color, Location = new Point(0, y), Size = new Size(520, height), TextAlign = ContentAlignment.MiddleCenter, BackColor = Color.Transparent };
        }

        static Button MakeButton(string text, Color color, Point location)
        {
            var b = new Button { Text = text, Location = location, Size = new Size(228, 44), FlatStyle = FlatStyle.Flat, BackColor = color, ForeColor = Color.White, Font = new Font("Segoe UI", 11f, FontStyle.Bold), Cursor = Cursors.Hand };
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = ControlPaint.Light(color, 0.15f);
            return b;
        }

        void RefreshBranches()
        {
            branchPanel.Controls.Clear();
            boxes.Clear();
            var y = 10;
            foreach (var b in Installer.Branches.Where(b => b.Exists))
            {
                var installed = b.IsInstalled();
                var box = new CheckBox
                {
                    Text = b.Name + (installed ? "   ✓ مثبّت عليه BRQCord" : ""),
                    Tag = b,
                    Checked = true,
                    Location = new Point(14, y),
                    Size = new Size(440, 30),
                    ForeColor = installed ? Color.FromArgb(150, 230, 170) : Color.White
                };
                boxes.Add(box);
                branchPanel.Controls.Add(box);
                y += 34;
            }
            if (boxes.Count == 0)
                branchPanel.Controls.Add(new Label { Text = "ما لقينا ديسكورد على جهازك. ثبّت ديسكورد أول.", Location = new Point(14, 44), Size = new Size(440, 30), RightToLeft = RightToLeft.Yes, ForeColor = Muted });
            installButton.Enabled = uninstallButton.Enabled = boxes.Count > 0;
        }

        void Log(string line)
        {
            if (InvokeRequired) { BeginInvoke(new Action<string>(Log), line); return; }
            logBox.AppendText(line + Environment.NewLine);
        }

        void Run(bool install)
        {
            var selected = boxes.Where(b => b.Checked).Select(b => (Branch)b.Tag).ToList();
            if (selected.Count == 0) { Log("Pick at least one Discord."); return; }

            installButton.Enabled = uninstallButton.Enabled = false;
            progress.Visible = true;
            new Thread(() =>
            {
                try
                {
                    if (install) Installer.GetMod(Log);
                    foreach (var b in selected)
                    {
                        if (install) Installer.Install(b, Log);
                        else Installer.Uninstall(b, Log);
                    }
                    Log(install ? "Done! BRQCord is installed. Discord is starting." : "Done! BRQCord was removed.");
                }
                catch (Exception ex)
                {
                    Log("Error: " + ex.Message);
                }
                BeginInvoke(new Action(() => { progress.Visible = false; RefreshBranches(); }));
            }) { IsBackground = true }.Start();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            using (var brush = new LinearGradientBrush(ClientRectangle, Color.FromArgb(44, 22, 70), Bg, LinearGradientMode.Vertical))
                e.Graphics.FillRectangle(brush, ClientRectangle);
        }
    }

    static class Program
    {
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

        [STAThread]
        static int Main(string[] args)
        {
            if (args.Length > 0)
            {
                // Command line mode: --install / --uninstall [branch folder, e.g. DiscordPTB]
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
            Application.Run(new MainForm());
            return 0;
        }
    }
}
