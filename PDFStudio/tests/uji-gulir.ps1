# Uji gulir halaman: menjalankan jendela PDF Studio asli dengan PDF contoh, lalu mengirim
# roda mouse / scrollbar / panah seperti pengguna dan memeriksa halaman yang tampil.
# Pakai: powershell -STA -File tests\uji-gulir.ps1 -Exe bin\Release\net48\PDFStudio.exe
param([Parameter(Mandatory=$true)][string]$Exe)
$ErrorActionPreference = 'Stop'
$Exe = (Resolve-Path $Exe).Path
Add-Type -IgnoreWarnings -ReferencedAssemblies System.Windows.Forms, System.Drawing -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

public static class UjiGulir
{
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, int m, IntPtr w, IntPtr l);
    const BindingFlags BF = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static Form form; static Type t; static int gagal;

    static object F(string n) { return t.GetField(n, BF).GetValue(form); }
    static void Call(string n, params object[] a) { t.GetMethod(n, BF).Invoke(form, a); }
    static int Page { get { return (int)t.GetProperty("pageIndex", BF).GetValue(form, null) + 1; } }
    static void Pump(int ms)
    {
        DateTime end = DateTime.Now.AddMilliseconds(ms);
        do { Application.DoEvents(); Thread.Sleep(5); } while (DateTime.Now < end);
    }
    static void Cek(string nama, bool ok, string info)
    {
        Console.WriteLine((ok ? "LULUS  " : "GAGAL  ") + nama + "  [" + info + "]");
        if (!ok) gagal++;
    }
    // Ulangi aksi, catat urutan halaman yang tampil, berhenti di halaman tujuan.
    static void Jalan(string nama, int dari, int tujuan, int maks, Action aksi)
    {
        Call("ShowPage", dari - 1, false); Pump(250);
        List<int> urut = new List<int>(); urut.Add(Page);
        int n = 0;
        for (; n < maks && Page != tujuan; n++)
        {
            aksi(); Pump(230);
            if (Page != urut[urut.Count - 1]) urut.Add(Page);
        }
        bool ok = Page == tujuan;
        for (int i = 1; i < urut.Count; i++) if (Math.Abs(urut[i] - urut[i - 1]) != 1) ok = false;
        Cek(nama, ok, "halaman " + string.Join(">", urut.ConvertAll(delegate(int x) { return x.ToString(); }).ToArray()) + ", " + n + " langkah");
    }

    public static int Main(string exe)
    {
        Assembly asm = Assembly.LoadFrom(exe);
        Console.WriteLine("Menguji PDF Studio " + asm.GetName().Version);
        t = asm.GetType("PDFStudio.MainForm");
        form = (Form)Activator.CreateInstance(t, BF, null, new object[] { null }, null);
        form.TopMost = true;
        form.Show(); form.Activate(); Pump(500);
        byte[] demo = (byte[])asm.GetType("PDFStudio.DemoPdf").GetMethod("Create", BF).Invoke(null, null);
        Call("LoadDocument", demo, null, null, "uji.pdf"); Pump(500);

        ScrollableControl v = (ScrollableControl)F("viewer");
        Control pic = v.Controls[0], thumbs = (Control)F("thumbs");
        object doc = t.GetProperty("view", BF).GetValue(form, null);
        int total = (int)doc.GetType().GetProperty("PageCount").GetValue(doc, null);
        Console.WriteLine("PDF contoh " + total + " halaman, area tampil " + v.ClientSize + ", halaman " + pic.Size);
        if (total < 3) { Cek("PDF contoh minimal 3 halaman", false, total.ToString()); return gagal; }

        Point c = v.PointToScreen(new Point(v.ClientSize.Width / 2, v.ClientSize.Height / 2));
        IntPtr lp = new IntPtr((c.Y << 16) | (c.X & 0xFFFF));
        IntPtr turun = new IntPtr(-120 << 16), naik = new IntPtr(120 << 16);

        Jalan("Roda ke bawah di atas halaman", 1, total, 80, delegate { PostMessage(pic.Handle, 0x20A, turun, lp); });
        Jalan("Roda ke atas di atas halaman", total, 1, 80, delegate { PostMessage(pic.Handle, 0x20A, naik, lp); });
        thumbs.Focus();
        Jalan("Roda saat fokus di daftar halaman (Windows 7)", 1, total, 80, delegate { PostMessage(thumbs.Handle, 0x20A, turun, lp); });
        Jalan("Tombol panah bawah scrollbar", 1, total, 400, delegate { for (int i = 0; i < 20; i++) SendMessage(v.Handle, 0x115, new IntPtr(1), IntPtr.Zero); });
        Jalan("Klik jalur scrollbar", 1, total, 80, delegate { SendMessage(v.Handle, 0x115, new IntPtr(3), IntPtr.Zero); });
        Jalan("Klik jalur scrollbar ke atas", total, 1, 80, delegate { SendMessage(v.Handle, 0x115, new IntPtr(2), IntPtr.Zero); });
        v.Focus();
        Jalan("Panah bawah di keyboard", 1, total, 120, delegate { v.Focus(); PostMessage(v.Handle, 0x100, new IntPtr(0x28), IntPtr.Zero); });
        Jalan("Panah atas di keyboard", total, 1, 120, delegate { v.Focus(); PostMessage(v.Handle, 0x100, new IntPtr(0x26), IntPtr.Zero); });
        Jalan("Spasi di keyboard", 1, total, 80, delegate { v.Focus(); PostMessage(v.Handle, 0x100, new IntPtr(0x20), IntPtr.Zero); });
        Call("SetZoom", 0.25f); Pump(200);
        Jalan("Roda saat halaman muat satu layar", 1, total, 80, delegate { PostMessage(pic.Handle, 0x20A, turun, lp); });
        Call("SetZoom", 1f); Pump(200);

        // Naik kembali harus mendarat di bagian bawah halaman sebelumnya, turun di bagian atas halaman berikutnya
        Call("ShowPage", 1, false); Pump(250);
        PostMessage(pic.Handle, 0x20A, naik, lp); Pump(250);
        Cek("Mundur mendarat di bawah halaman", Page == 1 && v.VerticalScroll.Value > 0, "halaman " + Page + ", posisi " + v.VerticalScroll.Value);
        PostMessage(pic.Handle, 0x20A, turun, lp); Pump(250);
        Cek("Maju mendarat di atas halaman", Page == 2 && v.VerticalScroll.Value == 0, "halaman " + Page + ", posisi " + v.VerticalScroll.Value);

        form.Dispose();
        return gagal;
    }
}
'@
$gagal = [UjiGulir]::Main($Exe)
if ($gagal -gt 0) { Write-Host "$gagal uji gagal"; exit 1 }
Write-Host 'Semua uji gulir lulus'
