using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.IO;
using System.Management;
using System.Printing;
using System.Windows.Forms;

namespace EpsonPrintMonitor
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            // Register for the current Windows user so the monitor starts again
            // automatically after sign-in/restart. No administrator rights required.
            RegisterStartup();

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MonitorForm());
        }

        private static void RegisterStartup()
        {
            try
            {
                string runKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
                using (Microsoft.Win32.RegistryKey key =
                    Microsoft.Win32.Registry.CurrentUser.OpenSubKey(runKey, true) ??
                    Microsoft.Win32.Registry.CurrentUser.CreateSubKey(runKey))
                {
                    if (key != null)
                    {
                        string exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
                        key.SetValue("EpsonL3210PrintMonitor", "\"" + exePath + "\"");
                    }
                }
            }
            catch
            {
                // If Windows policy blocks startup registration, the app can still run manually.
            }
        }
    }

    public class MonitorForm : Form
    {
        private readonly Timer pollTimer;
        private readonly Timer themeTimer;
        private readonly NaturePanel scene;
        private readonly Label titleLabel, statusLabel, progressLabel, detailLabel, footerLabel;
        private readonly ProgressBar progressBar;
        private int themeIndex;
        private int trackedJobId = -1;
        private DateTime missingSince = DateTime.MinValue;
        private DateTime completedAt = DateTime.MinValue;
        private DateTime lastDiagnosticAt = DateTime.MinValue;
        private string lastDiagnosticSignature = String.Empty;

        public MonitorForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            Size = new Size(280, 132);
            BackColor = Color.FromArgb(20, 70, 65);
            DoubleBuffered = true;

            scene = new NaturePanel { Dock = DockStyle.Fill, ThemeIndex = 0 };
            Controls.Add(scene);

            titleLabel = MakeLabel("EPSON L3210", new Font("Segoe UI", 8, FontStyle.Bold),
                Color.White, new Point(10, 7), new Size(145, 18));
            statusLabel = MakeLabel("PRINTING", new Font("Segoe UI", 7, FontStyle.Bold),
                Color.White, new Point(205, 6), new Size(65, 18));
            statusLabel.TextAlign = ContentAlignment.MiddleCenter;
            statusLabel.BackColor = Color.FromArgb(35, 145, 75);

            progressLabel = MakeLabel("পৃষ্ঠা গণনা হচ্ছে...", new Font("Segoe UI", 14, FontStyle.Bold),
                Color.White, new Point(10, 29), new Size(260, 27));
            progressBar = new ProgressBar { Location = new Point(11, 60), Size = new Size(258, 10),
                Minimum = 0, Maximum = 100 };
            detailLabel = MakeLabel("প্রিন্টারের তথ্যের অপেক্ষায়...", new Font("Segoe UI", 8, FontStyle.Bold),
                Color.White, new Point(11, 77), new Size(258, 17));
            footerLabel = MakeLabel("প্রিন্ট শেষে ২ সেকেন্ড পর বন্ধ হবে", new Font("Segoe UI", 7),
                Color.White, new Point(11, 105), new Size(258, 15));

            scene.Controls.Add(titleLabel);
            scene.Controls.Add(statusLabel);
            scene.Controls.Add(progressLabel);
            scene.Controls.Add(progressBar);
            scene.Controls.Add(detailLabel);
            scene.Controls.Add(footerLabel);

            pollTimer = new Timer { Interval = 500 };
            pollTimer.Tick += Poll;
            pollTimer.Start();

            themeTimer = new Timer { Interval = 2000 };
            themeTimer.Tick += delegate {
                themeIndex = (themeIndex + 1) % 10;
                scene.ThemeIndex = themeIndex;
                scene.Invalidate();
            };
            themeTimer.Start();
            Shown += delegate { Hide(); };
        }

        private Label MakeLabel(string text, Font font, Color color, Point location, Size size)
        {
            return new Label { Text = text, Font = font, ForeColor = color,
                BackColor = Color.Transparent, Location = location, Size = size,
                AutoEllipsis = true };
        }

        protected override void OnShown(EventArgs e) { base.OnShown(e); Hide(); }

        private void ShowAtBottomRight()
        {
            Rectangle area = Screen.PrimaryScreen.WorkingArea;
            Location = new Point(area.Right - Width - 10, area.Bottom - Height - 10);
            if (!Visible) Show();
        }

        private void Poll(object sender, EventArgs e)
        {
            try
            {
                List<JobSnapshot> jobs = ReadJobs();
                WriteDiagnostic(jobs);
                JobSnapshot printerState = jobs.FirstOrDefault(j => j.JobId == -1);

                // Follow the exact job after printing starts. Temporary status
                // changes must not be treated as a completed print.
                if (trackedJobId >= 0)
                {
                    JobSnapshot tracked = jobs.FirstOrDefault(j => j.JobId == trackedJobId);
                    if (tracked != null)
                    {
                        missingSince = DateTime.MinValue;
                        if (!String.IsNullOrEmpty(tracked.PrinterMessage))
                        {
                            ShowPrinterProblem(tracked.PrinterMessage);
                            return;
                        }
                        if (tracked.IsTerminal)
                        {
                            FinishPrint();
                            return;
                        }
                        ShowPrinting(tracked);
                        return;
                    }

                    // Never call a job complete while Windows reports a printer fault.
                    if (printerState != null && !String.IsNullOrEmpty(printerState.PrinterMessage))
                    {
                        ShowPrinterProblem(printerState.PrinterMessage);
                        return;
                    }

                    // Some drivers remove completed jobs immediately. Require
                    // two consecutive 500ms polls of absence before marking completion.
                    if (missingSince == DateTime.MinValue)
                        missingSince = DateTime.Now;
                    if ((DateTime.Now - missingSince).TotalSeconds < 0.5)
                        return;

                    FinishPrint();
                    return;
                }

                JobSnapshot current = jobs.Where(j => j.JobId >= 0 && j.IsActive && !j.IsTerminal)
                    .OrderByDescending(j => j.Submitted).FirstOrDefault();
                if (current != null)
                {
                    trackedJobId = current.JobId;
                    missingSince = DateTime.MinValue;
                    completedAt = DateTime.MinValue;
                    ShowPrinting(current);
                    return;
                }

                if (Visible && completedAt != DateTime.MinValue &&
                    (DateTime.Now - completedAt).TotalSeconds >= 2)
                {
                    Hide();
                    completedAt = DateTime.MinValue;
                    progressBar.Value = 0;
                }
            }
            catch (Exception ex)
            {
                WriteDiagnosticError(ex);
                // A transient queue read error must not close the popup.
            }
        }

        // Diagnostic log deliberately excludes document titles, owners and document contents.
        // It records only spooler state and page counters to help verify driver capabilities.
        private void WriteDiagnostic(List<JobSnapshot> jobs)
        {
            try
            {
                string signature = String.Join(";", jobs.OrderBy(j => j.JobId).Select(j =>
                    j.JobId + ":" + j.TotalPages + ":" + j.PagesPrinted + ":" + j.IsActive + ":" + j.IsTerminal + ":" + (j.PrinterMessage ?? String.Empty)));
                if (signature == lastDiagnosticSignature &&
                    (DateTime.Now - lastDiagnosticAt).TotalSeconds < 5) return;
                lastDiagnosticSignature = signature;
                lastDiagnosticAt = DateTime.Now;
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EpsonL3210PrintMonitor");
                Directory.CreateDirectory(dir);
                string path = Path.Combine(dir, "monitor-diagnostics.log");
                FileInfo info = new FileInfo(path);
                if (info.Exists && info.Length > 256 * 1024) File.WriteAllText(path, String.Empty);
                string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " | jobs=" + jobs.Count +
                    " | " + signature + Environment.NewLine;
                File.AppendAllText(path, line);
            }
            catch { }
        }

        private void WriteDiagnosticError(Exception ex)
        {
            try
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EpsonL3210PrintMonitor");
                Directory.CreateDirectory(dir);
                string path = Path.Combine(dir, "monitor-diagnostics.log");
                File.AppendAllText(path, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") +
                    " | monitor-error=" + ex.GetType().Name + Environment.NewLine);
            }
            catch { }
        }

        private void ShowPrinting(JobSnapshot current)
        {
            ShowAtBottomRight();
            titleLabel.Text = "EPSON L3210";
            statusLabel.Text = "PRINTING";
            statusLabel.BackColor = Color.FromArgb(35, 145, 75);

            if (!String.IsNullOrEmpty(current.PrinterMessage))
            {
                ShowPrinterProblem(current.PrinterMessage);
                return;
            }

            if (current.TotalPages > 0)
            {
                // NumberOfPagesPrinted can legitimately be zero at the start.
                // Display the driver's reported value without guessing or adding one.
                int done = Math.Max(0, Math.Min(current.PagesPrinted, current.TotalPages));
                progressLabel.Text = "মুদ্রিত পৃষ্ঠা " + done + " / " + current.TotalPages;
                progressBar.Style = ProgressBarStyle.Continuous;
                progressBar.Value = Math.Max(0, Math.Min(100, (int)(100.0 * done / current.TotalPages)));
                detailLabel.Text = "মোট পৃষ্ঠা: " + current.TotalPages + "   সম্পন্ন: " + done;
            }
            else
            {
                progressLabel.Text = "পৃষ্ঠা সংখ্যা পাওয়া যায়নি";
                progressBar.Style = ProgressBarStyle.Marquee;
                detailLabel.Text = "ড্রাইভার পৃষ্ঠা-তথ্য দিচ্ছে না।";
            }
            footerLabel.Text = "প্রকৃতি থিম প্রতি ২ সেকেন্ডে বদলাবে";
        }

        private void ShowPrinterProblem(string message)
        {
            ShowAtBottomRight();
            statusLabel.Text = "ERROR";
            statusLabel.BackColor = Color.FromArgb(180, 45, 35);
            progressLabel.Text = "প্রিন্টার সমস্যা";
            detailLabel.Text = message;
            footerLabel.Text = "সমস্যা ঠিক হলে প্রিন্ট চলবে";
            progressBar.Style = ProgressBarStyle.Marquee;
        }

        private void FinishPrint()
        {
            trackedJobId = -1;
            missingSince = DateTime.MinValue;
            completedAt = DateTime.Now;
            statusLabel.Text = "DONE";
            statusLabel.BackColor = Color.FromArgb(30, 105, 170);
            progressLabel.Text = "প্রিন্ট শেষ";
            detailLabel.Text = "প্রিন্ট কিউ থেকে কাজটি শেষ হয়েছে।";
            footerLabel.Text = "২ সেকেন্ড পর বন্ধ হবে";
            progressBar.Style = ProgressBarStyle.Continuous;
            progressBar.Value = 100;
        }

        private List<JobSnapshot> ReadJobs()
        {
            List<JobSnapshot> result = new List<JobSnapshot>();
            using (LocalPrintServer server = new LocalPrintServer())
            {
                foreach (PrintQueue queue in server.GetPrintQueues())
                {
                    try
                    {
                        string printerName = queue.Name ?? String.Empty;
                        if (printerName.IndexOf("EPSON", StringComparison.OrdinalIgnoreCase) < 0 ||
                            printerName.IndexOf("L3210", StringComparison.OrdinalIgnoreCase) < 0)
                            continue;

                        queue.Refresh();
                        string printerMessage = GetPrinterProblem(queue.QueueStatus);
                        result.Add(new JobSnapshot { JobId = -1, PrinterMessage = printerMessage });

                        foreach (PrintSystemJobInfo job in queue.GetPrintJobInfoCollection())
                        {
                            try
                            {
                                job.Refresh();
                                PrintJobStatus st = job.JobStatus;
                                // Open the popup only after Windows reports that the job is actually printing.
                                // Spooling jobs are still waiting in the queue and are not live print progress.
                                bool active = (st & PrintJobStatus.Printing) != 0;
                                bool terminal = job.IsCompleted || job.IsDeleted || job.IsPrinted;
                                result.Add(new JobSnapshot {
                                    JobId = job.JobIdentifier,
                                    TotalPages = Math.Max(0, job.NumberOfPages),
                                    PagesPrinted = Math.Max(0, job.NumberOfPagesPrinted),
                                    Submitted = job.TimeJobSubmitted,
                                    IsActive = active,
                                    IsTerminal = terminal,
                                    PrinterMessage = printerMessage
                                });
                            }
                            catch { }
                        }

                        // Fallback: query the Windows spooler's WMI PrintJob provider.
                        // Some drivers expose page totals here even when System.Printing returns zero.
                        ReadWmiJobs(printerName, printerMessage, result);
                    }
                    catch { }
                }
            }
            return result;
        }

        private void ReadWmiJobs(string printerName, string printerMessage, List<JobSnapshot> result)
        {
            try
            {
                using (ManagementObjectSearcher searcher =
                    new ManagementObjectSearcher("SELECT Name, JobId, TotalPages, PagesPrinted, JobStatus, Status FROM Win32_PrintJob"))
                using (ManagementObjectCollection jobs = searcher.Get())
                {
                    foreach (ManagementObject item in jobs)
                    {
                        try
                        {
                            string name = Convert.ToString(item["Name"]) ?? String.Empty;
                            int comma = name.LastIndexOf(',');
                            if (comma <= 0 ||
                                !name.Substring(0, comma).Trim().Equals(printerName, StringComparison.OrdinalIgnoreCase))
                                continue;

                            int id = Convert.ToInt32(item["JobId"]);
                            int total = item["TotalPages"] == null ? 0 : Convert.ToInt32(item["TotalPages"]);
                            int printed = item["PagesPrinted"] == null ? 0 : Convert.ToInt32(item["PagesPrinted"]);
                            string jobStatus = Convert.ToString(item["JobStatus"]) ?? String.Empty;
                            string status = Convert.ToString(item["Status"]) ?? String.Empty;
                            bool active = jobStatus.IndexOf("Printing", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                          status.IndexOf("Printing", StringComparison.OrdinalIgnoreCase) >= 0;

                            JobSnapshot existing = result.FirstOrDefault(j => j.JobId == id);
                            if (existing != null)
                            {
                                if (existing.TotalPages <= 0 && total > 0)
                                    existing.TotalPages = total;
                                if (total > 0)
                                    existing.PagesPrinted = Math.Max(0, Math.Min(printed, total));
                                existing.IsActive = existing.IsActive || active;
                            }
                            else
                            {
                                result.Add(new JobSnapshot {
                                    JobId = id,
                                    TotalPages = Math.Max(0, total),
                                    PagesPrinted = Math.Max(0, printed),
                                    Submitted = DateTime.Now,
                                    IsActive = active,
                                    IsTerminal = false,
                                    PrinterMessage = printerMessage
                                });
                            }
                        }
                        catch { }
                    }
                }
            }
            catch
            {
                // WMI may be disabled or blocked; keep the normal PrintQueue results.
            }
        }

        private string GetPrinterProblem(PrintQueueStatus status)
        {
            if ((status & PrintQueueStatus.Offline) != 0)
                return "প্রিন্টার Offline — চালু ও USB সংযোগ দেখুন";
            if ((status & PrintQueueStatus.NotAvailable) != 0)
                return "প্রিন্টার পাওয়া যাচ্ছে না — USB সংযোগ পরীক্ষা করুন";
            if ((status & PrintQueueStatus.PaperOut) != 0)
                return "কাগজ শেষ — কাগজ দিন";
            if ((status & PrintQueueStatus.PaperProblem) != 0)
                return "কাগজে সমস্যা — কাগজের পথ পরীক্ষা করুন";
            if ((status & PrintQueueStatus.DoorOpen) != 0)
                return "প্রিন্টারের কভার বন্ধ করুন";
            if ((status & PrintQueueStatus.UserIntervention) != 0)
                return "প্রিন্টারে ব্যবহারকারীর ব্যবস্থা প্রয়োজন";
            if ((status & PrintQueueStatus.Error) != 0)
                return "Windows প্রিন্টার Error জানিয়েছে";
            return String.Empty;
        }

        private class JobSnapshot
        {
            public string PrinterMessage;
            public int JobId;
            public int TotalPages, PagesPrinted;
            public DateTime Submitted;
            public bool IsActive, IsTerminal;
        }
    }

    public class NaturePanel : Panel
    {
        private int themeIndex;
        public int ThemeIndex { get { return themeIndex; } set { themeIndex = ((value % 10) + 10) % 10; } }
        public NaturePanel() { DoubleBuffered = true; ResizeRedraw = true; }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int w = Width, h = Height;
            using (LinearGradientBrush sky = new LinearGradientBrush(new Rectangle(0, 0, w, h),
                Color.LightSkyBlue, Color.AliceBlue, 90f)) g.FillRectangle(sky, 0, 0, w, h);

            switch (themeIndex)
            {
                case 0: DrawMustard(g, w, h); break;
                case 1: DrawRice(g, w, h); break;
                case 2: DrawMountains(g, w, h); break;
                case 3: DrawRiver(g, w, h); break;
                case 4: DrawSunflowers(g, w, h); break;
                case 5: DrawForest(g, w, h); break;
                case 6: DrawOrchard(g, w, h); break;
                case 7: DrawPond(g, w, h); break;
                case 8: DrawSunset(g, w, h); break;
                default: DrawMeadow(g, w, h); break;
            }
            using (SolidBrush overlay = new SolidBrush(Color.FromArgb(35, 0, 15, 10)))
                g.FillRectangle(overlay, 0, 0, w, h);
            using (Pen border = new Pen(Color.FromArgb(190, 255, 255, 255), 1))
                g.DrawRectangle(border, 1, 1, w - 3, h - 3);
        }

        private void Sun(Graphics g, int x, int y, int d)
        { using (SolidBrush b = new SolidBrush(Color.FromArgb(240, 255, 225, 105))) g.FillEllipse(b, x, y, d, d); }
        private void Polygon(Graphics g, Color c, Point[] pts)
        { using (SolidBrush b = new SolidBrush(c)) g.FillPolygon(b, pts); }

        private void DrawMustard(Graphics g, int w, int h)
        {
            Sun(g, w - 54, 17, 25);
            Polygon(g, Color.FromArgb(255, 183, 155, 45), new[] { new Point(0, 78), new Point(70, 60), new Point(145, 79), new Point(w, 58), new Point(w, h), new Point(0, h) });
            for (int i = 0; i < 26; i++) { int x = (i * 37) % w, y = 82 + (i * 17) % 43;
                using (Pen stem = new Pen(Color.DarkGreen, 1)) g.DrawLine(stem, x, y + 8, x, y - 3);
                using (SolidBrush flower = new SolidBrush(Color.Gold)) g.FillEllipse(flower, x - 3, y - 6, 7, 7); }
        }
        private void DrawRice(Graphics g, int w, int h)
        {
            Polygon(g, Color.FromArgb(255, 65, 130, 55), new[] { new Point(0, 76), new Point(70, 62), new Point(150, 78), new Point(w, 60), new Point(w, h), new Point(0, h) });
            using (Pen rows = new Pen(Color.FromArgb(210, 225, 195, 75), 2)) for (int i = 0; i < 8; i++) g.DrawArc(rows, -35 + i * 12, 82 + i * 4, w + 55, 65, 190, 155);
            for (int i = 0; i < 14; i++) { int x = i * 22 + 5; using (Pen stalk = new Pen(Color.PaleGoldenrod, 1)) { g.DrawLine(stalk, x, h, x - 5, 86); g.DrawLine(stalk, x, h, x + 5, 89); } }
            Sun(g, w - 49, 13, 22);
        }
        private void DrawMountains(Graphics g, int w, int h)
        {
            Polygon(g, Color.SlateGray, new[] { new Point(0, 91), new Point(52, 25), new Point(95, 75), new Point(153, 15), new Point(220, 83), new Point(w, 38), new Point(w, h), new Point(0, h) });
            Polygon(g, Color.FromArgb(255, 54, 105, 85), new[] { new Point(0, 105), new Point(72, 70), new Point(142, 98), new Point(220, 67), new Point(w, 99), new Point(w, h), new Point(0, h) });
            Polygon(g, Color.White, new[] { new Point(40, 40), new Point(52, 25), new Point(65, 43), new Point(54, 37) });
            Polygon(g, Color.White, new[] { new Point(137, 33), new Point(153, 15), new Point(169, 39), new Point(153, 30) });
            using (SolidBrush cloud = new SolidBrush(Color.FromArgb(220, 255, 255, 255))) { g.FillEllipse(cloud, 17, 15, 48, 13); g.FillEllipse(cloud, 32, 8, 27, 20); }
        }
        private void DrawRiver(Graphics g, int w, int h)
        {
            Polygon(g, Color.FromArgb(255, 65, 135, 65), new[] { new Point(0, 62), new Point(63, 74), new Point(100, 62), new Point(0, 111) });
            Polygon(g, Color.FromArgb(255, 70, 145, 70), new[] { new Point(w, 58), new Point(210, 77), new Point(175, 64), new Point(w, 112) });
            Polygon(g, Color.FromArgb(255, 38, 140, 190), new[] { new Point(82, 67), new Point(188, 67), new Point(w, h), new Point(0, h) });
            using (Pen ripple = new Pen(Color.FromArgb(190, 225, 250, 255), 2)) for (int i = 0; i < 5; i++) g.DrawLine(ripple, 70 + i * 20, 91 + i * 7, 117 + i * 20, 91 + i * 7);
            Sun(g, w - 52, 12, 24);
        }
        private void DrawSunflowers(Graphics g, int w, int h)
        {
            Polygon(g, Color.FromArgb(255, 66, 125, 48), new[] { new Point(0, 83), new Point(w, 69), new Point(w, h), new Point(0, h) });
            for (int i = 0; i < 7; i++) { int x = 18 + i * 40, y = 78 + (i % 3) * 5;
                using (Pen stem = new Pen(Color.DarkGreen, 2)) g.DrawLine(stem, x, y + 24, x, y - 3);
                for (int k = 0; k < 8; k++) { double a = k * Math.PI / 4; using (SolidBrush petal = new SolidBrush(Color.Gold)) g.FillEllipse(petal, x + (float)Math.Cos(a) * 8 - 4, y + (float)Math.Sin(a) * 8 - 4, 9, 9); }
                using (SolidBrush center = new SolidBrush(Color.SaddleBrown)) g.FillEllipse(center, x - 5, y - 5, 10, 10); }
        }
        private void DrawForest(Graphics g, int w, int h)
        {
            using (SolidBrush ground = new SolidBrush(Color.FromArgb(255, 35, 95, 48))) g.FillRectangle(ground, 0, 83, w, h - 83);
            for (int i = 0; i < 9; i++) { int x = i * 34 + 3, ht = 37 + (i % 3) * 12;
                using (SolidBrush trunk = new SolidBrush(Color.SaddleBrown)) g.FillRectangle(trunk, x + 9, 80 - ht / 2, 7, ht);
                using (SolidBrush leaves = new SolidBrush(i % 2 == 0 ? Color.DarkOliveGreen : Color.ForestGreen)) g.FillEllipse(leaves, x, 31 + (i % 3) * 9, 28, 49); }
            using (SolidBrush beam = new SolidBrush(Color.FromArgb(85, 255, 245, 170))) g.FillEllipse(beam, 178, 9, 50, 50);
        }
        private void DrawOrchard(Graphics g, int w, int h)
        {
            using (SolidBrush ground = new SolidBrush(Color.FromArgb(255, 105, 132, 57))) g.FillRectangle(ground, 0, 83, w, h - 83);
            for (int i = 0; i < 6; i++) { int x = 10 + i * 48;
                using (SolidBrush trunk = new SolidBrush(Color.SaddleBrown)) g.FillRectangle(trunk, x + 13, 56, 7, 56);
                using (SolidBrush leaves = new SolidBrush(Color.ForestGreen)) g.FillEllipse(leaves, x, 29, 35, 42);
                using (SolidBrush fruit = new SolidBrush(Color.Orange)) { g.FillEllipse(fruit, x + 7, 43, 8, 9); g.FillEllipse(fruit, x + 23, 49, 8, 9); } }
            Sun(g, w - 43, 10, 20);
        }
        private void DrawPond(Graphics g, int w, int h)
        {
            using (SolidBrush water = new SolidBrush(Color.FromArgb(255, 42, 126, 150))) g.FillRectangle(water, 0, 72, w, h - 72);
            Polygon(g, Color.FromArgb(255, 75, 125, 55), new[] { new Point(0, 72), new Point(60, 65), new Point(120, 76), new Point(190, 64), new Point(w, 72), new Point(w, 85), new Point(0, 85) });
            for (int i = 0; i < 5; i++) { int x = 17 + i * 53, y = 94 + (i % 2) * 11;
                using (SolidBrush leaf = new SolidBrush(Color.FromArgb(255, 70, 155, 80))) g.FillEllipse(leaf, x, y, 29, 11);
                using (SolidBrush petal = new SolidBrush(Color.White)) g.FillEllipse(petal, x + 9, y - 6, 12, 8);
                using (SolidBrush center = new SolidBrush(Color.Yellow)) g.FillEllipse(center, x + 13, y - 4, 4, 4); }
        }
        private void DrawSunset(Graphics g, int w, int h)
        {
            using (LinearGradientBrush sky = new LinearGradientBrush(new Rectangle(0, 0, w, h), Color.Orange, Color.MediumPurple, 90f)) g.FillRectangle(sky, 0, 0, w, h);
            Sun(g, w / 2 - 16, 47, 32);
            Polygon(g, Color.FromArgb(255, 53, 61, 88), new[] { new Point(0, 91), new Point(65, 72), new Point(125, 93), new Point(200, 70), new Point(w, 90), new Point(w, h), new Point(0, h) });
            using (Pen reflection = new Pen(Color.FromArgb(170, 255, 205, 120), 2)) for (int i = 0; i < 5; i++) g.DrawLine(reflection, 115 - i * 8, 88 + i * 6, 165 + i * 8, 88 + i * 6);
        }
        private void DrawMeadow(Graphics g, int w, int h)
        {
            Polygon(g, Color.FromArgb(255, 75, 145, 65), new[] { new Point(0, 85), new Point(70, 67), new Point(145, 86), new Point(w, 65), new Point(w, h), new Point(0, h) });
            Random r = new Random(31);
            for (int i = 0; i < 32; i++) { int x = r.Next(0, w), y = r.Next(80, h);
                using (Pen stem = new Pen(Color.DarkGreen, 1)) g.DrawLine(stem, x, y + 8, x, y);
                using (SolidBrush flower = new SolidBrush(i % 2 == 0 ? Color.White : Color.HotPink)) g.FillEllipse(flower, x - 2, y - 3, 5, 5); }
            Sun(g, w - 49, 12, 22);
        }
    }
}
