
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Management;
using System.Windows.Forms;

namespace EpsonPrintMonitor
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MonitorForm());
        }
    }

    public class MonitorForm : Form
    {
        private readonly Timer pollTimer;
        private readonly Timer themeTimer;
        private readonly NaturePanel scene;

        private readonly Label titleLabel;
        private readonly Label statusLabel;
        private readonly Label progressLabel;
        private readonly Label detailLabel;
        private readonly Label footerLabel;
        private readonly ProgressBar progressBar;

        private int themeIndex;
        private bool wasPrinting;
        private DateTime completedAt = DateTime.MinValue;

        public MonitorForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            Size = new Size(280, 132);
            BackColor = Color.DarkGreen;
            DoubleBuffered = true;

            scene = new NaturePanel
            {
                Dock = DockStyle.Fill,
                ThemeIndex = 0
            };

            Controls.Add(scene);

            titleLabel = MakeLabel(
                "EPSON L3210",
                8, FontStyle.Bold,
                new Point(10, 7),
                new Size(145, 18));

            statusLabel = MakeLabel(
                "PRINTING",
                7, FontStyle.Bold,
                new Point(205, 6),
                new Size(65, 18));

            statusLabel.TextAlign = ContentAlignment.MiddleCenter;
            statusLabel.BackColor = Color.FromArgb(35, 145, 75);

            progressLabel = MakeLabel(
                "পৃষ্ঠা গণনা হচ্ছে...",
                14, FontStyle.Bold,
                new Point(10, 29),
                new Size(260, 27));

            progressBar = new ProgressBar
            {
                Location = new Point(11, 60),
                Size = new Size(258, 10),
                Minimum = 0,
                Maximum = 100
            };

            detailLabel = MakeLabel(
                "প্রিন্টারের তথ্যের অপেক্ষায়...",
                8, FontStyle.Bold,
                new Point(11, 77),
                new Size(258, 17));

            footerLabel = MakeLabel(
                "প্রিন্ট শেষে ২ সেকেন্ড পর বন্ধ হবে",
                7, FontStyle.Regular,
                new Point(11, 105),
                new Size(258, 15));

            scene.Controls.Add(titleLabel);
            scene.Controls.Add(statusLabel);
            scene.Controls.Add(progressLabel);
            scene.Controls.Add(progressBar);
            scene.Controls.Add(detailLabel);
            scene.Controls.Add(footerLabel);

            pollTimer = new Timer();
            pollTimer.Interval = 500;
            pollTimer.Tick += Poll;
            pollTimer.Start();

            themeTimer = new Timer();
            themeTimer.Interval = 2000;

            themeTimer.Tick += delegate
            {
                themeIndex = (themeIndex + 1) % 10;
                scene.ThemeIndex = themeIndex;
                scene.Invalidate();
            };

            themeTimer.Start();
        }

        private Label MakeLabel(
            string text,
            float fontSize,
            FontStyle style,
            Point location,
            Size size)
        {
            return new Label
            {
                Text = text,
                Font = new Font("Segoe UI", fontSize, style),
                ForeColor = Color.White,
                BackColor = Color.Transparent,
                Location = location,
                Size = size,
                AutoEllipsis = true
            };
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Hide();
        }

        private void ShowAtBottomRight()
        {
            Rectangle area = Screen.PrimaryScreen.WorkingArea;

            Location = new Point(
                area.Right - Width - 10,
                area.Bottom - Height - 10);

            if (!Visible)
                Show();
        }

        private void Poll(object sender, EventArgs e)
        {
            try
            {
                JobSnapshot current = ReadJobs()
                    .Where(j => j.IsActive)
                    .OrderByDescending(j => j.Submitted)
                    .FirstOrDefault();

                if (current != null)
                {
                    wasPrinting = true;
                    completedAt = DateTime.MinValue;

                    ShowAtBottomRight();

                    titleLabel.Text = "EPSON L3210";
                    statusLabel.Text = "PRINTING";
                    statusLabel.BackColor =
                        Color.FromArgb(35, 145, 75);

                    if (current.TotalPages > 0)
                    {
                        int done = Math.Max(
                            0,
                            Math.Min(
                                current.PagesPrinted,
                                current.TotalPages));

                        progressLabel.Text =
                            "পৃষ্ঠা " + done + " / " +
                            current.TotalPages;

                        progressBar.Style =
                            ProgressBarStyle.Continuous;

                        progressBar.Value = Math.Max(
                            0,
                            Math.Min(
                                100,
                                (int)(100.0 * done /
                                current.TotalPages)));

                        detailLabel.Text =
                            "মোট: " + current.TotalPages +
                            "   সম্পন্ন: " + done;
                    }
                    else
                    {
                        progressLabel.Text =
                            "পৃষ্ঠা সংখ্যা পাওয়া যায়নি";

                        progressBar.Style =
                            ProgressBarStyle.Marquee;

                        detailLabel.Text =
                            "ড্রাইভার পৃষ্ঠা-তথ্য দিচ্ছে না।";
                    }

                    footerLabel.Text =
                        "প্রকৃতি থিম প্রতি ২ সেকেন্ডে বদলাবে";

                    return;
                }

                if (wasPrinting)
                {
                    wasPrinting = false;
                    completedAt = DateTime.Now;

                    statusLabel.Text = "DONE";
                    statusLabel.BackColor =
                        Color.FromArgb(30, 105, 170);

                    progressLabel.Text = "প্রিন্ট শেষ";

                    detailLabel.Text =
                        "প্রিন্ট কিউ থেকে কাজটি শেষ হয়েছে।";

                    footerLabel.Text =
                        "২ সেকেন্ড পর বন্ধ হবে";

                    progressBar.Style =
                        ProgressBarStyle.Continuous;

                    progressBar.Value = 100;
                    return;
                }

                if (Visible &&
                    completedAt != DateTime.MinValue &&
                    (DateTime.Now - completedAt).TotalSeconds >= 2)
                {
                    Hide();
                    completedAt = DateTime.MinValue;
                    progressBar.Value = 0;
                }
            }
            catch
            {
                // Keep monitor running if spooler data is unavailable.
            }
        }

        private List<JobSnapshot> ReadJobs()
        {
            List<JobSnapshot> result =
                new List<JobSnapshot>();

            try
            {
                using (ManagementObjectSearcher searcher =
                    new ManagementObjectSearcher(
                        "SELECT * FROM Win32_PrintJob"))
                using (ManagementObjectCollection jobs =
                    searcher.Get())
                {
                    foreach (ManagementObject job in jobs)
                    {
                        try
                        {
                            string status =
                                Convert.ToString(job["Status"] ?? "");

                            if (status.IndexOf(
                                "complete",
                                StringComparison.OrdinalIgnoreCase) >= 0)
                                continue;

                            int total = 0;
                            int printed = 0;

                            try
                            {
                                total = Convert.ToInt32(
                                    job["TotalPages"] ?? 0);
                            }
                            catch { }

                            try
                            {
                                printed = Convert.ToInt32(
                                    job["PagesPrinted"] ?? 0);
                            }
                            catch { }

                            DateTime submitted =
                                DateTime.MinValue;

                            try
                            {
                                string raw = Convert.ToString(
                                    job["TimeSubmitted"] ?? "");

                                if (!String.IsNullOrEmpty(raw))
                                {
                                    submitted =
                                        ManagementDateTimeConverter
                                        .ToDateTime(raw);
                                }
                            }
                            catch { }

                            result.Add(new JobSnapshot
                            {
                                TotalPages = Math.Max(0, total),
                                PagesPrinted = Math.Max(0, printed),
                                Submitted = submitted,
                                IsActive = true
                            });
                        }
                        catch { }
                        finally
                        {
                            job.Dispose();
                        }
                    }
                }
            }
            catch { }

            return result;
        }

        private class JobSnapshot
        {
            public int TotalPages;
            public int PagesPrinted;
            public DateTime Submitted;
            public bool IsActive;
        }
    }

    public class NaturePanel : Panel
    {
        private int themeIndex;

        private readonly string[] names =
        {
            "সরিষা ফুল",
            "ধানক্ষেত",
            "পাহাড়-মেঘ",
            "নদী-আকাশ",
            "সূর্যমুখী",
            "সবুজ বন",
            "আমবাগান",
            "শাপলা বিল",
            "সূর্যাস্ত",
            "ঘাস-ফুল"
        };

        private readonly Color[][] palettes =
        {
            new[] { Color.LightSkyBlue, Color.Goldenrod, Color.DarkGreen },
            new[] { Color.SkyBlue, Color.ForestGreen, Color.DarkOliveGreen },
            new[] { Color.LightSteelBlue, Color.SlateGray, Color.DarkSlateGray },
            new[] { Color.LightBlue, Color.SteelBlue, Color.Teal },
            new[] { Color.SkyBlue, Color.Goldenrod, Color.DarkGreen },
            new[] { Color.LightBlue, Color.SeaGreen, Color.DarkGreen },
            new[] { Color.LightSkyBlue, Color.OliveDrab, Color.DarkGreen },
            new[] { Color.LightBlue, Color.Teal, Color.DarkSlateGray },
            new[] { Color.SandyBrown, Color.IndianRed, Color.DarkSlateBlue },
            new[] { Color.LightSkyBlue, Color.YellowGreen, Color.DarkGreen }
        };

        public int ThemeIndex
        {
            get { return themeIndex; }
            set { themeIndex = value % 10; }
        }

        public NaturePanel()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int w = Width;
            int h = Height;

            Color[] p = palettes[themeIndex];

            using (LinearGradientBrush sky =
                new LinearGradientBrush(
                    new Rectangle(0, 0, w, h),
                    p[0],
                    ControlPaint.Dark(p[0]),
                    90f))
            {
                g.FillRectangle(sky, 0, 0, w, h);
            }

            using (SolidBrush sun =
                new SolidBrush(
                    Color.FromArgb(180, 255, 245, 175)))
            {
                g.FillEllipse(sun, w - 62, 20, 32, 32);
            }

            Point[] back =
            {
                new Point(0, 76),
                new Point(48, 55),
                new Point(95, 72),
                new Point(155, 48),
                new Point(220, 72),
                new Point(w, 52),
                new Point(w, h),
                new Point(0, h)
            };

            Point[] front =
            {
                new Point(0, 98),
                new Point(70, 78),
                new Point(140, 96),
                new Point(210, 75),
                new Point(w, 92),
                new Point(w, h),
                new Point(0, h)
            };

            using (SolidBrush b =
                new SolidBrush(Color.FromArgb(205, p[1])))
            {
                g.FillPolygon(b, back);
            }

            using (SolidBrush b =
                new SolidBrush(Color.FromArgb(235, p[2])))
            {
                g.FillPolygon(b, front);
            }

            Random rnd = new Random(themeIndex + 21);

            for (int i = 0; i < 9; i++)
            {
                int x = 8 + i * 31;
                int y = 94 + rnd.Next(0, 17);

                Color flowerColor =
                    themeIndex == 7
                    ? Color.White
                    : (themeIndex == 0 || themeIndex == 4
                        ? Color.Khaki
                        : Color.FromArgb(210, 235, 220));

                using (SolidBrush flower =
                    new SolidBrush(flowerColor))
                {
                    g.FillEllipse(flower, x, y, 6, 6);
                }
            }

            using (SolidBrush overlay =
                new SolidBrush(Color.FromArgb(75, 0, 20, 15)))
            {
                g.FillRectangle(overlay, 0, 0, w, h);
            }

            using (Pen border =
                new Pen(Color.FromArgb(170, 255, 255, 255), 1))
            {
                g.DrawRectangle(border, 1, 1, w - 3, h - 3);
            }

            using (Font f =
                new Font("Segoe UI", 7, FontStyle.Bold))
            using (SolidBrush b =
                new SolidBrush(Color.White))
            {
                g.DrawString(
                    names[themeIndex],
                    f,
                    b,
                    new PointF(w - 68, h - 15));
            }
        }
    }
}
