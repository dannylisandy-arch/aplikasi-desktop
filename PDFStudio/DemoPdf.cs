using System;
using PdfSharp;
using PdfSharp.Drawing;
using PdfSharp.Drawing.Layout;
using PdfSharp.Pdf;

namespace PDFStudio
{
    /// <summary>Data demo: PDF contoh 3 halaman (berwarna) untuk mencoba semua fitur.</summary>
    internal static class DemoPdf
    {
        public const string FileName = "Contoh-PDF-Studio.pdf";

        public static byte[] Create()
        {
            using (var doc = new PdfDocument())
            {
                doc.Info.Title = "Contoh PDF Studio";
                doc.Info.Author = AppInfo.Credit;

                var title = PdfOps.Font(22, true);
                var h2 = PdfOps.Font(14, true);
                var body = PdfOps.Font(10.5);
                var small = PdfOps.Font(8.5);
                var blue = new XSolidBrush(XColor.FromArgb(255, 30, 90, 170));

                // ---------- Halaman 1: surat / faktur ----------
                var p1 = NewPage(doc);
                using (var g = XGraphics.FromPdfPage(p1))
                {
                    g.DrawRectangle(blue, 0, 0, p1.Width.Point, 70);
                    g.DrawString("PT Contoh Sejahtera", title, XBrushes.White, new XPoint(40, 45));
                    g.DrawString("Dokumen Contoh — PDF Studio", h2, XBrushes.Black, new XPoint(40, 110));

                    var tf = new XTextFormatter(g);
                    tf.DrawString(
                        "Ini adalah dokumen contoh untuk mencoba fitur PDF Studio: tambah teks, tutup & ganti teks, " +
                        "tanda tangan, watermark, putar dan hapus halaman, gabung dan pisah PDF, kompres, ubah ke " +
                        "abu-abu atau hitam putih, konversi ke Word dan gambar, serta OCR.\n\n" +
                        "Halaman ini sengaja dibuat berwarna agar perbedaan ukuran file sebelum dan sesudah " +
                        "diubah ke hitam putih / abu-abu terlihat jelas.",
                        body, XBrushes.Black, new XRect(40, 125, p1.Width.Point - 80, 110), XStringFormats.TopLeft);

                    g.DrawString("FAKTUR No. INV-2026-0117", h2, XBrushes.Black, new XPoint(40, 265));
                    string[,] rows =
                    {
                        { "No", "Barang", "Qty", "Harga", "Jumlah" },
                        { "1", "Kertas A4 80gr", "10 rim", "Rp 52.000", "Rp 520.000" },
                        { "2", "Tinta printer hitam", "4 botol", "Rp 85.000", "Rp 340.000" },
                        { "3", "Map plastik", "50 pcs", "Rp 3.500", "Rp 175.000" },
                        { "4", "Jasa pengiriman", "1", "Rp 45.000", "Rp 45.000" }
                    };
                    double[] cols = { 40, 75, 260, 330, 430 };
                    double y = 280;
                    for (int r = 0; r < rows.GetLength(0); r++)
                    {
                        if (r == 0) g.DrawRectangle(new XSolidBrush(XColor.FromArgb(255, 220, 232, 248)), 40, y, p1.Width.Point - 80, 22);
                        else if (r % 2 == 0) g.DrawRectangle(new XSolidBrush(XColor.FromArgb(255, 246, 246, 246)), 40, y, p1.Width.Point - 80, 22);
                        for (int c = 0; c < cols.Length; c++)
                            g.DrawString(rows[r, c], r == 0 ? PdfOps.Font(10.5, true) : body, XBrushes.Black, new XPoint(cols[c] + 4, y + 15));
                        y += 22;
                    }
                    g.DrawLine(new XPen(XColors.Gray, 0.8), 40, y + 4, p1.Width.Point - 40, y + 4);
                    g.DrawString("TOTAL", PdfOps.Font(11, true), XBrushes.Black, new XPoint(330, y + 22));
                    g.DrawString("Rp 1.080.000", PdfOps.Font(11, true), blue, new XPoint(434, y + 22));

                    // Kotak warna-warni (untuk membandingkan hasil abu-abu)
                    XColor[] colors =
                    {
                        XColor.FromArgb(255, 231, 76, 60), XColor.FromArgb(255, 241, 196, 15),
                        XColor.FromArgb(255, 46, 204, 113), XColor.FromArgb(255, 52, 152, 219),
                        XColor.FromArgb(255, 155, 89, 182)
                    };
                    for (int i = 0; i < colors.Length; i++)
                        g.DrawRectangle(new XSolidBrush(colors[i]), 40 + i * 104, 520, 96, 60);
                    g.DrawString("Contoh area berwarna", small, XBrushes.DimGray, new XPoint(40, 595));

                    Footer(g, p1, 1, 3, small);
                }

                // ---------- Halaman 2: laporan grafik ----------
                var p2 = NewPage(doc);
                using (var g = XGraphics.FromPdfPage(p2))
                {
                    g.DrawString("Laporan Penjualan Semester 2 (contoh)", h2, XBrushes.Black, new XPoint(40, 60));
                    string[] months = { "Jul", "Agu", "Sep", "Okt", "Nov", "Des" };
                    int[] values = { 120, 150, 135, 180, 210, 240 };
                    double baseY = 380, x = 70;
                    g.DrawLine(XPens.Black, 60, baseY, 520, baseY);
                    for (int i = 0; i < months.Length; i++)
                    {
                        double h = values[i];
                        var c = XColor.FromArgb(255, 30 + i * 30, 120, 200 - i * 20);
                        g.DrawRectangle(new XSolidBrush(c), x, baseY - h, 50, h);
                        g.DrawString(values[i] + " jt", small, XBrushes.Black, new XPoint(x + 8, baseY - h - 6));
                        g.DrawString(months[i], body, XBrushes.Black, new XPoint(x + 12, baseY + 16));
                        x += 75;
                    }
                    var tf = new XTextFormatter(g);
                    tf.DrawString(
                        "Penjualan naik setiap bulan, dengan puncak di bulan Desember. Coba fitur PDF ke Word untuk " +
                        "mengambil teks halaman ini, atau fitur Watermark untuk memberi tanda RAHASIA.",
                        body, XBrushes.Black, new XRect(40, 420, p2.Width.Point - 80, 80), XStringFormats.TopLeft);
                    Footer(g, p2, 2, 3, small);
                }

                // ---------- Halaman 3: area tanda tangan ----------
                var p3 = NewPage(doc);
                using (var g = XGraphics.FromPdfPage(p3))
                {
                    g.DrawString("Lembar Persetujuan", h2, XBrushes.Black, new XPoint(40, 60));
                    var tf = new XTextFormatter(g);
                    tf.DrawString(
                        "Gunakan menu Edit > Tanda Tangan, lalu klik pada kotak di bawah untuk menempelkan tanda tangan. " +
                        "Gunakan Edit > Tambah Teks untuk mengisi nama dan tanggal.",
                        body, XBrushes.Black, new XRect(40, 75, p3.Width.Point - 80, 60), XStringFormats.TopLeft);

                    var pen = new XPen(XColors.Gray, 0.8) { DashStyle = XDashStyle.Dash };
                    g.DrawRectangle(pen, 40, 170, 230, 110);
                    g.DrawRectangle(pen, 320, 170, 230, 110);
                    g.DrawString("Disetujui oleh,", body, XBrushes.Black, new XPoint(46, 186));
                    g.DrawString("Diketahui oleh,", body, XBrushes.Black, new XPoint(326, 186));
                    g.DrawString("Nama: ____________________", body, XBrushes.Black, new XPoint(40, 305));
                    g.DrawString("Nama: ____________________", body, XBrushes.Black, new XPoint(320, 305));
                    g.DrawString("Tanggal: __________________", body, XBrushes.Black, new XPoint(40, 325));
                    g.DrawString("Tanggal: __________________", body, XBrushes.Black, new XPoint(320, 325));
                    Footer(g, p3, 3, 3, small);
                }

                return PdfOps.ToBytes(doc);
            }
        }

        private static PdfPage NewPage(PdfDocument doc)
        {
            var p = doc.AddPage();
            p.Width = XUnit.FromPoint(595);
            p.Height = XUnit.FromPoint(842);
            return p;
        }

        private static void Footer(XGraphics g, PdfPage p, int no, int total, XFont font)
        {
            double y = p.Height.Point - 30;
            g.DrawLine(new XPen(XColors.LightGray, 0.6), 40, y - 12, p.Width.Point - 40, y - 12);
            g.DrawString(AppInfo.Title + " — " + AppInfo.Credit, font, XBrushes.Gray, new XPoint(40, y));
            g.DrawString("Halaman " + no + " dari " + total, font, XBrushes.Gray, new XPoint(p.Width.Point - 110, y));
        }
    }
}
