using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Threading;
using System.Windows.Forms;

namespace GaleriPro
{
    delegate void IndexHandler(int index);

    // Deretan thumbnail di bawah viewer (seperti ACDSee)
    class FilmStrip : Control
    {
        public List<string> Files;
        public IndexHandler Picked;
        int current, scroll, hover = -1;
        const int TileW = 86, Thumb = 70, Pad = 8;
        Dictionary<string, Bitmap> cache = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);
        HashSet<string> requested = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        List<string> queue = new List<string>();
        bool working;
        // v1.2.4: selama foto utama dimuat, thumbnail filmstrip ditahan dulu supaya foto yang dibuka tampil duluan
        bool paused;
        public bool Paused
        {
            get { return paused; }
            set { if (paused == value) return; paused = value; if (!value) Invalidate(); }
        }
        static readonly Color Back = Color.FromArgb(24, 25, 29);

        public FilmStrip(List<string> files)
        {
            Files = files;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Back;
            Height = Thumb + Pad * 2 + 6;
            Cursor = Cursors.Hand;
        }

        public void SetCurrent(int i)
        {
            current = i;
            int x = Pad + i * TileW;
            int want = x - (Width - TileW) / 2;
            scroll = Clamp(want);
            Invalidate();
        }

        public void Forget(string path)
        {
            Bitmap b;
            if (cache.TryGetValue(path, out b)) { b.Dispose(); cache.Remove(path); }
            requested.Remove(path);
            Invalidate();
        }

        int Clamp(int s)
        {
            int total = Pad * 2 + Files.Count * TileW;
            int max = Math.Max(0, total - Width);
            return Math.Max(0, Math.Min(max, s));
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            scroll = Clamp(scroll);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Back);
            using (Pen top = new Pen(Color.FromArgb(45, 47, 53))) g.DrawLine(top, 0, 0, Width, 0);
            if (Files == null || Files.Count == 0) return;
            int first = Math.Max(0, (scroll - Pad) / TileW);
            int last = Math.Min(Files.Count - 1, (scroll + Width) / TileW + 1);
            int y = Pad + 2;
            for (int i = first; i <= last; i++)
            {
                int x = Pad + i * TileW - scroll;
                Rectangle tile = new Rectangle(x + 4, y, TileW - 8, Thumb);
                string p = Files[i];
                Bitmap b;
                if (cache.TryGetValue(p, out b))
                    g.DrawImage(b, tile.X + (tile.Width - b.Width) / 2, tile.Y + (tile.Height - b.Height) / 2, b.Width, b.Height);
                else
                {
                    using (SolidBrush ph = new SolidBrush(Color.FromArgb(36, 38, 43))) g.FillRectangle(ph, tile);
                    if (!paused) Request(p);
                }
                if (i != current)
                {
                    int alpha = i == hover ? 0 : 90;
                    if (alpha > 0) using (SolidBrush dim = new SolidBrush(Color.FromArgb(alpha, Back))) g.FillRectangle(dim, tile);
                }
                MainForm.DrawExtBadge(g, Theme.ExtLabel(p), tile.Right - 2, tile.Bottom - 5);
                MetaInfo m = Db.Get(p);
                if (m != null && m.Label.Length > 0)
                    using (SolidBrush lb = new SolidBrush(Theme.LabelColor(m.Label))) g.FillRectangle(lb, tile.X, tile.Bottom - 4, tile.Width, 4);
                if (i == current)
                {
                    using (Pen sel = new Pen(Theme.Accent, 2.5f))
                    {
                        Rectangle r = tile; r.Inflate(2, 2);
                        g.DrawRectangle(sel, r);
                    }
                }
            }
        }

        void Request(string p)
        {
            if (requested.Contains(p)) return;
            requested.Add(p);
            lock (queue)
            {
                queue.Add(p);
                // hanya yang tampil di layar: yang sudah lewat dibuang, diminta lagi bila tampil kembali
                while (queue.Count > 40) { requested.Remove(queue[0]); queue.RemoveAt(0); }
                if (working) return;
                working = true;
            }
            Thread th = new Thread(delegate()
            {
                while (true)
                {
                    string path;
                    lock (queue)
                    {
                        if (queue.Count == 0) { working = false; return; }
                        path = queue[queue.Count - 1];
                        queue.RemoveAt(queue.Count - 1);
                    }
                    Bitmap b = ImageUtil.MakeThumb(path, Thumb, Back);
                    if (IsDisposed) { if (b != null) b.Dispose(); return; }
                    string pp = path;
                    try
                    {
                        BeginInvoke(new MethodInvoker(delegate
                        {
                            if (IsDisposed) { if (b != null) b.Dispose(); return; }
                            Bitmap old;
                            if (cache.TryGetValue(pp, out old)) old.Dispose();
                            if (b != null) cache[pp] = b;
                            Invalidate();
                        }));
                    }
                    catch { if (b != null) b.Dispose(); return; }
                }
            });
            th.IsBackground = true;
            th.Priority = ThreadPriority.BelowNormal;
            th.Start();
        }

        int IndexAt(int x)
        {
            int i = (x + scroll - Pad) / TileW;
            if (x + scroll - Pad < 0 || i < 0 || i >= Files.Count) return -1;
            return i;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int h = IndexAt(e.X);
            if (h != hover) { hover = h; Invalidate(); }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hover = -1; Invalidate();
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            int i = IndexAt(e.X);
            if (i >= 0 && Picked != null) Picked(i);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            scroll = Clamp(scroll - e.Delta / 120 * TileW * 2);
            Invalidate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                lock (queue) queue.Clear();
                foreach (Bitmap b in cache.Values) b.Dispose();
                cache.Clear();
            }
            base.Dispose(disposing);
        }
    }
}
