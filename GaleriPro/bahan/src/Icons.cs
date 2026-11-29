using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace GaleriPro
{
    // Ikon vektor digambar sendiri dengan GDI+ (tidak bergantung font simbol / emoji, aman di Windows 7)
    static class Icons
    {
        static Dictionary<string, Bitmap> cache = new Dictionary<string, Bitmap>();

        public static Bitmap Get(string name, int size)
        {
            return Get(name, size, Theme.Text);
        }

        public static Bitmap Get(string name, int size, Color c)
        {
            string key = name + "|" + size + "|" + c.ToArgb();
            Bitmap b;
            if (cache.TryGetValue(key, out b)) return b;
            b = Draw(name, size, c);
            cache[key] = b;
            return b;
        }

        static Bitmap Draw(string name, int size, Color c)
        {
            Bitmap b = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            bool flip = false;
            using (Graphics g = Graphics.FromImage(b))
            using (Pen p = new Pen(c, 1.9f))
            using (SolidBrush br = new SolidBrush(c))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.ScaleTransform(size / 24f, size / 24f);
                p.StartCap = LineCap.Round; p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round;
                switch (name)
                {
                    case "prev": g.DrawLines(p, Pts(15, 5, 8, 12, 15, 19)); break;
                    case "next": g.DrawLines(p, Pts(9, 5, 16, 12, 9, 19)); break;
                    case "zoomin":
                    case "zoomout":
                        g.DrawEllipse(p, 3.5f, 3.5f, 13, 13);
                        g.DrawLine(p, 15, 15, 20.5f, 20.5f);
                        g.DrawLine(p, 7, 10, 13, 10);
                        if (name == "zoomin") g.DrawLine(p, 10, 7, 10, 13);
                        break;
                    case "fit":
                        g.DrawLines(p, Pts(4, 9, 4, 4, 9, 4)); g.DrawLines(p, Pts(15, 4, 20, 4, 20, 9));
                        g.DrawLines(p, Pts(20, 15, 20, 20, 15, 20)); g.DrawLines(p, Pts(9, 20, 4, 20, 4, 15));
                        break;
                    case "actual":
                        g.DrawRectangle(p, 3, 5, 18, 14);
                        using (Font f = new Font("Segoe UI", 7f, FontStyle.Bold, GraphicsUnit.Pixel))
                        using (StringFormat sf = new StringFormat())
                        {
                            sf.Alignment = StringAlignment.Center; sf.LineAlignment = StringAlignment.Center;
                            g.DrawString("1:1", f, br, new RectangleF(3, 5, 18, 14), sf);
                        }
                        break;
                    case "rotl": flip = true; ArcArrow(g, p, br); break;
                    case "rotr":
                    case "refresh": ArcArrow(g, p, br); break;
                    case "crop":
                        g.DrawLines(p, Pts(7, 2, 7, 17, 22, 17));
                        g.DrawLines(p, Pts(2, 7, 17, 7, 17, 22));
                        break;
                    case "undo":
                        g.DrawLine(p, 5, 9, 14, 9);
                        g.DrawArc(p, 9, 9, 10, 10, 270, 180);
                        g.DrawLine(p, 14, 19, 8, 19);
                        g.DrawLines(p, Pts(9, 5, 5, 9, 9, 13));
                        break;
                    case "save":
                        g.DrawLines(p, Pts(4, 4, 17, 4, 20, 7, 20, 20, 4, 20, 4, 4));
                        g.DrawRectangle(p, 8, 4, 7, 5);
                        g.DrawRectangle(p, 7, 13, 10, 7);
                        break;
                    case "delete":
                        g.DrawLine(p, 4, 7, 20, 7);
                        g.DrawLines(p, Pts(9, 7, 9, 4, 15, 4, 15, 7));
                        g.DrawLines(p, Pts(6, 7, 7, 20, 17, 20, 18, 7));
                        g.DrawLine(p, 10, 10.5f, 10, 16.5f); g.DrawLine(p, 14, 10.5f, 14, 16.5f);
                        break;
                    case "star":
                        g.FillPolygon(br, Star(12, 12.5f, 10, 4.2f));
                        break;
                    case "play": g.FillPolygon(br, Pts(8, 5, 19, 12, 8, 19)); break;
                    case "pause": g.FillRectangle(br, 7, 5, 3.5f, 14); g.FillRectangle(br, 13.5f, 5, 3.5f, 14); break;
                    case "full":
                        g.DrawLines(p, Pts(4, 9, 4, 4, 9, 4)); g.DrawLine(p, 4, 4, 9.5f, 9.5f);
                        g.DrawLines(p, Pts(15, 4, 20, 4, 20, 9)); g.DrawLine(p, 20, 4, 14.5f, 9.5f);
                        g.DrawLines(p, Pts(20, 15, 20, 20, 15, 20)); g.DrawLine(p, 20, 20, 14.5f, 14.5f);
                        g.DrawLines(p, Pts(9, 20, 4, 20, 4, 15)); g.DrawLine(p, 4, 20, 9.5f, 14.5f);
                        break;
                    case "info":
                        g.DrawEllipse(p, 3, 3, 18, 18);
                        g.FillEllipse(br, 10.8f, 6.6f, 2.4f, 2.4f);
                        g.DrawLine(p, 12, 11, 12, 17);
                        break;
                    case "edit":
                        g.DrawPolygon(p, Pts(15, 4, 20, 9, 9, 20, 4, 20, 4, 15));
                        g.DrawLine(p, 12.5f, 6.5f, 17.5f, 11.5f);
                        break;
                    case "back": g.DrawLine(p, 19, 12, 5, 12); g.DrawLines(p, Pts(11, 6, 5, 12, 11, 18)); break;
                    case "forward": g.DrawLine(p, 5, 12, 19, 12); g.DrawLines(p, Pts(13, 6, 19, 12, 13, 18)); break;
                    case "up": g.DrawLine(p, 12, 19, 12, 5); g.DrawLines(p, Pts(6, 11, 12, 5, 18, 11)); break;
                    case "batch":
                        g.DrawLines(p, Pts(8, 7, 8, 4, 21, 4, 21, 14, 18, 14));
                        g.DrawRectangle(p, 3, 8, 14, 12);
                        g.DrawLines(p, Pts(5, 18, 9, 13, 12, 16, 14, 14, 16, 18));
                        break;
                    case "view":
                        using (GraphicsPath gp = new GraphicsPath())
                        {
                            gp.AddBezier(2, 12, 7, 5, 17, 5, 22, 12);
                            gp.AddBezier(22, 12, 17, 19, 7, 19, 2, 12);
                            g.DrawPath(p, gp);
                        }
                        g.FillEllipse(br, 9, 9, 6, 6);
                        break;
                    case "film":
                        g.DrawRectangle(p, 3, 5, 18, 14);
                        g.DrawLine(p, 3, 9, 21, 9); g.DrawLine(p, 3, 15, 21, 15);
                        g.DrawLine(p, 9, 9, 9, 15); g.DrawLine(p, 15, 9, 15, 15);
                        break;
                    case "folder":
                        g.DrawLines(p, Pts(3, 7, 3, 19, 21, 19, 21, 8, 11, 8, 9, 5, 3, 5, 3, 7));
                        break;
                    case "text":
                        g.DrawLine(p, 5, 5, 19, 5);
                        g.DrawLine(p, 12, 5, 12, 20);
                        g.DrawLine(p, 9, 20, 15, 20);
                        g.DrawLine(p, 5, 5, 5, 7.5f); g.DrawLine(p, 19, 5, 19, 7.5f);
                        break;
                    case "erase":
                        g.DrawPolygon(p, Pts(14, 4, 21, 11, 12, 20, 6, 20, 3, 17));
                        g.DrawLine(p, 9, 9, 16, 16);
                        g.DrawLine(p, 12, 20, 21, 20);
                        g.FillEllipse(br, 18.5f, 2, 3, 3);
                        break;
                    case "print":
                        g.DrawLines(p, Pts(7, 9, 7, 3, 17, 3, 17, 9));
                        g.DrawLines(p, Pts(7, 17, 3, 17, 3, 9, 21, 9, 21, 17, 17, 17));
                        g.DrawRectangle(p, 7, 14, 10, 7);
                        g.FillEllipse(br, 17, 11, 2, 2);
                        break;
                    case "restore":
                        g.DrawLine(p, 4, 20, 15, 9);
                        g.DrawLine(p, 14, 7, 17, 10);
                        g.FillPolygon(br, Star(18, 5.5f, 3.2f, 1.3f));
                        g.FillPolygon(br, Star(8, 6, 2.2f, 0.9f));
                        g.FillPolygon(br, Star(19.5f, 15, 2f, 0.8f));
                        break;
                    case "glass":
                        g.DrawRectangle(p, 3, 3, 18, 18);
                        g.DrawLine(p, 7, 13, 13, 7);
                        g.DrawLine(p, 9, 17, 17, 9);
                        g.DrawLine(p, 15, 18, 18, 15);
                        break;
                    case "aidetect":
                        g.DrawEllipse(p, 3, 3, 13, 13);
                        g.DrawLine(p, 14.5f, 14.5f, 20.5f, 20.5f);
                        g.FillPolygon(br, Star(9.5f, 9.5f, 4.2f, 1.6f));
                        g.FillPolygon(br, Star(19, 4.5f, 2.4f, 0.9f));
                        break;
                    case "studio":
                        g.DrawLine(p, 4, 20, 14, 10);
                        g.FillPolygon(br, Star(17, 7, 5.5f, 2f));
                        g.FillPolygon(br, Star(7, 6, 2.6f, 1f));
                        g.FillPolygon(br, Star(19.5f, 17, 2.6f, 1f));
                        break;
                    case "collage":
                        g.DrawRectangle(p, 3, 4, 18, 16);
                        g.DrawLine(p, 11, 4, 11, 20);
                        g.DrawLine(p, 11, 12, 21, 12);
                        break;
                    case "camera":
                        g.DrawLines(p, Pts(3, 8, 7, 8, 9, 5, 15, 5, 17, 8, 21, 8, 21, 19, 3, 19, 3, 8));
                        g.DrawEllipse(p, 8, 9.5f, 8, 8);
                        break;
                    case "photo":
                        g.DrawRectangle(p, 3, 5, 18, 14);
                        g.DrawLines(p, Pts(5, 17, 10, 11, 14, 15, 16, 13, 19, 17));
                        g.FillEllipse(br, 14.5f, 7.5f, 3, 3);
                        break;
                }
            }
            if (flip) b.RotateFlip(RotateFlipType.RotateNoneFlipX);
            return b;
        }

        static PointF[] Pts(params float[] v)
        {
            PointF[] r = new PointF[v.Length / 2];
            for (int i = 0; i < r.Length; i++) r[i] = new PointF(v[i * 2], v[i * 2 + 1]);
            return r;
        }

        // panah melingkar searah jarum jam
        static void ArcArrow(Graphics g, Pen p, Brush br)
        {
            float cx = 12, cy = 13, r = 7;
            g.DrawArc(p, cx - r, cy - r, r * 2, r * 2, 20, 270);
            double a = 290 * Math.PI / 180;
            float ex = cx + (float)(Math.Cos(a) * r), ey = cy + (float)(Math.Sin(a) * r);
            float dx = (float)-Math.Sin(a), dy = (float)Math.Cos(a);
            float nx = -dy, ny = dx;
            PointF tip = new PointF(ex + dx * 3.2f, ey + dy * 3.2f);
            PointF b1 = new PointF(ex - dx * 1.2f + nx * 3.2f, ey - dy * 1.2f + ny * 3.2f);
            PointF b2 = new PointF(ex - dx * 1.2f - nx * 3.2f, ey - dy * 1.2f - ny * 3.2f);
            g.FillPolygon(br, new PointF[] { tip, b1, b2 });
        }

        public static PointF[] Star(float cx, float cy, float outer, float inner)
        {
            PointF[] pts = new PointF[10];
            for (int i = 0; i < 10; i++)
            {
                double a = -Math.PI / 2 + i * Math.PI / 5;
                float rr = i % 2 == 0 ? outer : inner;
                pts[i] = new PointF(cx + (float)(Math.Cos(a) * rr), cy + (float)(Math.Sin(a) * rr));
            }
            return pts;
        }

        // ---- title bar gelap (Windows 10 1809+ / 11). Windows 7/8 dilewati. ----
        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        public static void DarkTitleBar(Form f)
        {
            try
            {
                Version v = Environment.OSVersion.Version;
                if (v.Major < 10 || v.Build < 17763) return;
                int on = 1;
                int attr = v.Build >= 18985 ? 20 : 19;
                DwmSetWindowAttribute(f.Handle, attr, ref on, 4);
            }
            catch { }
        }
    }

    // Panel dengan double buffering (tanpa kedip)
    class BufferedPanel : Panel
    {
        public BufferedPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }
    }
}
