/*
 * BRQCord Installer - window
 * Copyright (c) 2026 BRQCord contributors
 * SPDX-License-Identifier: GPL-3.0-or-later
 */

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace BRQCord
{
    static class Theme
    {
        public static readonly Color Top = Color.FromArgb(46, 22, 74);
        public static readonly Color Bottom = Color.FromArgb(16, 11, 24);
        public static readonly Color Card = Color.FromArgb(34, 24, 48);
        public static readonly Color CardHover = Color.FromArgb(44, 31, 62);
        public static readonly Color Border = Color.FromArgb(62, 46, 86);
        public static readonly Color Purple = Color.FromArgb(150, 96, 230);
        public static readonly Color PurpleDark = Color.FromArgb(98, 52, 170);
        public static readonly Color Text = Color.FromArgb(242, 238, 250);
        public static readonly Color Muted = Color.FromArgb(160, 148, 184);
        public static readonly Color Green = Color.FromArgb(87, 200, 130);
        public static readonly Color Red = Color.FromArgb(222, 72, 96);

        public static GraphicsPath Round(RectangleF r, float radius)
        {
            var d = radius * 2;
            var p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void Smooth(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        }

        public static void DrawText(Graphics g, string text, Font font, Color color, Rectangle r, TextFormatFlags align)
        {
            var flags = align | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis;
            if (text.Any(c => c >= 0x0600 && c <= 0x06FF)) flags |= TextFormatFlags.RightToLeft;
            TextRenderer.DrawText(g, text, font, r, color, flags);
        }
    }

    abstract class FancyControl : Control
    {
        protected bool Hover;

        protected FancyControl()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { Hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { Hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
    }

    class FancyButton : FancyControl
    {
        public Color From, To;
        public bool Outline;

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Theme.Smooth(g);
            var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (var path = Theme.Round(r, 12))
            {
                if (Outline)
                {
                    using (var fill = new SolidBrush(Color.FromArgb(Hover && Enabled ? 40 : 18, From)))
                        g.FillPath(fill, path);
                    using (var pen = new Pen(Color.FromArgb(Enabled ? 210 : 90, From), 1.5f))
                        g.DrawPath(pen, path);
                }
                else
                {
                    var a = Enabled ? (Hover ? ControlPaint.Light(From, 0.12f) : From) : Color.FromArgb(70, 60, 90);
                    var b = Enabled ? (Hover ? ControlPaint.Light(To, 0.12f) : To) : Color.FromArgb(50, 44, 66);
                    using (var fill = new LinearGradientBrush(Rectangle.Round(r), a, b, LinearGradientMode.ForwardDiagonal))
                        g.FillPath(fill, path);
                }
            }
            var color = Outline ? (Enabled ? From : Theme.Muted) : (Enabled ? Color.White : Theme.Muted);
            Theme.DrawText(g, Text, Font, color, ClientRectangle, TextFormatFlags.HorizontalCenter);
        }
    }

    class BranchRow : FancyControl
    {
        public readonly Branch Branch;
        public bool Selected = true;
        public bool Installed;
        readonly Color dot;

        public BranchRow(Branch branch, Color dotColor)
        {
            Branch = branch;
            dot = dotColor;
            Installed = branch.IsInstalled();
            Height = 56;
        }

        protected override void OnClick(EventArgs e)
        {
            if (!Enabled) return;
            Selected = !Selected;
            Invalidate();
            base.OnClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Theme.Smooth(g);
            var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (var path = Theme.Round(r, 12))
            {
                using (var fill = new SolidBrush(Hover ? Theme.CardHover : Theme.Card)) g.FillPath(fill, path);
                using (var pen = new Pen(Selected ? Theme.Purple : Theme.Border, Selected ? 1.6f : 1f)) g.DrawPath(pen, path);
            }

            // Discord branch dot + name (left)
            using (var b = new SolidBrush(dot)) g.FillEllipse(b, 18, Height / 2 - 6, 12, 12);
            using (var font = new Font("Segoe UI Semibold", 11f))
                Theme.DrawText(g, Branch.Name, font, Theme.Text, new Rectangle(40, 0, 200, Height), TextFormatFlags.Left);

            // check circle (right)
            var cx = Width - 40;
            var box = new RectangleF(cx, Height / 2 - 11, 22, 22);
            if (Selected)
            {
                using (var b = new LinearGradientBrush(Rectangle.Round(box), Theme.Purple, Theme.PurpleDark, 45f)) g.FillEllipse(b, box);
                using (var pen = new Pen(Color.White, 2.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    g.DrawLines(pen, new[] { new PointF(cx + 6, Height / 2f), new PointF(cx + 10, Height / 2f + 4), new PointF(cx + 16.5f, Height / 2f - 4) });
            }
            else using (var pen = new Pen(Theme.Border, 1.8f)) g.DrawEllipse(pen, box);

            // status pill (left of the check)
            var text = Installed ? "مثبّت" : "غير مثبّت";
            using (var font = new Font("Segoe UI", 9.5f))
            {
                var size = TextRenderer.MeasureText(text, font);
                var pill = new RectangleF(cx - 16 - size.Width - 20, Height / 2 - 14, size.Width + 20, 28);
                var c = Installed ? Theme.Green : Theme.Muted;
                using (var path = Theme.Round(pill, 14))
                using (var fill = new SolidBrush(Color.FromArgb(38, c)))
                    g.FillPath(fill, path);
                Theme.DrawText(g, text, font, c, Rectangle.Round(pill), TextFormatFlags.HorizontalCenter);
            }
        }
    }

    class ProgressStrip : Control
    {
        readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = 16 };
        float pos;
        bool running;

        public ProgressStrip()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            timer.Tick += (s, e) => { pos = (pos + 0.012f) % 1.4f; Invalidate(); };
        }

        public bool Running
        {
            get { return running; }
            set { running = value; if (value) timer.Start(); else timer.Stop(); Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (!running) return;
            var g = e.Graphics;
            Theme.Smooth(g);
            using (var track = Theme.Round(new RectangleF(0, 0, Width - 1, Height - 1), Height / 2f))
            using (var b = new SolidBrush(Theme.Card)) g.FillPath(b, track);
            var w = Width * 0.35f;
            var x = (pos - 0.35f) * Width;
            var seg = new RectangleF(Math.Max(0, x), 0, Math.Min(w, Width - Math.Max(0, x)) - 1, Height - 1);
            if (seg.Width <= 2) return;
            using (var path = Theme.Round(seg, Height / 2f))
            using (var b = new LinearGradientBrush(new RectangleF(x, 0, w, Height), Theme.PurpleDark, Theme.Purple, 0f))
                g.FillPath(b, path);
        }
    }

    class InstallerWindow : Form
    {
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        const int W = 500;
        readonly Image logo = Image.FromStream(typeof(InstallerWindow).Assembly.GetManifestResourceStream("logo.png"));
        readonly List<BranchRow> rows = new List<BranchRow>();
        readonly FancyButton installButton, uninstallButton;
        readonly ProgressStrip progress;
        readonly Label status;
        int rowsBottom;

        public InstallerWindow()
        {
            Text = "BRQCord Installer";
            ClientSize = new Size(W, 640);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Bottom;
            ForeColor = Theme.Text;
            Font = new Font("Segoe UI", 10f);
            DoubleBuffered = true;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            installButton = new FancyButton { Text = "تثبيت / تحديث", From = Theme.Purple, To = Theme.PurpleDark, Font = new Font("Segoe UI", 12f, FontStyle.Bold) };
            uninstallButton = new FancyButton { Text = "إزالة", From = Theme.Red, Outline = true, Font = new Font("Segoe UI", 11f, FontStyle.Bold) };
            installButton.Click += (s, e) => Run(true);
            uninstallButton.Click += (s, e) => Run(false);
            progress = new ProgressStrip();
            status = new Label { BackColor = Color.Transparent, ForeColor = Theme.Muted, RightToLeft = RightToLeft.Yes, TextAlign = ContentAlignment.TopCenter, Font = new Font("Segoe UI", 9.5f) };
            Controls.AddRange(new Control[] { installButton, uninstallButton, progress, status });

            AddLink("GitHub", "https://github.com/" + Config.Repo);
            if (Config.SupportUrl.Length > 0) AddLink("سيرفر الدعم", Config.SupportUrl);

            BuildRows();
            SetStatus("اختر نسخ ديسكورد اللي تبيها واضغط تثبيت / تحديث", Theme.Muted);
        }

        readonly List<FancyButton> links = new List<FancyButton>();

        void AddLink(string text, string url)
        {
            var b = new FancyButton { Text = text, From = Theme.Purple, Outline = true, Font = new Font("Segoe UI Semibold", 9.5f), Size = new Size(130, 32) };
            b.Click += (s, e) => Process.Start(url);
            links.Add(b);
            Controls.Add(b);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try { var on = 1; DwmSetWindowAttribute(Handle, 20, ref on, 4); } catch { }
        }

        void BuildRows()
        {
            foreach (var r in rows) Controls.Remove(r);
            rows.Clear();
            var colors = new[] { Color.FromArgb(88, 101, 242), Color.FromArgb(73, 166, 255), Color.FromArgb(250, 190, 60) };
            var y = 262;
            for (var i = 0; i < Installer.Branches.Length; i++)
            {
                var b = Installer.Branches[i];
                if (!b.Exists) continue;
                var row = new BranchRow(b, colors[i]) { Location = new Point(28, y), Width = W - 56 };
                rows.Add(row);
                Controls.Add(row);
                y += 64;
            }
            rowsBottom = rows.Count == 0 ? 330 : y;
            LayoutBottom();
            installButton.Enabled = uninstallButton.Enabled = rows.Count > 0;
            Invalidate();
        }

        void LayoutBottom()
        {
            var y = rowsBottom + 10;
            installButton.SetBounds(W - 28 - 270, y, 270, 50);
            uninstallButton.SetBounds(28, y, 160, 50);
            progress.SetBounds(28, y + 64, W - 56, 5);
            status.SetBounds(28, y + 78, W - 56, 56);
            var total = links.Sum(l => l.Width) + (links.Count - 1) * 12;
            var x = (W - total) / 2;
            foreach (var l in links) { l.Location = new Point(x, y + 140); x += l.Width + 12; }
            ClientSize = new Size(W, y + 190);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            var g = e.Graphics;
            Theme.Smooth(g);
            using (var bg = new LinearGradientBrush(ClientRectangle, Theme.Top, Theme.Bottom, LinearGradientMode.Vertical))
                g.FillRectangle(bg, ClientRectangle);

            // glow behind the logo
            using (var glow = new GraphicsPath())
            {
                glow.AddEllipse(W / 2 - 120, -40, 240, 230);
                using (var b = new PathGradientBrush(glow) { CenterColor = Color.FromArgb(120, 150, 96, 230), SurroundColors = new[] { Color.FromArgb(0, 150, 96, 230) } })
                    g.FillPath(b, glow);
            }
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(logo, W / 2 - 54, 22, 108, 108);

            using (var title = new Font("Segoe UI", 24f, FontStyle.Bold))
                Theme.DrawText(g, "BRQCord", title, Theme.Text, new Rectangle(0, 134, W, 46), TextFormatFlags.HorizontalCenter);
            using (var sub = new Font("Segoe UI", 10f))
                Theme.DrawText(g, "مود ديسكورد مبني على Vencord و Equicord", sub, Theme.Muted, new Rectangle(0, 180, W, 24), TextFormatFlags.HorizontalCenter);

            using (var label = new Font("Segoe UI Semibold", 10f))
                Theme.DrawText(g, "اختر نسخ ديسكورد", label, Theme.Muted, new Rectangle(28, 228, W - 56, 26), TextFormatFlags.Right);

            if (rows.Count == 0)
                using (var font = new Font("Segoe UI", 10.5f))
                    Theme.DrawText(g, "ما لقينا ديسكورد على جهازك. ثبّت ديسكورد أول.", font, Theme.Muted, new Rectangle(28, 262, W - 56, 56), TextFormatFlags.HorizontalCenter);
        }

        void SetStatus(string text, Color color)
        {
            if (InvokeRequired) { BeginInvoke(new Action<string, Color>(SetStatus), text, color); return; }
            status.ForeColor = color;
            status.Text = text;
        }

        void Run(bool install)
        {
            var selected = rows.Where(r => r.Selected).Select(r => r.Branch).ToList();
            if (selected.Count == 0) { SetStatus("اختر نسخة ديسكورد وحدة على الأقل.", Theme.Red); return; }

            installButton.Enabled = uninstallButton.Enabled = false;
            foreach (var r in rows) r.Enabled = false;
            progress.Running = true;
            Action<string> log = line => { };

            new Thread(() =>
            {
                try
                {
                    if (install) { SetStatus("جاري تحميل آخر نسخة من BRQCord...", Theme.Muted); Installer.GetMod(log); }
                    foreach (var b in selected)
                    {
                        SetStatus((install ? "جاري التثبيت على " : "جاري الإزالة من ") + b.Name + "...", Theme.Muted);
                        if (install) Installer.Install(b, log); else Installer.Uninstall(b, log);
                    }
                    SetStatus(install ? "تم! BRQCord مثبّت وديسكورد يفتح الحين ✓" : "تم! انشال BRQCord ورجع ديسكورد طبيعي ✓", Theme.Green);
                }
                catch (Exception ex)
                {
                    SetStatus("صار خطأ: " + ex.Message, Theme.Red);
                }
                BeginInvoke(new Action(() =>
                {
                    progress.Running = false;
                    BuildRows();
                }));
            }) { IsBackground = true }.Start();
        }
    }
}
