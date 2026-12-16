using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace CoreTuneAlpha
{
    public class TweakItem
    {
        public string Id;
        public string Category;
        public string RuTitle;
        public string RuDesc;
        public string EnTitle;
        public string EnDesc;
        public string UkTitle;
        public string UkDesc;
        public bool Enabled;
        public Action ApplyAction;
    }

    public class OrangeProgressBar : Control
    {
        private float _displayValue = 0f;
        private int _targetValue = 0;
        private Timer animTimer;

        public int Value
        {
            get { return _targetValue; }
            set
            {
                _targetValue = Math.Max(0, Math.Min(100, value));
                if (animTimer != null && !animTimer.Enabled) animTimer.Start();
                Invalidate();
            }
        }

        public OrangeProgressBar()
        {
            Size = new Size(516, 16);
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            animTimer = new Timer { Interval = 16 };
            animTimer.Tick += delegate
            {
                float diff = _targetValue - _displayValue;
                if (Math.Abs(diff) < 0.4f)
                {
                    _displayValue = _targetValue;
                    animTimer.Stop();
                }
                else
                {
                    _displayValue += diff * 0.25f;
                }
                Invalidate();
            };
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && animTimer != null)
            {
                animTimer.Stop();
                animTimer.Dispose();
                animTimer = null;
            }
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Color.FromArgb(14, 14, 17));

            Rectangle track = new Rectangle(0, 0, Width - 1, Height - 1);
            using (SolidBrush bg = new SolidBrush(Color.FromArgb(34, 34, 40)))
            using (Pen border = new Pen(Color.FromArgb(56, 56, 66), 1f))
            {
                g.FillRectangle(bg, track);
                g.DrawRectangle(border, track);
            }

            int fillW = (int)((Width - 2) * (_displayValue / 100.0));
            if (fillW > 0)
            {
                Rectangle fill = new Rectangle(1, 1, fillW, Height - 2);
                using (LinearGradientBrush grad = new LinearGradientBrush(
                    new Point(0, 0), new Point(Math.Max(1, Width), 0),
                    Color.FromArgb(230, 88, 0), Color.FromArgb(255, 148, 42)))
                {
                    g.FillRectangle(grad, fill);
                }
            }
        }
    }

    public class DarkButton : Button
    {
        public Color NormalBack = Color.FromArgb(24, 24, 29);
        public Color HoverBack = Color.FromArgb(34, 34, 41);
        public Color ActiveBack = Color.FromArgb(255, 107, 0);
        public Color NormalFore = Color.FromArgb(242, 242, 246);
        public Color ActiveFore = Color.FromArgb(13, 13, 16);
        public Color BorderCol = Color.FromArgb(46, 46, 56);
        public bool IsAccent = false;
        public bool IsNavSelected = false;

        private bool hovered = false;
        private float hoverAnim = 0f;
        private float pulsePhase = 0f;
        private Timer animTimer;

        public DarkButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            animTimer = new Timer { Interval = 16 };
            animTimer.Tick += delegate
            {
                float target = hovered ? 1f : 0f;
                float diff = target - hoverAnim;
                bool moving = Math.Abs(diff) > 0.02f;
                hoverAnim = moving ? (hoverAnim + diff * 0.24f) : target;

                if (IsNavSelected || IsAccent)
                {
                    pulsePhase += 0.08f;
                    if (pulsePhase > Math.PI * 2) pulsePhase -= (float)(Math.PI * 2);
                    moving = true;
                }

                Invalidate();
                if (!moving && !hovered && !IsNavSelected)
                {
                    animTimer.Stop();
                }
            };
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && animTimer != null)
            {
                animTimer.Stop();
                animTimer.Dispose();
                animTimer = null;
            }
            base.Dispose(disposing);
        }

        private static Color LerpColor(Color a, Color b, float t)
        {
            t = Math.Max(0f, Math.Min(1f, t));
            return Color.FromArgb(
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t)
            );
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            hovered = true;
            if (animTimer != null && !animTimer.Enabled) animTimer.Start();
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hovered = false;
            if (animTimer != null && !animTimer.Enabled) animTimer.Start();
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Color.FromArgb(13, 13, 16));

            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
            Color fill = NormalBack;
            Color fg = NormalFore;
            Color border = BorderCol;

            float pulse = (float)(0.5 + 0.5 * Math.Sin(pulsePhase));

            if (IsNavSelected)
            {
                fill = LerpColor(Color.FromArgb(38, 24, 13), Color.FromArgb(52, 31, 15), pulse * 0.6f + hoverAnim * 0.4f);
                fg = Color.FromArgb(255, 118, 18);
                border = Color.FromArgb(255, 107, 0);
            }
            else if (IsAccent)
            {
                Color baseAcc = NormalBack.R > 40 ? NormalBack : ActiveBack;
                Color hiAcc = LerpColor(baseAcc, Color.White, 0.14f + 0.08f * pulse);
                fill = LerpColor(baseAcc, hiAcc, hoverAnim);
                fg = NormalFore.R < 30 ? NormalFore : ActiveFore;
                border = fill;
            }
            else
            {
                fill = LerpColor(NormalBack, HoverBack, hoverAnim);
                border = LerpColor(BorderCol, Color.FromArgb(255, 107, 0), hoverAnim);
            }

            using (GraphicsPath path = RoundedRect(rect, 7))
            using (SolidBrush br = new SolidBrush(fill))
            using (Pen pen = new Pen(border, 1f + hoverAnim * 0.5f))
            {
                g.FillPath(br, path);
                g.DrawPath(pen, path);
            }

            if (IsNavSelected)
            {
                int barH = (int)((Height - 14) * (0.72f + 0.28f * pulse));
                int barY = (Height - barH) / 2;
                using (SolidBrush barBr = new SolidBrush(Color.FromArgb(255, 107, 0)))
                {
                    g.FillRectangle(barBr, 0, barY, 4, barH);
                }
            }
            else if (hoverAnim > 0.05f && !IsAccent)
            {
                int lineW = (int)((Width - 24) * hoverAnim);
                int lineX = (Width - lineW) / 2;
                using (SolidBrush lineBr = new SolidBrush(Color.FromArgb((int)(180 * hoverAnim), 255, 107, 0)))
                {
                    g.FillRectangle(lineBr, lineX, Height - 3, lineW, 2);
                }
            }

            StringFormat sf = new StringFormat
            {
                Alignment = IsNavSelected ? StringAlignment.Near : StringAlignment.Center,
                LineAlignment = StringAlignment.Center,
                Trimming = StringTrimming.EllipsisCharacter
            };

            int shiftX = (int)(hoverAnim * 2.5f);
            Rectangle rText = new Rectangle((IsNavSelected ? 14 : 8) + shiftX, 0, Width - (IsNavSelected ? 22 : 16), Height);
            using (SolidBrush b = new SolidBrush(fg))
            {
                g.DrawString(Text, Font, b, rText, sf);
            }
        }

        private static GraphicsPath RoundedRect(Rectangle r, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int d = radius * 2;
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    public class DarkToggleRow : Control
    {
        public TweakItem Item { get; private set; }
        public string Lang { get; set; }
        public event EventHandler Toggled;
        private bool hovered = false;
        private float knobAnim = 0f;
        private float hoverAnim = 0f;
        private Timer animTimer;

        public DarkToggleRow(TweakItem item, string lang)
        {
            Item = item;
            Lang = lang;
            knobAnim = item.Enabled ? 1f : 0f;
            Size = new Size(710, 54);
            Margin = new Padding(0, 0, 0, 7);
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

            animTimer = new Timer { Interval = 16 };
            animTimer.Tick += delegate
            {
                float targetKnob = Item.Enabled ? 1f : 0f;
                float targetHov = hovered ? 1f : 0f;
                float dk = targetKnob - knobAnim;
                float dh = targetHov - hoverAnim;

                bool busy = false;
                if (Math.Abs(dk) > 0.02f) { knobAnim += dk * 0.28f; busy = true; } else knobAnim = targetKnob;
                if (Math.Abs(dh) > 0.02f) { hoverAnim += dh * 0.24f; busy = true; } else hoverAnim = targetHov;

                Invalidate();
                if (!busy) animTimer.Stop();
            };
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && animTimer != null)
            {
                animTimer.Stop();
                animTimer.Dispose();
                animTimer = null;
            }
            base.Dispose(disposing);
        }

        private static Color LerpColor(Color a, Color b, float t)
        {
            t = Math.Max(0f, Math.Min(1f, t));
            return Color.FromArgb(
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t)
            );
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            hovered = true;
            if (animTimer != null && !animTimer.Enabled) animTimer.Start();
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hovered = false;
            if (animTimer != null && !animTimer.Enabled) animTimer.Start();
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnClick(EventArgs e)
        {
            Item.Enabled = !Item.Enabled;
            if (animTimer != null && !animTimer.Enabled) animTimer.Start();
            Invalidate();
            if (Toggled != null) Toggled(this, e);
            base.OnClick(e);
        }

        private string GetTitle()
        {
            if (Lang == "EN") return Item.EnTitle;
            if (Lang == "UK") return Item.UkTitle;
            return Item.RuTitle;
        }

        private string GetDesc()
        {
            if (Lang == "EN") return Item.EnDesc;
            if (Lang == "UK") return Item.UkDesc;
            return Item.RuDesc;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Color.FromArgb(13, 13, 16));

            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
            Color cardBg = LerpColor(Color.FromArgb(24, 24, 29), Color.FromArgb(32, 32, 39), hoverAnim);
            Color activeBorder = Color.FromArgb(190, 86, 14);
            Color idleBorder = LerpColor(Color.FromArgb(42, 42, 50), Color.FromArgb(88, 88, 100), hoverAnim);
            Color borderCol = LerpColor(idleBorder, activeBorder, knobAnim);

            using (GraphicsPath gp = RoundPath(rect, 7))
            using (SolidBrush br = new SolidBrush(cardBg))
            using (Pen pn = new Pen(borderCol, 1f))
            {
                g.FillPath(br, gp);
                g.DrawPath(pn, gp);
            }

            int swW = 42;
            int swH = 21;
            int swX = Width - swW - 15;
            int swY = (Height - swH) / 2;
            Rectangle swRect = new Rectangle(swX, swY, swW, swH);

            Color pillCol = LerpColor(Color.FromArgb(52, 52, 60), Color.FromArgb(255, 107, 0), knobAnim);
            using (GraphicsPath pillPath = RoundPath(swRect, swH / 2))
            using (SolidBrush pillBr = new SolidBrush(pillCol))
            {
                g.FillPath(pillBr, pillPath);
            }

            int knobSize = swH - 6;
            int minX = swX + 3;
            int maxX = swX + swW - knobSize - 3;
            int knobX = (int)(minX + (maxX - minX) * knobAnim);
            int knobY = swY + 3;
            Color knobCol = LerpColor(Color.FromArgb(220, 220, 228), Color.FromArgb(13, 13, 16), knobAnim);
            using (SolidBrush knobBr = new SolidBrush(knobCol))
            {
                g.FillEllipse(knobBr, knobX, knobY, knobSize, knobSize);
            }

            using (Font fTitle = new Font("Segoe UI", 9.4f, FontStyle.Bold))
            using (Font fDesc = new Font("Segoe UI", 8.0f, FontStyle.Regular))
            using (SolidBrush bTitle = new SolidBrush(Color.FromArgb(242, 242, 246)))
            using (SolidBrush bDesc = new SolidBrush(Color.FromArgb(152, 152, 164)))
            {
                g.DrawString(GetTitle() ?? "", fTitle, bTitle, new RectangleF(13, 7, Width - swW - 36, 21));
                g.DrawString(GetDesc() ?? "", fDesc, bDesc, new RectangleF(13, 28, Width - swW - 36, 19));
            }
        }

        private static GraphicsPath RoundPath(Rectangle r, int rad)
        {
            GraphicsPath p = new GraphicsPath();
            int d = rad * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }

    public class DarkRadioRow : Control
    {
        public string LabelText { get; set; }
        public bool Selected { get; set; }
        public event EventHandler SelectedChanged;
        private bool hovered = false;
        private float selAnim = 0f;
        private Timer animTimer;

        public DarkRadioRow(string text, bool selected)
        {
            LabelText = text;
            Selected = selected;
            selAnim = selected ? 1f : 0f;
            Size = new Size(660, 29);
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

            animTimer = new Timer { Interval = 16 };
            animTimer.Tick += delegate
            {
                float target = Selected ? 1f : 0f;
                float diff = target - selAnim;
                if (Math.Abs(diff) < 0.02f)
                {
                    selAnim = target;
                    animTimer.Stop();
                }
                else
                {
                    selAnim += diff * 0.28f;
                }
                Invalidate();
            };
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && animTimer != null)
            {
                animTimer.Stop();
                animTimer.Dispose();
                animTimer = null;
            }
            base.Dispose(disposing);
        }

        protected override void OnMouseEnter(EventArgs e) { hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovered = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnClick(EventArgs e)
        {
            if (!Selected)
            {
                Selected = true;
                if (animTimer != null && !animTimer.Enabled) animTimer.Start();
                Invalidate();
                if (SelectedChanged != null) SelectedChanged(this, e);
            }
            base.OnClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Color.FromArgb(24, 24, 29));

            if (animTimer != null && !animTimer.Enabled)
            {
                float target = Selected ? 1f : 0f;
                if (Math.Abs(target - selAnim) > 0.02f) animTimer.Start();
            }

            int rSize = 15;
            int rx = 4;
            int ry = (Height - rSize) / 2;

            Color ringCol = Selected ? Color.FromArgb(255, 107, 0) : (hovered ? Color.FromArgb(190, 190, 200) : Color.FromArgb(110, 110, 120));
            using (Pen pn = new Pen(ringCol, 1.8f))
            {
                g.DrawEllipse(pn, rx, ry, rSize, rSize);
            }

            if (selAnim > 0.02f)
            {
                float maxDot = rSize - 8f;
                float curDot = maxDot * selAnim;
                float cx = rx + rSize / 2f;
                float cy = ry + rSize / 2f;
                using (SolidBrush dotBr = new SolidBrush(Color.FromArgb((int)(255 * Math.Min(1f, selAnim * 1.2f)), 255, 107, 0)))
                {
                    g.FillEllipse(dotBr, cx - curDot / 2f, cy - curDot / 2f, curDot, curDot);
                }
            }

            using (Font f = new Font("Segoe UI", 9.2f, Selected ? FontStyle.Bold : FontStyle.Regular))
            using (SolidBrush b = new SolidBrush(Selected ? Color.FromArgb(255, 130, 28) : Color.FromArgb(230, 230, 236)))
            {
                g.DrawString(LabelText ?? "", f, b, new RectangleF(rx + rSize + 10, 0, Width - rx - rSize - 14, Height), new StringFormat { LineAlignment = StringAlignment.Center });
            }
        }
    }

    public class DarkCoreSlider : Control
    {
        public int Value { get; set; }
        public event EventHandler ValueChanged;
        private bool dragging = false;
        private float displayVal = 100f;
        private Timer animTimer;

        public DarkCoreSlider(int initialVal)
        {
            Value = Math.Max(0, Math.Min(100, initialVal));
            displayVal = Value;
            Size = new Size(660, 28);
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

            animTimer = new Timer { Interval = 16 };
            animTimer.Tick += delegate
            {
                float diff = Value - displayVal;
                if (Math.Abs(diff) < 0.35f)
                {
                    displayVal = Value;
                    animTimer.Stop();
                }
                else
                {
                    displayVal += diff * (dragging ? 0.65f : 0.28f);
                }
                Invalidate();
            };
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && animTimer != null)
            {
                animTimer.Stop();
                animTimer.Dispose();
                animTimer = null;
            }
            base.Dispose(disposing);
        }

        private void UpdateFromX(int x)
        {
            int pad = 10;
            int w = Math.Max(1, Width - pad * 2);
            float ratio = (float)(x - pad) / w;
            ratio = Math.Max(0f, Math.Min(1f, ratio));
            int newVal = (int)Math.Round(ratio * 100f);
            if (newVal != Value)
            {
                Value = newVal;
                if (animTimer != null && !animTimer.Enabled) animTimer.Start();
                Invalidate();
                if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e) { dragging = true; UpdateFromX(e.X); base.OnMouseDown(e); }
        protected override void OnMouseMove(MouseEventArgs e) { if (dragging) UpdateFromX(e.X); base.OnMouseMove(e); }
        protected override void OnMouseUp(MouseEventArgs e) { dragging = false; base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Color.FromArgb(24, 24, 29));

            int pad = 10;
            int trackY = Height / 2 - 3;
            int trackW = Width - pad * 2;

            using (SolidBrush trackBg = new SolidBrush(Color.FromArgb(46, 46, 54)))
            {
                g.FillRectangle(trackBg, pad, trackY, trackW, 6);
            }

            int fillW = (int)((displayVal / 100.0) * trackW);
            using (SolidBrush fillBr = new SolidBrush(Color.FromArgb(255, 107, 0)))
            {
                g.FillRectangle(fillBr, pad, trackY, fillW, 6);
            }

            int thumbX = pad + fillW;
            int thumbY = Height / 2;
            int r = dragging ? 10 : 8;
            using (SolidBrush thumbBr = new SolidBrush(Color.FromArgb(255, 130, 28)))
            using (Pen ring = new Pen(Color.FromArgb(13, 13, 16), 2f))
            {
                g.FillEllipse(thumbBr, thumbX - r, thumbY - r, r * 2, r * 2);
                g.DrawEllipse(ring, thumbX - r, thumbY - r, r * 2, r * 2);
            }
        }
    }

    public class MainForm : Form
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private const int DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1 = 19;
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;

        private readonly Color BgDark = Color.FromArgb(13, 13, 16);
        private readonly Color BgPanel = Color.FromArgb(19, 19, 23);
        private readonly Color BgCard = Color.FromArgb(24, 24, 29);
        private readonly Color AccentOrange = Color.FromArgb(255, 107, 0);
        private readonly Color TextLight = Color.FromArgb(242, 242, 246);
        private readonly Color TextMuted = Color.FromArgb(152, 152, 164);
        private readonly Color OkGreen = Color.FromArgb(46, 160, 67);

        private string currentLang = "RU";
        private string activeTab = "Главная";
        private bool gameModeActive = false;
        private List<string> activityLog = new List<string>();

        private Panel sidebarPanel;
        private Panel contentPanel;
        private Panel bottomBar;
        private Label lblHeaderTitle;
        private Label lblHeaderSub;
        private Label lblRamStat;
        private Label lblProcStat;
        private Label lblPowerStat;
        private Label lblStatusDot;
        private Label lblLangLabel;
        private DarkButton btnLangRu, btnLangEn, btnLangUk;
        private DarkButton btnApplyNow, btnEnableAll, btnDisableAll, btnExportProfile;
        private Timer statsTimer;
        private Timer pulseTimer;
        private float pulseTick = 0f;

        private List<TweakItem> tweaks = new List<TweakItem>();
        private DarkCoreSlider sldCoreParking;
        private Label lblCoreVal;
        private Label lblPlanTitle;
        private DarkRadioRow radPowerMaxPerf, radPowerHighPerf, radPowerBalanced;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private class MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;
            public MEMORYSTATUSEX()
            {
                dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
            }
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GlobalMemoryStatusEx([In, Out] MEMORYSTATUSEX lpBuffer);

        public MainForm()
        {
            LoadSavedLanguage();

            Text = "CORE//TUNE v0.13 ALPHA";
            Size = new Size(1040, 685);
            MinimumSize = new Size(920, 580);
            StartPosition = FormStartPosition.CenterScreen;
            ShowInTaskbar = true;
            WindowState = FormWindowState.Normal;
            BackColor = BgDark;
            ForeColor = TextLight;
            Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);

            ApplyDarkTitleBar();
            LoadIcon();
            InitTweaks();
            BuildLayout();
            ApplyLocalization();
            AddLog(T("Запущен CORE//TUNE v0.13 ALPHA", "CORE//TUNE v0.13 ALPHA started", "Запущено CORE//TUNE v0.13 ALPHA"));
            ShowTab("Главная");
            UpdateLiveStats();

            statsTimer = new Timer { Interval = 1500 };
            statsTimer.Tick += delegate(object s, EventArgs e) { UpdateLiveStats(); };
            statsTimer.Start();

            pulseTimer = new Timer { Interval = 45 };
            pulseTimer.Tick += delegate
            {
                pulseTick += 0.12f;
                if (pulseTick > Math.PI * 2) pulseTick -= (float)(Math.PI * 2);
                if (lblStatusDot != null)
                {
                    float wave = (float)(0.5 + 0.5 * Math.Sin(pulseTick));
                    lblStatusDot.ForeColor = Color.FromArgb(
                        255,
                        (int)(95 + 45 * wave),
                        (int)(0 + 28 * wave)
                    );
                }
            };
            pulseTimer.Start();
        }

        private void AddLog(string msg)
        {
            string line = string.Format("[{0:HH:mm:ss}] {1}", DateTime.Now, msg);
            activityLog.Add(line);
            if (activityLog.Count > 200) activityLog.RemoveAt(0);
        }

        private void LoadSavedLanguage()
        {
            try
            {
                string cfgPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CoreTune", "lang.cfg");
                if (File.Exists(cfgPath))
                {
                    string v = File.ReadAllText(cfgPath).Trim().ToUpperInvariant();
                    if (v == "RU" || v == "EN" || v == "UK") currentLang = v;
                }
            }
            catch { }
        }

        private void SaveLanguage()
        {
            try
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CoreTune");
                Directory.CreateDirectory(dir);
                File.WriteAllText(Path.Combine(dir, "lang.cfg"), currentLang, Encoding.ASCII);
            }
            catch { }
        }

        private void LoadIcon()
        {
            try
            {
                string icoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "CoreTune.ico");
                if (File.Exists(icoPath))
                    this.Icon = new Icon(icoPath);
                else
                    this.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch { }
        }

        private void ApplyDarkTitleBar()
        {
            try
            {
                int useDark = 1;
                DwmSetWindowAttribute(this.Handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref useDark, sizeof(int));
                DwmSetWindowAttribute(this.Handle, DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1, ref useDark, sizeof(int));
            }
            catch { }
        }

        private void SetRegDword(RegistryKey root, string subKey, string name, int value)
        {
            try
            {
                using (RegistryKey k = root.CreateSubKey(subKey))
                {
                    if (k != null) k.SetValue(name, value, RegistryValueKind.DWord);
                }
            }
            catch { }
        }

        private void SetRegString(RegistryKey root, string subKey, string name, string value)
        {
            try
            {
                using (RegistryKey k = root.CreateSubKey(subKey))
                {
                    if (k != null) k.SetValue(name, value, RegistryValueKind.String);
                }
            }
            catch { }
        }

        private void RunDirect(string exe, string args)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(exe, args)
                {
                    CreateNoWindow = true,
                    UseShellExecute = false,
                    WindowStyle = ProcessWindowStyle.Hidden
                };
                using (Process p = Process.Start(psi))
                {
                    if (p != null) p.WaitForExit(8000);
                }
            }
            catch { }
        }

        private void CleanFolderContents(string folderPath)
        {
            try
            {
                if (!Directory.Exists(folderPath)) return;
                foreach (string file in Directory.GetFiles(folderPath))
                {
                    try { File.SetAttributes(file, FileAttributes.Normal); File.Delete(file); } catch { }
                }
                foreach (string dir in Directory.GetDirectories(folderPath))
                {
                    try { Directory.Delete(dir, true); } catch { }
                }
            }
            catch { }
        }

        private void SelectPowerPlanChoice(string mode)
        {
            if (mode == "BALANCED")
            {
                radPowerBalanced.Selected = true;
                radPowerHighPerf.Selected = false;
                radPowerMaxPerf.Selected = false;
                RunDirect("powercfg", "/setactive 381b4222-f694-41f0-9685-ff5bb260df2e");
                AddLog(T("Выбран план питания: Сбалансированная", "Power plan: Balanced", "Обрано план живлення: Збалансована"));
            }
            else if (mode == "HIGH")
            {
                radPowerHighPerf.Selected = true;
                radPowerBalanced.Selected = false;
                radPowerMaxPerf.Selected = false;
                RunDirect("powercfg", "/setactive 8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c");
                AddLog(T("Выбран план питания: Высокая производительность", "Power plan: High Performance", "Обрано план живлення: Висока продуктивність"));
            }
            else
            {
                radPowerMaxPerf.Selected = true;
                radPowerBalanced.Selected = false;
                radPowerHighPerf.Selected = false;
                RunDirect("powercfg", "-duplicatescheme e9a42b02-d5df-448d-aa00-03f14749eb61");
                RunDirect("powercfg", "/setactive e9a42b02-d5df-448d-aa00-03f14749eb61");
                AddLog(T("Выбран план питания: Максимальная производительность", "Power plan: Maximum Performance", "Обрано план живлення: Максимальна продуктивність"));
            }

            radPowerBalanced.Invalidate();
            radPowerHighPerf.Invalidate();
            radPowerMaxPerf.Invalidate();
            UpdateLiveStats();
            if (activeTab == "Главная") ShowTab("Главная");
        }

        private void InitTweaks()
        {
            tweaks.Add(new TweakItem {
                Id = "telemetry", Category = "SYS", Enabled = true,
                RuTitle = "Отключить телеметрию и диагностику Windows", RuDesc = "Устанавливает AllowTelemetry = 0 в политиках сбора данных.",
                EnTitle = "Disable Windows Telemetry & Diagnostics", EnDesc = "Sets AllowTelemetry = 0 in Windows data collection policies.",
                UkTitle = "Вимкнути телеметрію та діагностику Windows", UkDesc = "Встановлює AllowTelemetry = 0 у політиках збору даних.",
                ApplyAction = delegate { SetRegDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\DataCollection", "AllowTelemetry", 0); }
            });

            tweaks.Add(new TweakItem {
                Id = "gamedvr", Category = "SYS", Enabled = true,
                RuTitle = "Отключить GameDVR и фоновый захват экрана", RuDesc = "Отключает GameDVR_Enabled и AllowGameDVR.",
                EnTitle = "Disable GameDVR & Background Capture", EnDesc = "Disables GameDVR_Enabled and AllowGameDVR policies.",
                UkTitle = "Вимкнути GameDVR та фоновий запис екрана", UkDesc = "Вимикає GameDVR_Enabled та AllowGameDVR.",
                ApplyAction = delegate {
                    SetRegDword(Registry.CurrentUser, @"System\GameConfigStore", "GameDVR_Enabled", 0);
                    SetRegDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\GameDVR", "AllowGameDVR", 0);
                }
            });

            tweaks.Add(new TweakItem {
                Id = "mmcss", Category = "SYS", Enabled = true,
                RuTitle = "Приоритет игр в MMCSS (SystemResponsiveness = 0)", RuDesc = "Снижает резерв ресурсов под фоновые задачи мультимедиа.",
                EnTitle = "Boost Games in MMCSS (SystemResponsiveness = 0)", EnDesc = "Reduces background multimedia CPU reservation.",
                UkTitle = "Пріоритет ігор у MMCSS (SystemResponsiveness = 0)", UkDesc = "Зменшує резерв ресурсів під фонові завдання.",
                ApplyAction = delegate { SetRegDword(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", "SystemResponsiveness", 0); }
            });

            tweaks.Add(new TweakItem {
                Id = "sysmain", Category = "SYS", Enabled = false,
                RuTitle = "Отключить службу SysMain (Superfetch)", RuDesc = "Останавливает и отключает фоновую предзагрузку SysMain.",
                EnTitle = "Disable SysMain (Superfetch) Service", EnDesc = "Stops and disables background SysMain prefetching.",
                UkTitle = "Вимкнути службу SysMain (Superfetch)", UkDesc = "Зупиняє та вимикає фонове завантаження SysMain.",
                ApplyAction = delegate { RunDirect("sc", "stop SysMain"); RunDirect("sc", "config SysMain start= disabled"); }
            });

            tweaks.Add(new TweakItem {
                Id = "wsearch", Category = "SYS", Enabled = false,
                RuTitle = "Отключить индексацию поиска (WSearch)", RuDesc = "Останавливает и отключает фоновую индексацию файлов.",
                EnTitle = "Disable Search Indexing (WSearch)", EnDesc = "Stops and disables background Windows Search indexing.",
                UkTitle = "Вимкнути індексацію пошуку (WSearch)", UkDesc = "Зупиняє та вимикає фонову індексацію файлів.",
                ApplyAction = delegate { RunDirect("sc", "stop WSearch"); RunDirect("sc", "config WSearch start= disabled"); }
            });

            tweaks.Add(new TweakItem {
                Id = "hiber", Category = "SYS", Enabled = false,
                RuTitle = "Отключить гибернацию (powercfg -h off)", RuDesc = "Удаляет файл гибернации hiberfil.sys и освобождает место.",
                EnTitle = "Disable Hibernation (powercfg -h off)", EnDesc = "Disables hibernation and frees hiberfil.sys disk space.",
                UkTitle = "Вимкнути гібернацію (powercfg -h off)", UkDesc = "Вимикає гібернацію та звільняє місце на диску.",
                ApplyAction = delegate { RunDirect("powercfg", "-h off"); }
            });

            tweaks.Add(new TweakItem {
                Id = "autoreboot", Category = "SYS", Enabled = true,
                RuTitle = "Отключить автоперезагрузку после обновлений", RuDesc = "Запрещает принудительный рестарт при активном сеансе.",
                EnTitle = "Disable Auto-Restart After Updates", EnDesc = "Prevents forced reboot while a user is logged in.",
                UkTitle = "Вимкнути автоперезавантаження після оновлень", UkDesc = "Забороняє примусовий перезапуск під час роботи.",
                ApplyAction = delegate { SetRegDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU", "NoAutoRebootWithLoggedOnUsers", 1); }
            });

            tweaks.Add(new TweakItem {
                Id = "wersvc", Category = "SYS", Enabled = false,
                RuTitle = "Отключить службу отчетов об ошибках (WerSvc)", RuDesc = "Отключает сбор отчетов об ошибках Windows.",
                EnTitle = "Disable Windows Error Reporting (WerSvc)", EnDesc = "Stops and disables the error reporting service.",
                UkTitle = "Вимкнути службу звітів про помилки (WerSvc)", UkDesc = "Вимикає службу звітів про помилки Windows.",
                ApplyAction = delegate { RunDirect("sc", "stop WerSvc"); RunDirect("sc", "config WerSvc start= disabled"); }
            });

            tweaks.Add(new TweakItem {
                Id = "widgets", Category = "SYS", Enabled = false,
                RuTitle = "Отключить виджеты и ленты новостей", RuDesc = "Отключает панель виджетов через политики системы.",
                EnTitle = "Disable Widgets & News Feeds", EnDesc = "Disables news feeds and widgets via policy.",
                UkTitle = "Вимкнути віджети та стрічки новин", UkDesc = "Вимикає панель віджетів через політики системи.",
                ApplyAction = delegate { SetRegDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Dsh", "AllowNewsAndInterests", 0); }
            });

            tweaks.Add(new TweakItem {
                Id = "cortana", Category = "SYS", Enabled = false,
                RuTitle = "Отключить Cortana и веб-поиск", RuDesc = "Отключает Cortana в политиках Windows Search.",
                EnTitle = "Disable Cortana & Web Search", EnDesc = "Disables Cortana via Windows Search policy.",
                UkTitle = "Вимкнути Cortana та веб-пошук", UkDesc = "Вимикає Cortana у політиках Windows Search.",
                ApplyAction = delegate { SetRegDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\Windows Search", "AllowCortana", 0); }
            });

            tweaks.Add(new TweakItem {
                Id = "remoteass", Category = "SYS", Enabled = true,
                RuTitle = "Отключить удаленную помощь", RuDesc = "Устанавливает fAllowToGetHelp = 0.",
                EnTitle = "Disable Remote Assistance", EnDesc = "Sets fAllowToGetHelp = 0 in Remote Assistance.",
                UkTitle = "Вимкнути віддалену допомогу", UkDesc = "Встановлює fAllowToGetHelp = 0.",
                ApplyAction = delegate { SetRegDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Remote Assistance", "fAllowToGetHelp", 0); }
            });

            tweaks.Add(new TweakItem {
                Id = "classicctx", Category = "SYS", Enabled = false,
                RuTitle = "Классическое контекстное меню (Win 11)", RuDesc = "Включает полное меню по ПКМ без лишнего клика.",
                EnTitle = "Classic Context Menu (Windows 11)", EnDesc = "Restores full right-click context menu.",
                UkTitle = "Класичне контекстне меню (Win 11)", UkDesc = "Повертає повне меню по ПКМ без зайвого кроку.",
                ApplyAction = delegate { SetRegString(Registry.CurrentUser, @"Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32", "", ""); }
            });

            tweaks.Add(new TweakItem {
                Id = "uacnotify", Category = "SYS", Enabled = false,
                RuTitle = "Не затемнять рабочий стол при запросе UAC", RuDesc = "Устанавливает PromptOnSecureDesktop = 0.",
                EnTitle = "Do Not Dim Desktop on UAC Prompt", EnDesc = "Sets PromptOnSecureDesktop = 0.",
                UkTitle = "Не затемнювати робочий стіл при запиті UAC", UkDesc = "Встановлює PromptOnSecureDesktop = 0.",
                ApplyAction = delegate { SetRegDword(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System", "PromptOnSecureDesktop", 0); }
            });

            tweaks.Add(new TweakItem {
                Id = "faststartup", Category = "SYS", Enabled = false,
                RuTitle = "Отключить быстрый запуск (HiberbootEnabled = 0)", RuDesc = "Помогает при проблемах пробуждения драйверов.",
                EnTitle = "Disable Fast Startup (HiberbootEnabled = 0)", EnDesc = "Disables hybrid boot state for cleaner driver init.",
                UkTitle = "Вимкнути швидкий запуск (HiberbootEnabled = 0)", UkDesc = "Вимикає гібридний запуск для коректного старту драйверів.",
                ApplyAction = delegate { SetRegDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager\Power", "HiberbootEnabled", 0); }
            });

            tweaks.Add(new TweakItem {
                Id = "menudelay", Category = "SYS", Enabled = false,
                RuTitle = "Ускорить появление меню (MenuShowDelay = 50)", RuDesc = "Сокращает задержку раскрытия меню интерфейса.",
                EnTitle = "Faster Menu Show Delay (MenuShowDelay = 50)", EnDesc = "Reduces UI menu pop-up delay to 50 ms.",
                UkTitle = "Прискорити появу меню (MenuShowDelay = 50)", UkDesc = "Зменшує затримку відкриття меню інтерфейсу.",
                ApplyAction = delegate { SetRegString(Registry.CurrentUser, @"Control Panel\Desktop", "MenuShowDelay", "50"); }
            });

            tweaks.Add(new TweakItem {
                Id = "diagtrack", Category = "SYS", Enabled = false,
                RuTitle = "Отключить службу Connected User Experiences (DiagTrack)", RuDesc = "Останавливает и отключает службу телеметрии DiagTrack.",
                EnTitle = "Disable DiagTrack Telemetry Service", EnDesc = "Stops and disables Connected User Experiences service.",
                UkTitle = "Вимкнути службу телеметрії (DiagTrack)", UkDesc = "Зупиняє та вимикає службу DiagTrack.",
                ApplyAction = delegate { RunDirect("sc", "stop DiagTrack"); RunDirect("sc", "config DiagTrack start= disabled"); }
            });

            tweaks.Add(new TweakItem {
                Id = "timerres", Category = "CPU", Enabled = true,
                RuTitle = "Точный таймер (GlobalTimerResolutionRequests = 1)", RuDesc = "Включает поддержку точного системного таймера.",
                EnTitle = "High-Resolution Timer (GlobalTimerResolutionRequests = 1)", EnDesc = "Enables global timer resolution requests.",
                UkTitle = "Точний таймер (GlobalTimerResolutionRequests = 1)", UkDesc = "Вмикає підтримку точного системного таймера.",
                ApplyAction = delegate { SetRegDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager\kernel", "GlobalTimerResolutionRequests", 1); }
            });

            tweaks.Add(new TweakItem {
                Id = "cstates", Category = "CPU", Enabled = true,
                RuTitle = "Отключить глубокий сон CPU (idledisable = 1)", RuDesc = "Снижает задержки пробуждения ядер в активном плане.",
                EnTitle = "Disable CPU Deep Idle States (idledisable = 1)", EnDesc = "Reduces core wake-up latency in active power plan.",
                UkTitle = "Вимкнути глибокий сон CPU (idledisable = 1)", UkDesc = "Зменшує затримки пробудження ядер в активному плані.",
                ApplyAction = delegate { RunDirect("powercfg", "/setacvalueindex scheme_current sub_processor idledisable 1"); RunDirect("powercfg", "/setactive scheme_current"); }
            });

            tweaks.Add(new TweakItem {
                Id = "powerthrottle", Category = "CPU", Enabled = true,
                RuTitle = "Отключить Power Throttling (PowerThrottlingOff = 1)", RuDesc = "Запрещает системе урезать фоновые и игровые потоки.",
                EnTitle = "Disable Power Throttling (PowerThrottlingOff = 1)", EnDesc = "Disables OS power throttling on threads.",
                UkTitle = "Вимкнути Power Throttling (PowerThrottlingOff = 1)", UkDesc = "Забороняє системі обмежувати потоки живленням.",
                ApplyAction = delegate { SetRegDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Power\PowerThrottling", "PowerThrottlingOff", 1); }
            });

            tweaks.Add(new TweakItem {
                Id = "perfboost", Category = "CPU", Enabled = false,
                RuTitle = "Агрессивный буст частоты CPU (perfboostmode = 2)", RuDesc = "Удерживает повышенный буст частоты при нагрузке.",
                EnTitle = "Aggressive CPU Frequency Boost (perfboostmode = 2)", EnDesc = "Sets aggressive boost mode in active power plan.",
                UkTitle = "Агресивний буст частоти CPU (perfboostmode = 2)", UkDesc = "Утримує підвищений буст частоти під навантаженням.",
                ApplyAction = delegate { RunDirect("powercfg", "/setacvalueindex scheme_current sub_processor perfboostmode 2"); RunDirect("powercfg", "/setactive scheme_current"); }
            });

            tweaks.Add(new TweakItem {
                Id = "usbsuspend", Category = "CPU", Enabled = true,
                RuTitle = "Отключить автоотключение USB-портов", RuDesc = "Убирает задержки отклика мыши, геймпада и периферии.",
                EnTitle = "Disable USB Selective Suspend", EnDesc = "Prevents USB ports from suspending input devices.",
                UkTitle = "Вимкнути автовимкнення USB-портів", UkDesc = "Прибирає затримки відгуку миші, геймпада та пристроїв.",
                ApplyAction = delegate { RunDirect("powercfg", "/setacvalueindex scheme_current 2a737441-1930-4402-8d77-b2bebba308a3 48e6b7a6-50f5-4782-a5d4-53bb8f07e226 0"); RunDirect("powercfg", "/setactive scheme_current"); }
            });

            tweaks.Add(new TweakItem {
                Id = "pcieaspm", Category = "CPU", Enabled = false,
                RuTitle = "Отключить энергосбережение шины PCIe (ASPM)", RuDesc = "Снижает латентность шины PCIe в активном плане.",
                EnTitle = "Disable PCIe Link State Power Management", EnDesc = "Sets PCIe ASPM to Off in active power scheme.",
                UkTitle = "Вимкнути енергозбереження шини PCIe (ASPM)", UkDesc = "Зменшує затримку шини PCIe в активному плані.",
                ApplyAction = delegate { RunDirect("powercfg", "/setacvalueindex scheme_current ee12fa90-b602-4237-a8b9-540839006bc9 ee12fa90-b602-4237-a8b9-540839006bc9 0"); RunDirect("powercfg", "/setactive scheme_current"); }
            });

            tweaks.Add(new TweakItem {
                Id = "nomonoff", Category = "CPU", Enabled = false,
                RuTitle = "Не отключать экран по таймеру (AC)", RuDesc = "Устанавливает таймаут отключения экрана в 0.",
                EnTitle = "Never Turn Off Display (AC)", EnDesc = "Sets AC monitor timeout to 0 minutes.",
                UkTitle = "Не вимикати екран за таймером (AC)", UkDesc = "Встановлює таймаут вимкнення екрана у 0.",
                ApplyAction = delegate { RunDirect("powercfg", "/change monitor-timeout-ac 0"); }
            });

            tweaks.Add(new TweakItem {
                Id = "nosleep", Category = "CPU", Enabled = false,
                RuTitle = "Не переводить ПК в сон по таймеру (AC)", RuDesc = "Устанавливает таймаут сна в 0.",
                EnTitle = "Never Put PC to Sleep (AC)", EnDesc = "Sets AC standby timeout to 0 minutes.",
                UkTitle = "Не переводити ПК у сон за таймером (AC)", UkDesc = "Встановлює таймаут сну у 0.",
                ApplyAction = delegate { RunDirect("powercfg", "/change standby-timeout-ac 0"); }
            });

            tweaks.Add(new TweakItem {
                Id = "minproc100", Category = "CPU", Enabled = false,
                RuTitle = "Минимальное состояние CPU 100% (AC)", RuDesc = "Удерживает 100% минимальный порог CPU в активном плане.",
                EnTitle = "Minimum Processor State 100% (AC)", EnDesc = "Sets AC minimum processor state to 100%.",
                UkTitle = "Мінімальний стан CPU 100% (AC)", UkDesc = "Встановлює мінімальний стан CPU 100% у мережі.",
                ApplyAction = delegate { RunDirect("powercfg", "/setacvalueindex scheme_current sub_processor PROCTHROTTLEMIN 100"); RunDirect("powercfg", "/setactive scheme_current"); }
            });

            tweaks.Add(new TweakItem {
                Id = "nagle", Category = "NET", Enabled = true,
                RuTitle = "Отключить алгоритм Нейгла (TcpNoDelay / TcpAckFrequency)", RuDesc = "Убирает задержку накопления мелких TCP-пакетов.",
                EnTitle = "Disable Nagle's Algorithm (TcpNoDelay / TcpAckFrequency)", EnDesc = "Reduces small TCP packet batching latency.",
                UkTitle = "Вимкнути алгоритм Нейгла (TcpNoDelay / TcpAckFrequency)", UkDesc = "Прибирає затримку накопичення малих TCP-пакетів.",
                ApplyAction = delegate {
                    SetRegDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters", "TcpAckFrequency", 1);
                    SetRegDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters", "TCPNoDelay", 1);
                }
            });

            tweaks.Add(new TweakItem {
                Id = "netthrottle", Category = "NET", Enabled = true,
                RuTitle = "Снять ограничение сети (NetworkThrottlingIndex)", RuDesc = "Выставляет NetworkThrottlingIndex в максимальное значение.",
                EnTitle = "Remove Network Throttling (NetworkThrottlingIndex)", EnDesc = "Sets NetworkThrottlingIndex to maximum allowed DWORD.",
                UkTitle = "Зняти обмеження мережі (NetworkThrottlingIndex)", UkDesc = "Встановлює NetworkThrottlingIndex у максимальне значення.",
                ApplyAction = delegate {
                    try
                    {
                        using (RegistryKey k = Registry.LocalMachine.CreateSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile"))
                        {
                            if (k != null) k.SetValue("NetworkThrottlingIndex", unchecked((int)0xFFFFFFFF), RegistryValueKind.DWord);
                        }
                    }
                    catch { }
                }
            });

            tweaks.Add(new TweakItem {
                Id = "tcpwin", Category = "NET", Enabled = true,
                RuTitle = "Автонастройка TCP-окна (autotuninglevel=normal)", RuDesc = "Стабилизирует пропускную способность TCP-соединений.",
                EnTitle = "TCP Window Auto-Tuning (autotuninglevel=normal)", EnDesc = "Sets TCP global autotuninglevel to normal.",
                UkTitle = "Автонастройка TCP-вікна (autotuninglevel=normal)", UkDesc = "Стабілізує пропускну здатність TCP-з'єднань.",
                ApplyAction = delegate { RunDirect("netsh", "int tcp set global autotuninglevel=normal"); }
            });

            tweaks.Add(new TweakItem {
                Id = "dnsflush", Category = "NET", Enabled = true,
                RuTitle = "Сбросить кэш DNS (ipconfig /flushdns)", RuDesc = "Очищает локальный кэш доменных имен.",
                EnTitle = "Flush DNS Resolver Cache (ipconfig /flushdns)", EnDesc = "Clears stale local DNS cache entries.",
                UkTitle = "Очистити кеш DNS (ipconfig /flushdns)", UkDesc = "Очищає локальний кеш доменних імен.",
                ApplyAction = delegate { RunDirect("ipconfig", "/flushdns"); }
            });

            tweaks.Add(new TweakItem {
                Id = "teredo", Category = "NET", Enabled = false,
                RuTitle = "Отключить туннелирование Teredo", RuDesc = "Отключает виртуальный интерфейс Teredo.",
                EnTitle = "Disable Teredo Tunneling", EnDesc = "Disables the Teredo network interface.",
                UkTitle = "Вимкнути тунелювання Teredo", UkDesc = "Вимикає віртуальний інтерфейс Teredo.",
                ApplyAction = delegate { RunDirect("netsh", "interface teredo set state disabled"); }
            });

            tweaks.Add(new TweakItem {
                Id = "ipv6tun", Category = "NET", Enabled = false,
                RuTitle = "Отключить туннели 6to4 и ISATAP", RuDesc = "Отключает устаревшие туннельные интерфейсы.",
                EnTitle = "Disable 6to4 & ISATAP Tunnels", EnDesc = "Disables legacy 6to4 and ISATAP interfaces.",
                UkTitle = "Вимкнути тунелі 6to4 та ISATAP", UkDesc = "Вимикає застарілі тунельні інтерфейси.",
                ApplyAction = delegate { RunDirect("netsh", "interface 6to4 set state disabled"); RunDirect("netsh", "interface isatap set state disabled"); }
            });

            tweaks.Add(new TweakItem {
                Id = "delivopt", Category = "NET", Enabled = true,
                RuTitle = "Отключить раздачу обновлений P2P (DODownloadMode = 0)", RuDesc = "Запрещает раздачу обновлений другим ПК в сети.",
                EnTitle = "Disable P2P Update Delivery (DODownloadMode = 0)", EnDesc = "Disables peer-to-peer Windows update sharing.",
                UkTitle = "Вимкнути роздачу оновлень P2P (DODownloadMode = 0)", UkDesc = "Забороняє роздачу оновлень іншим ПК у мережі.",
                ApplyAction = delegate { SetRegDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\DeliveryOptimization", "DODownloadMode", 0); }
            });

            tweaks.Add(new TweakItem {
                Id = "arpflush", Category = "NET", Enabled = false,
                RuTitle = "Очистить таблицу ARP и кэш DNS", RuDesc = "Обновляет ARP-записи сетевого интерфейса.",
                EnTitle = "Clear ARP Table & Flush DNS", EnDesc = "Clears ARP cache and flushes DNS.",
                UkTitle = "Очистити таблицю ARP та кеш DNS", UkDesc = "Оновлює ARP-записи мережевого інтерфейсу.",
                ApplyAction = delegate { RunDirect("arp", "-d *"); RunDirect("ipconfig", "/flushdns"); }
            });

            tweaks.Add(new TweakItem {
                Id = "cl_temp", Category = "CLN", Enabled = true,
                RuTitle = "Очистить пользовательский кэш (%TEMP%)", RuDesc = "Удаляет временные файлы текущего пользователя.",
                EnTitle = "Clean User Temp Folder (%TEMP%)", EnDesc = "Deletes temporary files in current user temp.",
                UkTitle = "Очистити користувацький кеш (%TEMP%)", UkDesc = "Видаляє тимчасові файли поточного користувача.",
                ApplyAction = delegate { CleanFolderContents(Path.GetTempPath()); }
            });

            tweaks.Add(new TweakItem {
                Id = "cl_wintemp", Category = "CLN", Enabled = true,
                RuTitle = "Очистить системные временные файлы (Windows\\Temp)", RuDesc = "Удаляет временные файлы из C:\\Windows\\Temp.",
                EnTitle = "Clean System Temp (C:\\Windows\\Temp)", EnDesc = "Deletes old files inside Windows Temp.",
                UkTitle = "Очистити системні тимчасові файли (Windows\\Temp)", UkDesc = "Видаляє тимчасові файли з C:\\Windows\\Temp.",
                ApplyAction = delegate { CleanFolderContents(@"C:\Windows\Temp"); }
            });

            tweaks.Add(new TweakItem {
                Id = "cl_prefetch", Category = "CLN", Enabled = false,
                RuTitle = "Очистить кэш предзагрузки (C:\\Windows\\Prefetch)", RuDesc = "Удаляет старые файлы предзагрузки.",
                EnTitle = "Clean Prefetch Cache (C:\\Windows\\Prefetch)", EnDesc = "Clears application prefetch files.",
                UkTitle = "Очистити кеш попереднього завантаження (Prefetch)", UkDesc = "Видаляє старі файли попереднього завантаження.",
                ApplyAction = delegate { CleanFolderContents(@"C:\Windows\Prefetch"); }
            });

            tweaks.Add(new TweakItem {
                Id = "cl_shaders", Category = "CLN", Enabled = true,
                RuTitle = "Очистить кэш шейдеров DirectX (D3DSCache)", RuDesc = "Очищает кэш шейдеров в AppData\\Local.",
                EnTitle = "Clean DirectX Shader Cache (D3DSCache)", EnDesc = "Clears DirectX shader cache files.",
                UkTitle = "Очистити кеш шейдерів DirectX (D3DSCache)", UkDesc = "Очищає кеш шейдерів у AppData\\Local.",
                ApplyAction = delegate { CleanFolderContents(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "D3DSCache")); }
            });

            tweaks.Add(new TweakItem {
                Id = "cl_dumps", Category = "CLN", Enabled = false,
                RuTitle = "Удалить дампы ошибок (CrashDumps)", RuDesc = "Очищает сохраненные дампы сбоев приложений.",
                EnTitle = "Delete Crash Dumps (CrashDumps)", EnDesc = "Removes application crash dump files.",
                UkTitle = "Видалити дампи помилок (CrashDumps)", UkDesc = "Очищає збережені дампи збоїв програм.",
                ApplyAction = delegate { CleanFolderContents(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CrashDumps")); }
            });

            tweaks.Add(new TweakItem {
                Id = "cl_wudl", Category = "CLN", Enabled = false,
                RuTitle = "Очистить кэш загруженных обновлений", RuDesc = "Очищает SoftwareDistribution\\Download.",
                EnTitle = "Clean Windows Update Downloads", EnDesc = "Clears SoftwareDistribution\\Download cache.",
                UkTitle = "Очистити кеш завантажених оновлень", UkDesc = "Очищає SoftwareDistribution\\Download.",
                ApplyAction = delegate { CleanFolderContents(@"C:\Windows\SoftwareDistribution\Download"); }
            });

            tweaks.Add(new TweakItem {
                Id = "cl_thumbs", Category = "CLN", Enabled = false,
                RuTitle = "Очистить кэш эскизов Проводника", RuDesc = "Удаляет файлы thumbcache_*.db.",
                EnTitle = "Clean Explorer Thumbnail Cache", EnDesc = "Deletes Explorer thumbcache files.",
                UkTitle = "Очистити кеш ескізів Провідника", UkDesc = "Видаляє файли thumbcache_*.db.",
                ApplyAction = delegate {
                    string expDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\Windows\Explorer");
                    if (Directory.Exists(expDir))
                    {
                        foreach (string f in Directory.GetFiles(expDir, "thumbcache_*.db"))
                        {
                            try { File.SetAttributes(f, FileAttributes.Normal); File.Delete(f); } catch { }
                        }
                    }
                }
            });

            tweaks.Add(new TweakItem {
                Id = "compactos", Category = "CLN", Enabled = false,
                RuTitle = "Включить сжатие системных файлов (CompactOS)", RuDesc = "Сжимает системные файлы для экономии места.",
                EnTitle = "Enable CompactOS Compression", EnDesc = "Compresses OS binaries to save disk space.",
                UkTitle = "Увімкнути стиснення системних файлів (CompactOS)", UkDesc = "Стискає системні файли для економії місця.",
                ApplyAction = delegate { RunDirect("compact.exe", "/CompactOS:always"); }
            });
        }

        private string T(string ru, string en, string uk)
        {
            if (currentLang == "EN") return en;
            if (currentLang == "UK") return uk;
            return ru;
        }

        private void BuildLayout()
        {
            sidebarPanel = new Panel
            {
                Dock = DockStyle.Left,
                Width = 236,
                BackColor = BgPanel,
                Padding = new Padding(12)
            };

            Label lblBrand = new Label
            {
                Text = "CORE // TUNE",
                ForeColor = AccentOrange,
                Font = new Font("Segoe UI", 15.5f, FontStyle.Bold),
                Dock = DockStyle.Top,
                Height = 34,
                TextAlign = ContentAlignment.MiddleLeft
            };

            Label lblVer = new Label
            {
                Text = "v0.13 ALPHA • OPEN SOURCE",
                ForeColor = TextMuted,
                Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
                Dock = DockStyle.Top,
                Height = 18,
                TextAlign = ContentAlignment.MiddleLeft
            };

            lblLangLabel = new Label
            {
                Text = "LANGUAGE / ЯЗЫК / МОВА",
                ForeColor = TextMuted,
                Font = new Font("Segoe UI", 7.2f, FontStyle.Bold),
                Dock = DockStyle.Top,
                Height = 18,
                TextAlign = ContentAlignment.MiddleLeft
            };

            Panel langBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 32,
                BackColor = BgPanel
            };

            btnLangRu = new DarkButton { Text = "RU", Width = 64, Height = 28, Location = new Point(0, 2), Font = new Font("Segoe UI", 8.3f, FontStyle.Bold) };
            btnLangEn = new DarkButton { Text = "EN", Width = 64, Height = 28, Location = new Point(70, 2), Font = new Font("Segoe UI", 8.3f, FontStyle.Bold) };
            btnLangUk = new DarkButton { Text = "UK", Width = 64, Height = 28, Location = new Point(140, 2), Font = new Font("Segoe UI", 8.3f, FontStyle.Bold) };

            btnLangRu.Click += delegate { currentLang = "RU"; SaveLanguage(); AddLog("Language -> RU"); ApplyLocalization(); ShowTab(activeTab); };
            btnLangEn.Click += delegate { currentLang = "EN"; SaveLanguage(); AddLog("Language -> EN"); ApplyLocalization(); ShowTab(activeTab); };
            btnLangUk.Click += delegate { currentLang = "UK"; SaveLanguage(); AddLog("Language -> UK"); ApplyLocalization(); ShowTab(activeTab); };

            langBar.Controls.AddRange(new Control[] { btnLangRu, btnLangEn, btnLangUk });

            Panel spacer = new Panel { Dock = DockStyle.Top, Height = 12, BackColor = BgPanel };

            string[] tabs = { "Главная", "Система и Твики", "Питание и CPU", "Сеть и Пинг", "Очистка", "Журнал" };
            for (int i = tabs.Length - 1; i >= 0; i--)
            {
                string tabName = tabs[i];
                DarkButton navBtn = new DarkButton
                {
                    Name = "nav_" + tabName,
                    Text = tabName,
                    Dock = DockStyle.Top,
                    Height = 38,
                    Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                    NormalBack = BgPanel,
                    HoverBack = BgCard,
                    Margin = new Padding(0, 0, 0, 5)
                };
                navBtn.Click += delegate(object s, EventArgs e) { ShowTab(tabName); };
                sidebarPanel.Controls.Add(navBtn);
            }

            sidebarPanel.Controls.Add(spacer);
            sidebarPanel.Controls.Add(langBar);
            sidebarPanel.Controls.Add(lblLangLabel);
            sidebarPanel.Controls.Add(lblVer);
            sidebarPanel.Controls.Add(lblBrand);

            Panel topHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = 68,
                BackColor = BgPanel,
                Padding = new Padding(20, 10, 20, 8)
            };

            lblHeaderTitle = new Label
            {
                Text = "Главная",
                ForeColor = TextLight,
                Font = new Font("Segoe UI", 15f, FontStyle.Bold),
                Dock = DockStyle.Top,
                Height = 30
            };

            lblHeaderSub = new Label
            {
                Text = "",
                ForeColor = TextMuted,
                Font = new Font("Segoe UI", 8.5f),
                Dock = DockStyle.Fill
            };

            topHeader.Controls.Add(lblHeaderSub);
            topHeader.Controls.Add(lblHeaderTitle);

            bottomBar = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 60,
                BackColor = BgPanel,
                Padding = new Padding(16, 11, 16, 11)
            };

            btnExportProfile = new DarkButton
            {
                Text = "Сохранить профиль",
                Dock = DockStyle.Right,
                Width = 145,
                NormalBack = BgCard,
                HoverBack = Color.FromArgb(34, 34, 41),
                NormalFore = TextLight,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold)
            };
            btnExportProfile.Click += ExportConfigProfile;

            Panel gap1 = new Panel { Dock = DockStyle.Right, Width = 8, BackColor = BgPanel };

            btnApplyNow = new DarkButton
            {
                Text = "Применить сейчас",
                Dock = DockStyle.Right,
                Width = 165,
                IsAccent = true,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };
            btnApplyNow.Click += ApplyDirectlyInApp;

            Panel gap2 = new Panel { Dock = DockStyle.Right, Width = 8, BackColor = BgPanel };

            btnDisableAll = new DarkButton
            {
                Text = "Отрубить всё",
                Dock = DockStyle.Right,
                Width = 115,
                NormalBack = BgCard,
                HoverBack = Color.FromArgb(34, 34, 41),
                NormalFore = TextLight,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold)
            };
            btnDisableAll.Click += delegate { SetAllTweaks(false); };

            Panel gap3 = new Panel { Dock = DockStyle.Right, Width = 8, BackColor = BgPanel };

            btnEnableAll = new DarkButton
            {
                Text = "Включить всё",
                Dock = DockStyle.Right,
                Width = 115,
                NormalBack = BgCard,
                HoverBack = Color.FromArgb(34, 34, 41),
                NormalFore = AccentOrange,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold)
            };
            btnEnableAll.Click += delegate { SetAllTweaks(true); };

            lblStatusDot = new Label
            {
                Text = "",
                ForeColor = AccentOrange,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };

            bottomBar.Controls.Add(btnExportProfile);
            bottomBar.Controls.Add(gap1);
            bottomBar.Controls.Add(btnApplyNow);
            bottomBar.Controls.Add(gap2);
            bottomBar.Controls.Add(btnDisableAll);
            bottomBar.Controls.Add(gap3);
            bottomBar.Controls.Add(btnEnableAll);
            bottomBar.Controls.Add(lblStatusDot);

            contentPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = BgDark,
                Padding = new Padding(18)
            };

            Controls.Add(contentPanel);
            Controls.Add(bottomBar);
            Controls.Add(topHeader);
            Controls.Add(sidebarPanel);

            sldCoreParking = new DarkCoreSlider(100);
            lblCoreVal = new Label
            {
                ForeColor = AccentOrange,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                AutoSize = true
            };
            sldCoreParking.ValueChanged += delegate { UpdateCoreSliderText(); };
            UpdateCoreSliderText();

            lblPlanTitle = new Label
            {
                ForeColor = AccentOrange,
                Font = new Font("Segoe UI", 9.8f, FontStyle.Bold),
                AutoSize = true
            };

            radPowerMaxPerf = new DarkRadioRow("", true);
            radPowerHighPerf = new DarkRadioRow("", false);
            radPowerBalanced = new DarkRadioRow("", false);

            radPowerMaxPerf.SelectedChanged += delegate { if (radPowerMaxPerf.Selected) { radPowerHighPerf.Selected = false; radPowerBalanced.Selected = false; radPowerHighPerf.Invalidate(); radPowerBalanced.Invalidate(); } };
            radPowerHighPerf.SelectedChanged += delegate { if (radPowerHighPerf.Selected) { radPowerMaxPerf.Selected = false; radPowerBalanced.Selected = false; radPowerMaxPerf.Invalidate(); radPowerBalanced.Invalidate(); } };
            radPowerBalanced.SelectedChanged += delegate { if (radPowerBalanced.Selected) { radPowerMaxPerf.Selected = false; radPowerHighPerf.Selected = false; radPowerMaxPerf.Invalidate(); radPowerHighPerf.Invalidate(); } };
        }

        private string TabCaption(string tab)
        {
            if (tab == "Главная") return T("Главная", "Dashboard", "Головна");
            if (tab == "Система и Твики") return T("Система и Твики", "System & Tweaks", "Система і Твіки");
            if (tab == "Питание и CPU") return T("Питание и CPU", "Power & CPU", "Живлення і CPU");
            if (tab == "Сеть и Пинг") return T("Сеть и Пинг", "Network & Ping", "Мережа і Пінг");
            if (tab == "Очистка") return T("Очистка", "Cleanup", "Очищення");
            return T("Журнал", "Activity Log", "Журнал");
        }

        private void UpdateCoreSliderText()
        {
            if (sldCoreParking.Value == 100)
                lblCoreVal.Text = T("Активные ядра: 100% (парковка отключена)", "Active Cores: 100% (parking disabled)", "Активні ядра: 100% (паркування вимкнено)");
            else
                lblCoreVal.Text = T("Активные ядра: ", "Active Cores: ", "Активні ядра: ") + sldCoreParking.Value + "%";
        }

        private void ApplyLocalization()
        {
            btnLangRu.IsNavSelected = (currentLang == "RU");
            btnLangEn.IsNavSelected = (currentLang == "EN");
            btnLangUk.IsNavSelected = (currentLang == "UK");
            btnLangRu.Invalidate(); btnLangEn.Invalidate(); btnLangUk.Invalidate();

            foreach (Control c in sidebarPanel.Controls)
            {
                DarkButton btn = c as DarkButton;
                if (btn != null && btn.Name.StartsWith("nav_"))
                {
                    string rawTab = btn.Name.Substring(4);
                    btn.Text = TabCaption(rawTab);
                    btn.Invalidate();
                }
            }

            lblHeaderSub.Text = T(
                "Настройка системы, выбор плана питания, журнал действий и экспорт профиля",
                "System tuning, power plan choices, activity log and profile export",
                "Налаштування системи, вибір плану живлення, журнал дій та експорт профілю"
            );
            lblStatusDot.Text = T("● МАКСИМАЛЬНАЯ ПРОИЗВОДИТЕЛЬНОСТЬ", "● MAXIMUM PERFORMANCE MODE", "● МАКСИМАЛЬНА ПРОДУКТИВНІСТЬ");
            btnEnableAll.Text = T("Включить всё", "Enable All", "Увімкнути все");
            btnDisableAll.Text = T("Отрубить всё", "Disable All", "Вимкнути все");
            btnApplyNow.Text = T("Применить сейчас", "Apply Now", "Застосувати зараз");
            btnExportProfile.Text = T("Сохранить профиль", "Save Profile", "Зберегти профіль");

            lblPlanTitle.Text = T(
                "Схема электропитания (по умолчанию: Максимальная производительность)",
                "Power Plan (default: Maximum Performance)",
                "Схема живлення (за замовчуванням: Максимальна продуктивність)"
            );
            radPowerMaxPerf.LabelText = T("Максимальная производительность (Ultimate Performance)", "Maximum Performance (Ultimate GUID)", "Максимальна продуктивність (Ultimate Performance)");
            radPowerHighPerf.LabelText = T("Высокая производительность (High Performance)", "High Performance", "Висока продуктивність (High Performance)");
            radPowerBalanced.LabelText = T("Сбалансированная (меньше нагрев в простое)", "Balanced (lower idle temps)", "Збалансована (менше нагріву у простої)");
            radPowerMaxPerf.Invalidate(); radPowerHighPerf.Invalidate(); radPowerBalanced.Invalidate();

            UpdateCoreSliderText();
            UpdateLiveStats();
        }

        private void ApplyPreset(string mode)
        {
            for (int i = 0; i < tweaks.Count; i++)
            {
                string id = tweaks[i].Id;
                if (mode == "GAMING")
                {
                    tweaks[i].Enabled = (id == "telemetry" || id == "gamedvr" || id == "mmcss" || id == "autoreboot" ||
                                         id == "remoteass" || id == "timerres" || id == "cstates" || id == "powerthrottle" ||
                                         id == "usbsuspend" || id == "nagle" || id == "netthrottle" || id == "tcpwin" ||
                                         id == "dnsflush" || id == "delivopt" || id == "cl_temp" || id == "cl_shaders");
                    radPowerMaxPerf.Selected = true; radPowerHighPerf.Selected = false; radPowerBalanced.Selected = false;
                }
                else if (mode == "QUIET")
                {
                    tweaks[i].Enabled = (id == "telemetry" || id == "autoreboot" || id == "delivopt" || id == "cl_temp");
                    radPowerBalanced.Selected = true; radPowerMaxPerf.Selected = false; radPowerHighPerf.Selected = false;
                }
                else
                {
                    tweaks[i].Enabled = false;
                    radPowerMaxPerf.Selected = true; radPowerHighPerf.Selected = false; radPowerBalanced.Selected = false;
                }
            }
            radPowerMaxPerf.Invalidate(); radPowerHighPerf.Invalidate(); radPowerBalanced.Invalidate();
            UpdateLiveStats();
            AddLog(T("Применён пресет: ", "Applied preset: ", "Застосовано пресет: ") + mode);
            ShowTab(activeTab);
        }

        private void SetAllTweaks(bool state)
        {
            for (int i = 0; i < tweaks.Count; i++)
            {
                tweaks[i].Enabled = state;
            }
            AddLog(state ? T("Включены все твики.", "All tweaks enabled.", "Увімкнено усі твіки.") : T("Отключены все твики.", "All tweaks disabled.", "Вимкнено усі твіки."));
            ShowTab(activeTab);
        }

        private void HighlightActiveNav(string tab)
        {
            foreach (Control c in sidebarPanel.Controls)
            {
                DarkButton btn = c as DarkButton;
                if (btn != null && btn.Name.StartsWith("nav_"))
                {
                    btn.IsNavSelected = (btn.Name == "nav_" + tab);
                    btn.Invalidate();
                }
            }
        }

        private void AnimateSlideIn(Control target, int offsetPx)
        {
            if (target == null) return;
            Point orig = target.Location;
            target.Location = new Point(orig.X + offsetPx, orig.Y);
            Timer slide = new Timer { Interval = 16 };
            int step = 0;
            slide.Tick += delegate
            {
                step++;
                int dx = target.Location.X - orig.X;
                if (Math.Abs(dx) <= 2 || step > 14)
                {
                    target.Location = orig;
                    slide.Stop();
                    slide.Dispose();
                }
                else
                {
                    target.Location = new Point(orig.X + (int)(dx * 0.65f), orig.Y);
                }
            };
            slide.Start();
        }

        private void ShowTab(string tab)
        {
            activeTab = tab;
            lblHeaderTitle.Text = TabCaption(tab);
            HighlightActiveNav(tab);
            contentPanel.Controls.Clear();

            if (tab == "Журнал")
            {
                Panel logHost = new Panel { Dock = DockStyle.Fill, BackColor = BgDark };
                TextBox txtLog = new TextBox
                {
                    Multiline = true,
                    ReadOnly = true,
                    ScrollBars = ScrollBars.Vertical,
                    Dock = DockStyle.Fill,
                    BackColor = BgCard,
                    ForeColor = Color.FromArgb(230, 230, 236),
                    BorderStyle = BorderStyle.FixedSingle,
                    Font = new Font("Consolas", 9.2f),
                    Text = string.Join(Environment.NewLine, activityLog.ToArray())
                };

                Panel logBar = new Panel { Dock = DockStyle.Bottom, Height = 46, BackColor = BgDark, Padding = new Padding(0, 8, 0, 0) };
                DarkButton btnClearLog = new DarkButton
                {
                    Text = T("Очистить журнал", "Clear Log", "Очистити журнал"),
                    Width = 160,
                    Height = 36,
                    Location = new Point(0, 6),
                    Font = new Font("Segoe UI", 9f, FontStyle.Bold)
                };
                btnClearLog.Click += delegate { activityLog.Clear(); ShowTab("Журнал"); };

                DarkButton btnSaveLog = new DarkButton
                {
                    Text = T("Экспорт в .LOG", "Export .LOG", "Експорт у .LOG"),
                    Width = 160,
                    Height = 36,
                    Location = new Point(170, 6),
                    NormalFore = AccentOrange,
                    BorderCol = AccentOrange,
                    Font = new Font("Segoe UI", 9f, FontStyle.Bold)
                };
                btnSaveLog.Click += delegate
                {
                    using (SaveFileDialog sfd = new SaveFileDialog { Filter = "Log File (*.log)|*.log", FileName = "CoreTune_Log.log" })
                    {
                        if (sfd.ShowDialog() == DialogResult.OK)
                        {
                            File.WriteAllText(sfd.FileName, string.Join(Environment.NewLine, activityLog.ToArray()), Encoding.UTF8);
                        }
                    }
                };

                logBar.Controls.AddRange(new Control[] { btnClearLog, btnSaveLog });
                logHost.Controls.Add(txtLog);
                logHost.Controls.Add(logBar);
                contentPanel.Controls.Add(logHost);
                AnimateSlideIn(logHost, 14);
                return;
            }

            FlowLayoutPanel flow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                BackColor = BgDark
            };

            if (tab == "Главная")
            {
                Panel statsRow = new Panel
                {
                    Width = 710,
                    Height = 94,
                    BackColor = BgCard,
                    Padding = new Padding(16),
                    Margin = new Padding(0, 0, 0, 10)
                };
                lblRamStat = new Label
                {
                    ForeColor = AccentOrange,
                    Font = new Font("Segoe UI", 11.5f, FontStyle.Bold),
                    Location = new Point(16, 12),
                    AutoSize = true
                };
                lblProcStat = new Label
                {
                    ForeColor = TextLight,
                    Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                    Location = new Point(16, 48),
                    AutoSize = true
                };
                lblPowerStat = new Label
                {
                    ForeColor = TextMuted,
                    Font = new Font("Segoe UI", 9.5f),
                    Location = new Point(320, 48),
                    AutoSize = true
                };
                statsRow.Controls.AddRange(new Control[] { lblRamStat, lblProcStat, lblPowerStat });
                flow.Controls.Add(statsRow);

                // Untouched Game Mode button
                DarkButton btnGameMode = new DarkButton
                {
                    Text = gameModeActive
                        ? T("ИГРОВОЙ РЕЖИМ: АКТИВЕН (нажми для сбалансированного плана)", "GAME MODE: ACTIVE (click for Balanced plan)", "ІГРОВИЙ РЕЖИМ: АКТИВНИЙ (натисни для збалансованого плану)")
                        : T("ВКЛЮЧИТЬ ИГРОВИЙ РЕЖИМ (максимальная производительность + очистка)", "ENABLE GAME MODE (Maximum Performance + Temp Clean)", "УВІМКНУТИ ІГРОВИЙ РЕЖИМ (максимальна продуктивність + очищення)"),
                    Width = 710,
                    Height = 46,
                    IsAccent = !gameModeActive,
                    NormalBack = gameModeActive ? Color.FromArgb(30, 92, 42) : AccentOrange,
                    HoverBack = gameModeActive ? Color.FromArgb(38, 112, 52) : Color.FromArgb(255, 130, 28),
                    NormalFore = gameModeActive ? Color.White : Color.Black,
                    BorderCol = gameModeActive ? OkGreen : AccentOrange,
                    Font = new Font("Segoe UI", 9.8f, FontStyle.Bold),
                    Margin = new Padding(0, 0, 0, 10)
                };
                btnGameMode.Click += delegate
                {
                    gameModeActive = !gameModeActive;
                    if (gameModeActive)
                    {
                        RunDirect("powercfg", "-duplicatescheme e9a42b02-d5df-448d-aa00-03f14749eb61");
                        RunDirect("powercfg", "/setactive e9a42b02-d5df-448d-aa00-03f14749eb61");
                        CleanFolderContents(Path.GetTempPath());
                        AddLog(T("Активирован Игровой режим", "Game Mode enabled", "Активовано Ігровий режим"));
                    }
                    else
                    {
                        RunDirect("powercfg", "/setactive 381b4222-f694-41f0-9685-ff5bb260df2e");
                        AddLog(T("Переключено на сбалансированный план", "Switched to Balanced plan", "Переключено на збалансований план"));
                    }
                    ShowTab("Главная");
                };
                flow.Controls.Add(btnGameMode);

                // Dedicated 3-choice Power Plan block right below Game Mode
                Panel planChoiceCard = new Panel
                {
                    Width = 710,
                    Height = 82,
                    BackColor = BgCard,
                    Padding = new Padding(12, 10, 12, 10),
                    Margin = new Padding(0, 0, 0, 10)
                };

                Label lblChoiceCaption = new Label
                {
                    Text = T("ВЫБОР РЕЖИМА ПИТАНИЯ:", "POWER PLAN CHOICES:", "ВИБІР РЕЖИМУ ЖИВЛЕННЯ:"),
                    ForeColor = AccentOrange,
                    Font = new Font("Segoe UI", 8.2f, FontStyle.Bold),
                    Location = new Point(12, 8),
                    AutoSize = true
                };

                bool isBalanced = radPowerBalanced.Selected;
                bool isHigh = radPowerHighPerf.Selected;
                bool isMax = radPowerMaxPerf.Selected;

                DarkButton btnChoiceBalanced = new DarkButton
                {
                    Text = T("Сбалансированная", "Balanced", "Збалансована"),
                    Width = 222,
                    Height = 36,
                    Location = new Point(12, 32),
                    IsNavSelected = isBalanced,
                    Font = new Font("Segoe UI", 9f, FontStyle.Bold)
                };
                btnChoiceBalanced.Click += delegate { SelectPowerPlanChoice("BALANCED"); };

                DarkButton btnChoiceHigh = new DarkButton
                {
                    Text = T("Высокая производительность", "High Performance", "Висока продуктивність"),
                    Width = 222,
                    Height = 36,
                    Location = new Point(242, 32),
                    IsNavSelected = isHigh,
                    Font = new Font("Segoe UI", 9f, FontStyle.Bold)
                };
                btnChoiceHigh.Click += delegate { SelectPowerPlanChoice("HIGH"); };

                DarkButton btnChoiceMax = new DarkButton
                {
                    Text = T("Максимальная производительность", "Maximum Performance", "Максимальна продуктивність"),
                    Width = 224,
                    Height = 36,
                    Location = new Point(472, 32),
                    IsNavSelected = isMax,
                    Font = new Font("Segoe UI", 9f, FontStyle.Bold)
                };
                btnChoiceMax.Click += delegate { SelectPowerPlanChoice("MAX"); };

                planChoiceCard.Controls.AddRange(new Control[] { lblChoiceCaption, btnChoiceBalanced, btnChoiceHigh, btnChoiceMax });
                flow.Controls.Add(planChoiceCard);

                Panel presetsRow = new Panel
                {
                    Width = 710,
                    Height = 42,
                    BackColor = BgDark,
                    Margin = new Padding(0, 0, 0, 8)
                };
                DarkButton btnPresetGaming = new DarkButton
                {
                    Text = T("Пресет: Игровой", "Preset: Gaming", "Пресет: Ігровий"),
                    Width = 228,
                    Height = 36,
                    Location = new Point(0, 3),
                    NormalFore = AccentOrange,
                    BorderCol = AccentOrange,
                    Font = new Font("Segoe UI", 9f, FontStyle.Bold)
                };
                btnPresetGaming.Click += delegate { ApplyPreset("GAMING"); };

                DarkButton btnPresetQuiet = new DarkButton
                {
                    Text = T("Пресет: Тихий", "Preset: Quiet", "Пресет: Тихий"),
                    Width = 228,
                    Height = 36,
                    Location = new Point(240, 3),
                    Font = new Font("Segoe UI", 9f, FontStyle.Bold)
                };
                btnPresetQuiet.Click += delegate { ApplyPreset("QUIET"); };

                DarkButton btnPresetClean = new DarkButton
                {
                    Text = T("Снять все галочки", "Uncheck All", "Зняти всі позначки"),
                    Width = 228,
                    Height = 36,
                    Location = new Point(480, 3),
                    Font = new Font("Segoe UI", 9f, FontStyle.Bold)
                };
                btnPresetClean.Click += delegate { ApplyPreset("NONE"); };

                presetsRow.Controls.AddRange(new Control[] { btnPresetGaming, btnPresetQuiet, btnPresetClean });
                flow.Controls.Add(presetsRow);

                Panel quickActions = new Panel
                {
                    Width = 710,
                    Height = 42,
                    BackColor = BgDark,
                    Margin = new Padding(0, 0, 0, 6)
                };

                DarkButton btnFlushDns = new DarkButton
                {
                    Text = T("Сброс DNS (flushdns)", "Flush DNS (flushdns)", "Скидання DNS (flushdns)"),
                    Width = 228,
                    Height = 36,
                    Location = new Point(0, 3),
                    NormalFore = AccentOrange,
                    BorderCol = AccentOrange,
                    Font = new Font("Segoe UI", 9f, FontStyle.Bold)
                };
                btnFlushDns.Click += delegate
                {
                    RunDirect("ipconfig", "/flushdns");
                    AddLog(T("Выполнен сброс DNS-кэша", "Flushed DNS resolver cache", "Виконано скидання DNS-кешу"));
                    MessageBox.Show(T("DNS-кэш очищен.", "DNS cache flushed.", "DNS-кеш очищено."), "CORE//TUNE", MessageBoxButtons.OK, MessageBoxIcon.Information);
                };

                DarkButton btnCleanRam = new DarkButton
                {
                    Text = T("Освободить память процесса", "Trim Working Set", "Звільнити пам'ять процесу"),
                    Width = 228,
                    Height = 36,
                    Location = new Point(240, 3),
                    Font = new Font("Segoe UI", 9f, FontStyle.Bold)
                };
                btnCleanRam.Click += delegate
                {
                    GC.Collect();
                    GC.WaitForPendingFinalizers();
                    UpdateLiveStats();
                    AddLog(T("Очищена память процесса утилиты", "Trimmed utility process memory", "Очищено пам'ять процесу утиліти"));
                    MessageBox.Show(T("Память процесса очищена.", "Process memory trimmed.", "Пам'ять процесу очищено."), "CORE//TUNE", MessageBoxButtons.OK, MessageBoxIcon.Information);
                };

                DarkButton btnOpenLog = new DarkButton
                {
                    Text = T("Открыть журнал", "Open Log", "Відкрити журнал"),
                    Width = 228,
                    Height = 36,
                    Location = new Point(480, 3),
                    Font = new Font("Segoe UI", 9f, FontStyle.Bold)
                };
                btnOpenLog.Click += delegate { ShowTab("Журнал"); };

                quickActions.Controls.AddRange(new Control[] { btnFlushDns, btnCleanRam, btnOpenLog });
                flow.Controls.Add(quickActions);

                UpdateLiveStats();
            }
            else if (tab == "Система и Твики")
            {
                AddCategoryRows(flow, "SYS");
            }
            else if (tab == "Питание и CPU")
            {
                Panel coreCard = new Panel
                {
                    Width = 710,
                    Height = 96,
                    BackColor = BgCard,
                    Padding = new Padding(14),
                    Margin = new Padding(0, 0, 0, 12)
                };
                lblCoreVal.Location = new Point(14, 12);
                sldCoreParking.Location = new Point(10, 46);
                sldCoreParking.Width = 686;
                coreCard.Controls.AddRange(new Control[] { lblCoreVal, sldCoreParking });
                flow.Controls.Add(coreCard);

                Panel planCard = new Panel
                {
                    Width = 710,
                    Height = 126,
                    BackColor = BgCard,
                    Padding = new Padding(14),
                    Margin = new Padding(0, 0, 0, 12)
                };
                lblPlanTitle.Location = new Point(14, 10);
                radPowerMaxPerf.Location = new Point(14, 34);
                radPowerHighPerf.Location = new Point(14, 63);
                radPowerBalanced.Location = new Point(14, 92);
                planCard.Controls.AddRange(new Control[] { lblPlanTitle, radPowerMaxPerf, radPowerHighPerf, radPowerBalanced });
                flow.Controls.Add(planCard);

                AddCategoryRows(flow, "CPU");
            }
            else if (tab == "Сеть и Пинг")
            {
                AddCategoryRows(flow, "NET");
            }
            else if (tab == "Очистка")
            {
                AddCategoryRows(flow, "CLN");
            }

            contentPanel.Controls.Add(flow);
            AnimateSlideIn(flow, 14);
        }

        private void AddCategoryRows(FlowLayoutPanel flow, string cat)
        {
            for (int i = 0; i < tweaks.Count; i++)
            {
                if (tweaks[i].Category == cat)
                {
                    flow.Controls.Add(new DarkToggleRow(tweaks[i], currentLang));
                }
            }
        }

        private void ApplyDirectlyInApp(object sender, EventArgs e)
        {
            int appliedCount = 0;

            if (radPowerBalanced.Selected)
            {
                RunDirect("powercfg", "/setactive 381b4222-f694-41f0-9685-ff5bb260df2e");
            }
            else if (radPowerHighPerf.Selected)
            {
                RunDirect("powercfg", "/setactive 8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c");
            }
            else
            {
                RunDirect("powercfg", "-duplicatescheme e9a42b02-d5df-448d-aa00-03f14749eb61");
                RunDirect("powercfg", "/setactive e9a42b02-d5df-448d-aa00-03f14749eb61");
            }

            for (int i = 0; i < tweaks.Count; i++)
            {
                if (tweaks[i].Enabled && tweaks[i].ApplyAction != null)
                {
                    tweaks[i].ApplyAction();
                    appliedCount++;
                }
            }

            UpdateLiveStats();
            AddLog(T("Применено параметров: ", "Applied tweaks: ", "Застосовано параметрів: ") + appliedCount);
            MessageBox.Show(
                T("Выбранные параметры применены: ", "Selected settings applied: ", "Вибрані параметри застосовано: ") + appliedCount,
                "CORE//TUNE",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information
            );
        }

        private void ExportConfigProfile(object sender, EventArgs e)
        {
            using (SaveFileDialog sfd = new SaveFileDialog { Filter = "Profile Config (*.cfg)|*.cfg", FileName = "CoreTune_Profile.cfg" })
            {
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    StringBuilder sb = new StringBuilder();
                    sb.AppendLine("# CORE//TUNE v0.13 ALPHA Profile");
                    sb.AppendLine("Language=" + currentLang);
                    sb.AppendLine("ActiveCores=" + sldCoreParking.Value);
                    for (int i = 0; i < tweaks.Count; i++)
                    {
                        sb.AppendLine(tweaks[i].Id + "=" + (tweaks[i].Enabled ? "1" : "0"));
                    }
                    File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);
                    AddLog(T("Сохранён профиль: ", "Saved profile: ", "Збережено профіль: ") + Path.GetFileName(sfd.FileName));
                }
            }
        }

        private void UpdateLiveStats()
        {
            if (lblRamStat == null || lblProcStat == null) return;
            MEMORYSTATUSEX mem = new MEMORYSTATUSEX();
            if (GlobalMemoryStatusEx(mem))
            {
                double totalGb = mem.ullTotalPhys / (1024.0 * 1024.0 * 1024.0);
                double availGb = mem.ullAvailPhys / (1024.0 * 1024.0 * 1024.0);
                double usedGb = totalGb - availGb;
                lblRamStat.Text = T("ОЗУ: ", "RAM: ", "ОЗП: ") + string.Format("{0:F1} / {1:F1} ({2}%)", usedGb, totalGb, mem.dwMemoryLoad);
            }
            int procCount = Process.GetProcesses().Length;
            lblProcStat.Text = T("Процессов: ", "Processes: ", "Процесів: ") + procCount;
            if (lblPowerStat != null)
            {
                string pName = radPowerBalanced.Selected
                    ? T("Сбалансированная", "Balanced", "Збалансована")
                    : (radPowerHighPerf.Selected
                        ? T("Высокая производительность", "High Performance", "Висока продуктивність")
                        : T("Максимальная производительность", "Maximum Performance", "Максимальна продуктивність"));
                lblPowerStat.Text = T("План: ", "Plan: ", "План: ") + pName;
            }
        }

        [STAThread]
        public static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
