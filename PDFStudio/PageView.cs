using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace PDFStudio
{
    internal enum PickMode { None, Click, Drag }

    /// <summary>Panel penampil satu halaman + pemilihan titik/area (koordinat dikirim dalam satuan point PDF).</summary>
    internal class PageView : Panel, IMessageFilter
    {
        private const int WM_MOUSEWHEEL = 0x20A;
        [DllImport("user32.dll")]
        private static extern IntPtr WindowFromPoint(Point p);
        [DllImport("user32.dll")]
        private static extern bool IsWindowEnabled(IntPtr hWnd);
        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        private readonly PictureBox pic;
        private float pxPerPoint = 1f;
        private Point? dragStart;
        private Rectangle dragRect = Rectangle.Empty;
        private PickMode mode = PickMode.None;

        public event Action<PointF> PointPicked;
        public event Action<RectangleF> RectPicked;
        /// <summary>Klik kanan di halaman / area abu-abu (posisi layar).</summary>
        public event Action<Point> RightClicked;
        /// <summary>Digulir melewati ujung halaman: +1 = halaman berikutnya, -1 = sebelumnya.</summary>
        public event Action<int> FlipRequested;
        private int wheelAccum;
        private DateTime lastFlip = DateTime.MinValue;
        /// <summary>Posisi klik kanan terakhir di halaman (point PDF); null bila di luar halaman.</summary>
        public PointF? LastRightClickPoint { get; private set; }

        public PageView()
        {
            AutoScroll = true;
            DoubleBuffered = true;
            BackColor = Color.FromArgb(90, 90, 96);
            SetStyle(ControlStyles.Selectable, true);
            TabStop = true;

            pic = new PictureBox { SizeMode = PictureBoxSizeMode.Normal, BackColor = Color.White, Location = new Point(10, 10), Visible = false };
            Controls.Add(pic);

            pic.MouseDown += OnPicMouseDown;
            pic.MouseMove += OnPicMouseMove;
            pic.MouseUp += OnPicMouseUp;
            pic.Paint += OnPicPaint;
            MouseUp += (s, e) =>
            {
                if (e.Button != MouseButtons.Right) return;
                LastRightClickPoint = null;
                RaiseRightClick(PointToScreen(e.Location));
            };
            Resize += (s, e) => CenterPage();
        }

        public PickMode Mode
        {
            get { return mode; }
            set
            {
                mode = value;
                pic.Cursor = value == PickMode.None ? Cursors.Default : Cursors.Cross;
                dragStart = null;
                dragRect = Rectangle.Empty;
                pic.Invalidate();
            }
        }

        public bool HasPage { get { return pic.Image != null; } }

        public void SetPage(Image img, float pixelsPerPoint, bool keepScroll)
        {
            Point scroll = new Point(-AutoScrollPosition.X, -AutoScrollPosition.Y);
            Image old = pic.Image;
            pic.Image = img;
            pic.Size = img.Size;
            pic.Visible = true;
            if (old != null) old.Dispose();
            pxPerPoint = pixelsPerPoint;
            CenterPage();
            AutoScrollPosition = keepScroll ? scroll : Point.Empty;
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            // Ctrl + roda = zoom (ditangani MainForm lewat event MouseWheel)
            if ((ModifierKeys & Keys.Control) == Keys.Control) { base.OnMouseWheel(e); return; }

            int before = VerticalScroll.Value;
            bool scrollable = VerticalScroll.Visible;
            base.OnMouseWheel(e);
            if (scrollable && VerticalScroll.Value != before) { wheelAccum = 0; return; }   // masih menggulung halaman ini

            // sudah di ujung atas / bawah halaman -> pindah halaman
            wheelAccum += e.Delta;
            if (Math.Abs(wheelAccum) < 120) return;              // touchpad: kumpulkan dulu
            int dir = wheelAccum < 0 ? 1 : -1;
            wheelAccum = 0;
            RequestFlip(dir);
        }

        private void RequestFlip(int dir)
        {
            if ((DateTime.Now - lastFlip).TotalMilliseconds < 200) return;   // cegah loncat beberapa halaman
            lastFlip = DateTime.Now;
            var h = FlipRequested;
            if (h != null) h(dir);
        }

        /// <summary>Panah / jalur scrollbar ditekan padahal sudah di ujung halaman -> pindah halaman.</summary>
        protected override void OnScroll(ScrollEventArgs se)
        {
            base.OnScroll(se);
            if (se.ScrollOrientation != ScrollOrientation.VerticalScroll || se.NewValue != se.OldValue) return;
            if (se.Type == ScrollEventType.SmallIncrement || se.Type == ScrollEventType.LargeIncrement) RequestFlip(1);
            else if (se.Type == ScrollEventType.SmallDecrement || se.Type == ScrollEventType.LargeDecrement) RequestFlip(-1);
        }

        /// <summary>Gulir dengan keyboard: +1 = turun, -1 = naik; di ujung halaman pindah halaman.</summary>
        public void ScrollByKey(int dir, bool screenful)
        {
            int step = screenful ? Math.Max(60, ClientSize.Height - 60) : 60;
            int before = -AutoScrollPosition.Y;
            AutoScrollPosition = new Point(-AutoScrollPosition.X, Math.Max(0, before + dir * step));
            if (-AutoScrollPosition.Y == before) RequestFlip(dir);
        }

        // Windows 7 mengirim roda mouse ke kontrol yang sedang fokus (mis. daftar halaman di kiri),
        // bukan ke yang ditunjuk mouse. Bila mouse ada di atas halaman, teruskan ke sini.
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Application.AddMessageFilter(this);
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            Application.RemoveMessageFilter(this);
            base.OnHandleDestroyed(e);
        }

        public bool PreFilterMessage(ref Message m)
        {
            if (m.Msg != WM_MOUSEWHEEL || !IsHandleCreated || !HasPage || !Enabled) return false;
            if (m.HWnd == Handle || m.HWnd == pic.Handle) return false;      // sudah ke sini
            long lp = m.LParam.ToInt64();
            IntPtr under = WindowFromPoint(new Point((short)(lp & 0xFFFF), (short)((lp >> 16) & 0xFFFF)));
            if (under != Handle && under != pic.Handle) return false;
            Control top = TopLevelControl;
            if (top == null || !IsWindowEnabled(top.Handle)) return false;   // ada jendela dialog terbuka
            SendMessage(Handle, m.Msg, m.WParam, m.LParam);
            return true;
        }

        /// <summary>Gulung ke bagian bawah halaman (dipakai saat mundur ke halaman sebelumnya).</summary>
        public void ScrollToEnd()
        {
            AutoScrollPosition = new Point(-AutoScrollPosition.X, pic.Height + 100);
        }

        public void ClearPage()
        {
            Image old = pic.Image;
            pic.Image = null;
            pic.Size = new Size(1, 1);
            pic.Visible = false;
            if (old != null) old.Dispose();
        }

        private void CenterPage()
        {
            int x = Math.Max(10, (ClientSize.Width - pic.Width) / 2);
            pic.Location = new Point(x + AutoScrollPosition.X, 10 + AutoScrollPosition.Y);
            AutoScrollMinSize = new Size(pic.Width + 20, pic.Height + 20);
        }

        private void OnPicMouseDown(object sender, MouseEventArgs e)
        {
            Focus();
            if (e.Button != MouseButtons.Left || pic.Image == null) return;
            if (mode == PickMode.Click)
            {
                var h = PointPicked;
                if (h != null) h(new PointF(e.X / pxPerPoint, e.Y / pxPerPoint));
            }
            else if (mode == PickMode.Drag)
            {
                dragStart = e.Location;
                dragRect = Rectangle.Empty;
            }
        }

        private void OnPicMouseMove(object sender, MouseEventArgs e)
        {
            if (dragStart == null) return;
            Point a = dragStart.Value;
            int x = Math.Max(0, Math.Min(e.X, pic.Width - 1)), y = Math.Max(0, Math.Min(e.Y, pic.Height - 1));
            dragRect = Rectangle.FromLTRB(Math.Min(a.X, x), Math.Min(a.Y, y), Math.Max(a.X, x), Math.Max(a.Y, y));
            pic.Invalidate();
        }

        private void RaiseRightClick(Point screen)
        {
            var h = RightClicked;
            if (h != null) h(screen);
        }

        private void OnPicMouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right && dragStart == null)
            {
                LastRightClickPoint = new PointF(e.X / pxPerPoint, e.Y / pxPerPoint);
                RaiseRightClick(pic.PointToScreen(e.Location));
                return;
            }
            if (dragStart == null) return;
            Rectangle r = dragRect;
            dragStart = null;
            dragRect = Rectangle.Empty;
            pic.Invalidate();
            if (r.Width > 4 && r.Height > 4)
            {
                var h = RectPicked;
                if (h != null)
                    h(new RectangleF(r.X / pxPerPoint, r.Y / pxPerPoint, r.Width / pxPerPoint, r.Height / pxPerPoint));
            }
        }

        private void OnPicPaint(object sender, PaintEventArgs e)
        {
            if (dragRect.IsEmpty) return;
            using (var fill = new SolidBrush(Color.FromArgb(50, 255, 0, 0)))
            using (var pen = new Pen(Color.Red, 1.5f) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dash })
            {
                e.Graphics.FillRectangle(fill, dragRect);
                e.Graphics.DrawRectangle(pen, dragRect);
            }
        }
    }
}
