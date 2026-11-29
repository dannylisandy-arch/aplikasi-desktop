using System;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace ArsipPro
{
    public delegate RunResult JobWork(ProgressForm pf);

    // Jendela progres; pekerjaan dijalankan di thread terpisah, bisa dibatalkan
    public class ProgressForm : Form
    {
        Label lblStage, lblFile, lblTime;
        ProgressBar bar;
        Button btnCancel;
        JobWork work;
        Thread worker;
        Stopwatch sw = new Stopwatch();
        System.Windows.Forms.Timer timer;
        public ManualResetEvent CancelEvent = new ManualResetEvent(false);
        public RunResult Result;
        public Exception Error;
        volatile int pct = -1;
        volatile bool done;
        volatile string info = "";
        volatile string stage = "";

        public ProgressForm(string title, JobWork w)
        {
            work = w;
            Text = title + " - " + AppInfo.TitleWithVersion;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = true;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(480, 170);
            Font = new Font("Segoe UI", 9f);
            ShowInTaskbar = true;

            lblStage = new Label(); lblStage.Text = title; lblStage.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
            lblStage.SetBounds(16, 14, 448, 22); lblStage.UseMnemonic = false;
            lblFile = new Label(); lblFile.SetBounds(16, 40, 448, 20); lblFile.UseMnemonic = false; lblFile.AutoEllipsis = true; lblFile.Tag = "muted";
            bar = new ProgressBar(); bar.SetBounds(16, 66, 448, 22); bar.Style = ProgressBarStyle.Marquee; bar.MarqueeAnimationSpeed = 30;
            lblTime = new Label(); lblTime.SetBounds(16, 96, 300, 20); lblTime.Tag = "muted";
            btnCancel = new Button(); btnCancel.Text = "Batal"; btnCancel.SetBounds(364, 126, 100, 30);
            btnCancel.Click += delegate { RequestCancel(); };
            Controls.Add(lblStage); Controls.Add(lblFile); Controls.Add(bar); Controls.Add(lblTime); Controls.Add(btnCancel);
            CancelButton = btnCancel;

            timer = new System.Windows.Forms.Timer();
            timer.Interval = 150;
            timer.Tick += delegate { UpdateUi(); };
            Theme.Apply(this);
        }

        void RequestCancel()
        {
            CancelEvent.Set();
            btnCancel.Enabled = false;
            btnCancel.Text = "Membatalkan...";
        }

        public void Report(int percent, string information)
        {
            pct = percent;
            if (information != null) info = information;
        }

        public void SetStage(string s)
        {
            stage = s;
            pct = -1;
            info = "";
        }

        public bool Canceled { get { return CancelEvent.WaitOne(0); } }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            sw.Start();
            timer.Start();
            worker = new Thread(delegate()
            {
                try { Result = work(this); }
                catch (Exception ex) { Error = ex; }
                done = true;
                try { BeginInvoke((MethodInvoker)delegate { Finish(); }); } catch { }
            });
            worker.IsBackground = true;
            worker.Start();
        }

        void Finish()
        {
            timer.Stop();
            DialogResult = DialogResult.OK;
            Close();
        }

        void UpdateUi()
        {
            if (stage.Length > 0) lblStage.Text = stage;
            int p = pct;
            if (p >= 0)
            {
                if (bar.Style != ProgressBarStyle.Continuous) bar.Style = ProgressBarStyle.Continuous;
                bar.Value = Math.Max(0, Math.Min(100, p));
            }
            else if (bar.Style != ProgressBarStyle.Marquee) bar.Style = ProgressBarStyle.Marquee;
            lblFile.Text = info;
            TimeSpan t = sw.Elapsed;
            string s = string.Format("Waktu: {0:00}:{1:00}:{2:00}", (int)t.TotalHours, t.Minutes, t.Seconds);
            if (p > 0) s += "   " + p + "%";
            lblTime.Text = s;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (worker != null && !done)
            {
                // jangan tutup selagi bekerja: batalkan dulu
                e.Cancel = true;
                RequestCancel();
                return;
            }
            base.OnFormClosing(e);
        }

        // Jalankan pekerjaan dengan dialog progres. Hasil null bila terjadi exception (pesan sudah ditampilkan)
        public static RunResult RunJob(IWin32Window owner, string title, JobWork w)
        {
            using (ProgressForm pf = new ProgressForm(title, w))
            {
                if (owner == null) pf.StartPosition = FormStartPosition.CenterScreen;
                pf.ShowDialog(owner);
                if (pf.Error != null)
                {
                    MessageBox.Show(owner, "Terjadi kesalahan:\r\n" + pf.Error.Message, AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return null;
                }
                return pf.Result;
            }
        }
    }
}
