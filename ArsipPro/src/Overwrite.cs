using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace ArsipPro
{
    public enum OwChoice { Overwrite, Skip, Rename, Cancel }

    // Pilihan saat file tujuan sudah ada (mirip WinRAR)
    public class OverwriteDialog : Form
    {
        public OwChoice Choice = OwChoice.Cancel;
        public bool ApplyAll;
        public bool NewerOnly;

        public static readonly string[] ModeNames = new string[] {
            "Tanyakan dulu", "Ganti nama otomatis (simpan keduanya)", "Timpa semua", "Lewati (simpan file lama)", "Timpa bila file dari arsip lebih baru" };
        public static readonly string[] ModeCodes = new string[] { "ask", "-aou", "-aoa", "-aos", "newer" };

        public static int IndexOf(string code)
        {
            for (int i = 0; i < ModeCodes.Length; i++) if (ModeCodes[i] == code) return i;
            return 0;
        }

        public OverwriteDialog(string relPath, string existingPath, ArchiveEntry incoming, int index, int total)
        {
            Ui.SetupDialog(this, "File sudah ada - " + AppInfo.TitleWithVersion, 560, 300);
            Label t = Ui.Lbl(this, "Folder tujuan sudah berisi file dengan nama yang sama:", 16, 12, 528);
            t.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            Label n = Ui.Lbl(this, Path.GetFileName(existingPath), 16, 36, 528);
            n.Font = new Font("Segoe UI", 11f, FontStyle.Bold); n.Height = 24; n.AutoEllipsis = true;
            Label p = Ui.Lbl(this, relPath, 16, 60, 528); p.Tag = "muted"; p.AutoEllipsis = true;

            long oldSize = 0; DateTime oldDate = DateTime.MinValue;
            try { FileInfo fi = new FileInfo(existingPath); oldSize = fi.Length; oldDate = fi.LastWriteTime; } catch { }
            string newer = "";
            if (incoming.Modified != DateTime.MinValue && oldDate != DateTime.MinValue)
            {
                if (incoming.Modified > oldDate.AddSeconds(2)) newer = "   (file arsip LEBIH BARU)";
                else if (incoming.Modified < oldDate.AddSeconds(-2)) newer = "   (file lama lebih baru)";
                else newer = "   (tanggal sama)";
            }
            Ui.Lbl(this, "File yang sudah ada :  " + Engine.FormatSize(oldSize) + "   " + Fmt(oldDate), 16, 90, 528);
            Label nw = Ui.Lbl(this, "File baru dari arsip :  " + Engine.FormatSize(incoming.Size) + "   " + Fmt(incoming.Modified) + newer, 16, 112, 528);
            Label cnt = Ui.Lbl(this, "Konflik " + index + " dari " + total, 16, 138, 300); cnt.Tag = "muted";

            Button bOw = Ui.Btn(this, "Timpa", 16, 168, 170);
            Button bSkip = Ui.Btn(this, "Lewati (simpan lama)", 194, 168, 170);
            Button bRen = Ui.Btn(this, "Ganti nama", 372, 168, 172);
            Button bOwAll = Ui.Btn(this, "Timpa semua", 16, 204, 170);
            Button bSkipAll = Ui.Btn(this, "Lewati semua", 194, 204, 170);
            Button bRenAll = Ui.Btn(this, "Ganti nama semua", 372, 204, 172);
            Button bNewer = Ui.Btn(this, "Timpa hanya yang lebih baru (semua)", 16, 252, 348);
            Button bCancel = Ui.Btn(this, "Batal ekstrak", 372, 252, 172);
            bOw.Tag = "accent";

            bOw.Click += delegate { Done(OwChoice.Overwrite, false, false); };
            bSkip.Click += delegate { Done(OwChoice.Skip, false, false); };
            bRen.Click += delegate { Done(OwChoice.Rename, false, false); };
            bOwAll.Click += delegate { Done(OwChoice.Overwrite, true, false); };
            bSkipAll.Click += delegate { Done(OwChoice.Skip, true, false); };
            bRenAll.Click += delegate { Done(OwChoice.Rename, true, false); };
            bNewer.Click += delegate { Done(OwChoice.Overwrite, true, true); };
            bCancel.Click += delegate { Done(OwChoice.Cancel, false, false); };
            CancelButton = bCancel;
            AcceptButton = bOw;
            Theme.Apply(this);
            if (newer.Contains("LEBIH BARU")) nw.ForeColor = Color.FromArgb(22, 163, 74);
        }

        static string Fmt(DateTime d)
        {
            return d == DateTime.MinValue ? "(tanggal tidak diketahui)" : d.ToString("yyyy-MM-dd HH:mm:ss");
        }

        void Done(OwChoice c, bool all, bool newerOnly)
        {
            Choice = c; ApplyAll = all; NewerOnly = newerOnly;
            DialogResult = DialogResult.OK;
            Close();
        }
    }

    // Menyusun rencana ekstrak bila ada file tujuan yang sudah ada
    public static class ExtractPlanner
    {
        // Entri yang ikut diekstrak (names = null berarti semua; "folder\*" diabaikan karena "folder" sudah mencakup isinya)
        static List<ArchiveEntry> InScope(ArchiveListing L, IList<string> names)
        {
            if (names == null || names.Count == 0) return new List<ArchiveEntry>(L.Entries);
            List<string> roots = new List<string>();
            foreach (string n in names) if (!n.EndsWith("\\*")) roots.Add(n);
            List<ArchiveEntry> r = new List<ArchiveEntry>();
            foreach (ArchiveEntry e in L.Entries)
            {
                foreach (string root in roots)
                {
                    if (string.Equals(e.Path, root, StringComparison.OrdinalIgnoreCase) ||
                        e.Path.StartsWith(root + "\\", StringComparison.OrdinalIgnoreCase)) { r.Add(e); break; }
                }
            }
            return r;
        }

        static string DestFor(ExtractOptions o, ArchiveEntry e)
        {
            return Path.Combine(o.Dest, o.KeepPaths ? e.Path : e.Name);
        }

        static ExtractOptions WithMode(ExtractOptions o, string mode)
        {
            ExtractOptions c = new ExtractOptions();
            c.Dest = o.Dest; c.SubFolder = o.SubFolder; c.KeepPaths = o.KeepPaths; c.OpenAfter = o.OpenAfter;
            c.DeleteArchive = o.DeleteArchive; c.Password = o.Password; c.Overwrite = mode;
            return c;
        }

        // Mengembalikan pekerjaan ekstrak siap jalan, atau null bila user membatalkan.
        public static JobWork Plan(IWin32Window owner, string archive, ExtractOptions o, IList<string> names)
        {
            string mode = o.Overwrite;
            if (mode != "ask" && mode != "newer")
                return delegate(ProgressForm pf) { return Ops.Extract(pf, archive, o, names); };

            ArchiveListing L;
            Cursor.Current = Cursors.WaitCursor;
            RunResult lr = Ops.List(archive, o.Password, out L);
            List<ArchiveEntry> scope = InScope(L, names);
            List<ArchiveEntry> conflicts = new List<ArchiveEntry>();
            if (lr.Ok || L.Entries.Count > 0)
            {
                foreach (ArchiveEntry e in scope)
                {
                    if (e.IsDir) continue;
                    try { if (File.Exists(DestFor(o, e))) conflicts.Add(e); } catch { }
                }
            }
            Cursor.Current = Cursors.Default;

            ExtractOptions all = WithMode(o, "-aoa");
            if (conflicts.Count == 0)
                return delegate(ProgressForm pf) { return Ops.Extract(pf, archive, all, names); };

            // Tentukan pilihan per file
            Dictionary<string, OwChoice> decision = new Dictionary<string, OwChoice>(StringComparer.OrdinalIgnoreCase);
            bool newerRule = mode == "newer";
            OwChoice allChoice = OwChoice.Cancel;
            bool haveAll = false;
            for (int i = 0; i < conflicts.Count; i++)
            {
                ArchiveEntry e = conflicts[i];
                string dst = DestFor(o, e);
                OwChoice c;
                if (newerRule)
                {
                    DateTime old = DateTime.MinValue;
                    try { old = File.GetLastWriteTime(dst); } catch { }
                    c = (e.Modified != DateTime.MinValue && e.Modified > old.AddSeconds(2)) ? OwChoice.Overwrite : OwChoice.Skip;
                }
                else if (haveAll) c = allChoice;
                else
                {
                    using (OverwriteDialog d = new OverwriteDialog(o.KeepPaths ? e.Path : e.Name, dst, e, i + 1, conflicts.Count))
                    {
                        if (owner == null) d.StartPosition = FormStartPosition.CenterScreen;
                        d.ShowDialog(owner);
                        if (d.Choice == OwChoice.Cancel) return null;
                        c = d.Choice;
                        if (d.NewerOnly) { newerRule = true; i--; continue; }
                        if (d.ApplyAll) { haveAll = true; allChoice = c; }
                    }
                }
                decision[e.Path] = c;
            }

            // Semua pilihan sama -> cukup satu kali jalan
            bool anySkip = false, anyRen = false, anyOw = false;
            foreach (OwChoice c in decision.Values)
            {
                if (c == OwChoice.Skip) anySkip = true;
                else if (c == OwChoice.Rename) anyRen = true;
                else anyOw = true;
            }
            if (!anySkip && !anyRen) return delegate(ProgressForm pf) { return Ops.Extract(pf, archive, all, names); };
            if (!anyOw && !anyRen)
            {
                ExtractOptions sk = WithMode(o, "-aos");
                return delegate(ProgressForm pf) { return Ops.Extract(pf, archive, sk, names); };
            }
            if (!anyOw && !anySkip)
            {
                ExtractOptions rn = WithMode(o, "-aou");
                return delegate(ProgressForm pf) { return Ops.Extract(pf, archive, rn, names); };
            }

            // Campuran: daftar eksplisit per kelompok (file + folder kosong)
            List<string> listOw = new List<string>();
            List<string> listRen = new List<string>();
            Dictionary<string, bool> hasChild = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            foreach (ArchiveEntry e in scope)
            {
                int k = e.Path.LastIndexOf('\\');
                if (k > 0) hasChild[e.Path.Substring(0, k)] = true;
            }
            foreach (ArchiveEntry e in scope)
            {
                if (e.IsDir) { if (!hasChild.ContainsKey(e.Path)) listOw.Add(e.Path); continue; }
                OwChoice c;
                if (!decision.TryGetValue(e.Path, out c)) { listOw.Add(e.Path); continue; }
                if (c == OwChoice.Overwrite) listOw.Add(e.Path);
                else if (c == OwChoice.Rename) listRen.Add(e.Path);
            }
            ExtractOptions ren = WithMode(o, "-aou");
            return delegate(ProgressForm pf)
            {
                RunResult r1 = null, r2 = null;
                if (listOw.Count > 0)
                {
                    r1 = Ops.Extract(pf, archive, all, listOw);
                    if (!r1.Ok) return r1;
                }
                if (listRen.Count > 0)
                {
                    r2 = Ops.Extract(pf, archive, ren, listRen);
                    if (!r2.Ok || r1 == null) return r2;
                    if (r2.ExitCode > r1.ExitCode) return r2;
                }
                return r1 ?? r2 ?? new RunResult();
            };
        }
    }
}
