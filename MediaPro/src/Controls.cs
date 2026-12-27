using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MediaPro
{
    internal static class Theme
    {
        public static readonly Color Back = Color.FromArgb(24, 24, 27);
        public static readonly Color Panel = Color.FromArgb(34, 34, 38);
        public static readonly Color Panel2 = Color.FromArgb(44, 44, 50);
        public static readonly Color Border = Color.FromArgb(60, 60, 68);
        public static readonly Color Text = Color.FromArgb(235, 235, 240);
        public static readonly Color TextDim = Color.FromArgb(170, 170, 180);
        public static readonly Color Accent = Color.FromArgb(255, 170, 0);
        public static readonly Color AccentDark = Color.FromArgb(200, 125, 0);
        public static readonly Color Danger = Color.FromArgb(235, 80, 70);
        public static readonly Font UiFont = new Font("Segoe UI", 9f);
        public static readonly Font UiBold = new Font("Segoe UI", 9f, FontStyle.Bold);

        public static GraphicsPath Round(RectangleF r, float rad)
        {
            GraphicsPath p = new GraphicsPath();
            float d = Math.Min(rad * 2, Math.Min(r.Width, r.Height));
            if (d <= 0) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }

    /// <summary>Bar posisi putar (klik / seret untuk lompat).</summary>
    internal sealed class SeekBar : Control
    {
        private double value;
        private bool dragging;
        private bool hover;
        public double MarkA = -1, MarkB = -1;
        public event EventHandler Scrub;
        public double ScrubValue;
        public Func<double, string> HoverText;
        private readonly ToolTip tip = new ToolTip();

        public SeekBar()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            Height = 16;
        }

        public bool Dragging { get { return dragging; } }

        public double Value
        {
            get { return value; }
            set { double v = Math.Max(0, Math.Min(1, value)); if (Math.Abs(v - this.value) > 0.0001) { this.value = v; Invalidate(); } }
        }

        private double ValueAt(int x) { return Math.Max(0, Math.Min(1, (x - 6) / (double)Math.Max(1, Width - 12))); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            dragging = true;
            Capture = true;
            FireScrub(e.X);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (dragging) FireScrub(e.X);
            if (HoverText != null)
            {
                string t = HoverText(ValueAt(e.X));
                if (!string.IsNullOrEmpty(t)) tip.Show(t, this, e.X - 20, -26, 1200);
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (dragging) { FireScrub(e.X); dragging = false; Capture = false; }
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; tip.Hide(this); Invalidate(); }

        private void FireScrub(int x)
        {
            ScrubValue = ValueAt(x);
            Value = ScrubValue;
            if (Scrub != null) Scrub(this, EventArgs.Empty);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Panel);
            float h = hover || dragging ? 6 : 4;
            RectangleF track = new RectangleF(6, (Height - h) / 2f, Width - 12, h);
            using (GraphicsPath p = Theme.Round(track, h / 2))
            using (SolidBrush b = new SolidBrush(Color.FromArgb(70, 70, 78))) g.FillPath(b, p);
            float fx = (float)(track.Width * value);
            if (fx > 0.5f)
            {
                RectangleF fill = new RectangleF(track.X, track.Y, fx, track.Height);
                using (GraphicsPath p = Theme.Round(fill, h / 2))
                using (SolidBrush b = new SolidBrush(Theme.Accent)) g.FillPath(b, p);
            }
            using (Pen pen = new Pen(Color.FromArgb(80, 200, 255), 2))
            {
                if (MarkA >= 0) { float x = track.X + (float)(track.Width * MarkA); g.DrawLine(pen, x, 1, x, Height - 1); }
                if (MarkB >= 0) { float x = track.X + (float)(track.Width * MarkB); g.DrawLine(pen, x, 1, x, Height - 1); }
            }
            if (hover || dragging)
            {
                float cx = track.X + fx;
                using (SolidBrush b = new SolidBrush(Color.White)) g.FillEllipse(b, cx - 6, Height / 2f - 6, 12, 12);
            }
        }
    }

    /// <summary>Volume 0..200 (di atas 100 = penguat).</summary>
    internal sealed class VolumeBar : Control
    {
        private int value = 100;
        public const int Max = 200;
        public event EventHandler ValueChanged;

        public VolumeBar()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            Size = new Size(100, 16);
        }

        public int Value
        {
            get { return value; }
            set
            {
                int v = Math.Max(0, Math.Min(Max, value));
                if (v != this.value) { this.value = v; Invalidate(); if (ValueChanged != null) ValueChanged(this, EventArgs.Empty); }
            }
        }

        private void SetFromX(int x) { Value = (int)Math.Round(Math.Max(0, Math.Min(1, (x - 2) / (double)Math.Max(1, Width - 4))) * Max); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { Capture = true; SetFromX(e.X); } }
        protected override void OnMouseMove(MouseEventArgs e) { if (Capture) SetFromX(e.X); }
        protected override void OnMouseUp(MouseEventArgs e) { Capture = false; if (ValueChanged != null) ValueChanged(this, EventArgs.Empty); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Panel);
            RectangleF track = new RectangleF(2, Height / 2f - 2, Width - 4, 4);
            using (SolidBrush b = new SolidBrush(Color.FromArgb(70, 70, 78))) g.FillRectangle(b, track);
            float half = track.Width / 2f;
            float fx = track.Width * value / Max;
            using (SolidBrush b = new SolidBrush(Theme.Accent)) g.FillRectangle(b, track.X, track.Y, Math.Min(fx, half), track.Height);
            if (fx > half)
                using (SolidBrush b = new SolidBrush(Theme.Danger)) g.FillRectangle(b, track.X + half, track.Y, fx - half, track.Height);
            using (Pen p = new Pen(Color.FromArgb(120, 120, 130))) g.DrawLine(p, track.X + half, track.Y - 3, track.X + half, track.Bottom + 3);
            using (SolidBrush b = new SolidBrush(Color.White)) g.FillEllipse(b, track.X + fx - 5, Height / 2f - 5, 10, 10);
        }
    }

    internal enum IconKind { Play, Pause, Stop, Prev, Next, Playlist, Fullscreen, Snapshot, Open, Volume, Mute }

    /// <summary>Tombol ikon digambar sendiri (tidak butuh font simbol, aman di Windows 7).</summary>
    internal sealed class IconButton : Control
    {
        private IconKind kind;
        private bool hover, down;
        public bool Big;
        public bool Active;

        public IconButton(IconKind k, string tooltip, ToolTip tip)
        {
            kind = k;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, false);
            Size = new Size(34, 30);
            Cursor = Cursors.Hand;
            if (tip != null && tooltip != null) tip.SetToolTip(this, tooltip);
        }

        public IconKind Kind { get { return kind; } set { if (kind != value) { kind = value; Invalidate(); } } }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; down = false; Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Panel);
            if (Big)
            {
                using (SolidBrush b = new SolidBrush(down ? Theme.AccentDark : (hover ? Color.FromArgb(255, 190, 40) : Theme.Accent)))
                    g.FillEllipse(b, 1, 1, Width - 3, Height - 3);
            }
            else if (hover || Active)
            {
                using (GraphicsPath p = Theme.Round(new RectangleF(1, 1, Width - 3, Height - 3), 5))
                using (SolidBrush b = new SolidBrush(down ? Color.FromArgb(80, 80, 90) : Color.FromArgb(60, 60, 70))) g.FillPath(b, p);
            }
            Color c = Big ? Color.FromArgb(25, 25, 25) : (Active ? Theme.Accent : (hover ? Color.White : Theme.Text));
            float cx = Width / 2f, cy = Height / 2f;
            float s = Big ? 9f : 7f;
            using (SolidBrush b = new SolidBrush(c))
            using (Pen p = new Pen(c, 2f))
            {
                switch (kind)
                {
                    case IconKind.Play:
                        g.FillPolygon(b, new PointF[] { new PointF(cx - s * 0.6f, cy - s), new PointF(cx - s * 0.6f, cy + s), new PointF(cx + s, cy) });
                        break;
                    case IconKind.Pause:
                        g.FillRectangle(b, cx - s * 0.8f, cy - s, s * 0.55f, s * 2);
                        g.FillRectangle(b, cx + s * 0.25f, cy - s, s * 0.55f, s * 2);
                        break;
                    case IconKind.Stop:
                        g.FillRectangle(b, cx - s * 0.8f, cy - s * 0.8f, s * 1.6f, s * 1.6f);
                        break;
                    case IconKind.Prev:
                        g.FillRectangle(b, cx - s, cy - s * 0.8f, 2.5f, s * 1.6f);
                        g.FillPolygon(b, new PointF[] { new PointF(cx + s * 0.8f, cy - s * 0.8f), new PointF(cx + s * 0.8f, cy + s * 0.8f), new PointF(cx - s * 0.6f, cy) });
                        break;
                    case IconKind.Next:
                        g.FillRectangle(b, cx + s - 2.5f, cy - s * 0.8f, 2.5f, s * 1.6f);
                        g.FillPolygon(b, new PointF[] { new PointF(cx - s * 0.8f, cy - s * 0.8f), new PointF(cx - s * 0.8f, cy + s * 0.8f), new PointF(cx + s * 0.6f, cy) });
                        break;
                    case IconKind.Playlist:
                        g.FillRectangle(b, cx - s, cy - s * 0.7f, s * 1.3f, 2);
                        g.FillRectangle(b, cx - s, cy - 1, s * 1.3f, 2);
                        g.FillRectangle(b, cx - s, cy + s * 0.7f - 2, s * 0.9f, 2);
                        g.FillPolygon(b, new PointF[] { new PointF(cx + s * 0.4f, cy + 0), new PointF(cx + s * 0.4f, cy + s), new PointF(cx + s * 1.1f, cy + s * 0.5f) });
                        break;
                    case IconKind.Fullscreen:
                        float a = s, l = s * 0.6f;
                        g.DrawLines(p, new PointF[] { new PointF(cx - a, cy - a + l), new PointF(cx - a, cy - a), new PointF(cx - a + l, cy - a) });
                        g.DrawLines(p, new PointF[] { new PointF(cx + a - l, cy - a), new PointF(cx + a, cy - a), new PointF(cx + a, cy - a + l) });
                        g.DrawLines(p, new PointF[] { new PointF(cx - a, cy + a - l), new PointF(cx - a, cy + a), new PointF(cx - a + l, cy + a) });
                        g.DrawLines(p, new PointF[] { new PointF(cx + a - l, cy + a), new PointF(cx + a, cy + a), new PointF(cx + a, cy + a - l) });
                        break;
                    case IconKind.Snapshot:
                        using (GraphicsPath gp = Theme.Round(new RectangleF(cx - s, cy - s * 0.6f, s * 2, s * 1.5f), 2)) g.DrawPath(p, gp);
                        g.DrawEllipse(p, cx - s * 0.4f, cy - s * 0.25f, s * 0.8f, s * 0.8f);
                        g.FillRectangle(b, cx - s * 0.4f, cy - s * 0.9f, s * 0.8f, s * 0.3f);
                        break;
                    case IconKind.Open:
                        g.FillPolygon(b, new PointF[] { new PointF(cx - s, cy + s * 0.2f), new PointF(cx + s, cy + s * 0.2f), new PointF(cx, cy - s) });
                        g.FillRectangle(b, cx - s, cy + s * 0.5f, s * 2, 2.5f);
                        break;
                    case IconKind.Volume:
                    case IconKind.Mute:
                        g.FillPolygon(b, new PointF[] {
                            new PointF(cx - s, cy - s * 0.35f), new PointF(cx - s * 0.5f, cy - s * 0.35f), new PointF(cx, cy - s * 0.9f),
                            new PointF(cx, cy + s * 0.9f), new PointF(cx - s * 0.5f, cy + s * 0.35f), new PointF(cx - s, cy + s * 0.35f) });
                        using (Pen thin = new Pen(kind == IconKind.Mute ? Theme.Danger : c, 1.6f))
                        {
                            if (kind == IconKind.Volume)
                            {
                                g.DrawArc(thin, cx - s * 0.4f, cy - s * 0.5f, s, s, -50, 100);
                                g.DrawArc(thin, cx - s * 0.6f, cy - s * 0.9f, s * 1.8f, s * 1.8f, -50, 100);
                            }
                            else
                            {
                                g.DrawLine(thin, cx + s * 0.3f, cy - s * 0.4f, cx + s, cy + s * 0.4f);
                                g.DrawLine(thin, cx + s * 0.3f, cy + s * 0.4f, cx + s, cy - s * 0.4f);
                            }
                        }
                        break;
                }
            }
        }
    }

    internal sealed class FlatTextButton : Button
    {
        public FlatTextButton(string text)
        {
            Text = text;
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderColor = Theme.Border;
            FlatAppearance.MouseOverBackColor = Color.FromArgb(60, 60, 70);
            FlatAppearance.MouseDownBackColor = Color.FromArgb(80, 80, 90);
            BackColor = Theme.Panel2;
            ForeColor = Theme.Text;
            Font = Theme.UiFont;
            Height = 26;
            UseVisualStyleBackColor = false;
            Cursor = Cursors.Hand;
            TabStop = false;
        }
    }

    internal sealed class DarkColors : ProfessionalColorTable
    {
        public override Color MenuItemSelected { get { return Color.FromArgb(70, 70, 80); } }
        public override Color MenuItemBorder { get { return Color.FromArgb(90, 90, 100); } }
        public override Color MenuBorder { get { return Theme.Border; } }
        public override Color ToolStripDropDownBackground { get { return Theme.Panel; } }
        public override Color ImageMarginGradientBegin { get { return Theme.Panel; } }
        public override Color ImageMarginGradientMiddle { get { return Theme.Panel; } }
        public override Color ImageMarginGradientEnd { get { return Theme.Panel; } }
        public override Color MenuStripGradientBegin { get { return Theme.Back; } }
        public override Color MenuStripGradientEnd { get { return Theme.Back; } }
        public override Color MenuItemSelectedGradientBegin { get { return Color.FromArgb(70, 70, 80); } }
        public override Color MenuItemSelectedGradientEnd { get { return Color.FromArgb(70, 70, 80); } }
        public override Color MenuItemPressedGradientBegin { get { return Theme.Panel2; } }
        public override Color MenuItemPressedGradientMiddle { get { return Theme.Panel2; } }
        public override Color MenuItemPressedGradientEnd { get { return Theme.Panel2; } }
        public override Color SeparatorDark { get { return Theme.Border; } }
        public override Color SeparatorLight { get { return Theme.Border; } }
        public override Color CheckBackground { get { return Color.FromArgb(70, 60, 30); } }
        public override Color CheckSelectedBackground { get { return Color.FromArgb(90, 75, 30); } }
        public override Color CheckPressedBackground { get { return Color.FromArgb(90, 75, 30); } }
    }

    internal sealed class DarkRenderer : ToolStripProfessionalRenderer
    {
        public DarkRenderer() : base(new DarkColors()) { RoundedEdges = false; }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? Theme.Text : Color.FromArgb(110, 110, 120);
            base.OnRenderItemText(e);
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = Theme.TextDim;
            base.OnRenderArrow(e);
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = e.ImageRectangle;
            using (Pen p = new Pen(Theme.Accent, 2f))
                g.DrawLines(p, new Point[] { new Point(r.X + 3, r.Y + r.Height / 2), new Point(r.X + r.Width / 2 - 1, r.Bottom - 4), new Point(r.Right - 3, r.Y + 3) });
        }
    }
}
