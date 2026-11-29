using System;
using System.Linq;
using System.Windows.Forms;

namespace PDFStudio
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) =>
                MessageBox.Show("Terjadi kesalahan:\n\n" + e.Exception.Message, AppInfo.Title,
                    MessageBoxButtons.OK, MessageBoxIcon.Error);

            // Dipanggil oleh installer / uninstaller
            if (args != null && args.Length > 0 && args[0] == "--set-default")
            {
                try { FileAssoc.MakeDefaultInteractive(null, true); } catch { }
                return;
            }
            if (args != null && args.Length > 0 && args[0] == "--unregister")
            {
                try { FileAssoc.Unregister(); } catch { }
                return;
            }

            // Sudah ada jendela PDF Studio? Kirim file ke sana (dibuka sebagai tab), lalu selesai.
            bool primary = SingleInstance.TryBecomePrimary();
            if (!primary && SingleInstance.SendToPrimary(args)) return;

            // "--merge file.pdf" = dari klik kanan Explorer > Gabungkan dengan PDF Studio
            bool merge = args != null && args.Length > 0 && args[0] == "--merge";
            string[] files = (args ?? new string[0]).Where(a => !a.StartsWith("--")).ToArray();
            string startFile = !merge && files.Length > 0 ? files[0] : null;
            var form = new MainForm(startFile, merge ? files : null);
            if (primary) SingleInstance.StartServer(form.ReceiveFromOtherInstance);
            Application.Run(form);
            if (primary) SingleInstance.Stop();
        }
    }
}
