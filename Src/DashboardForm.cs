using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SnowLauncher
{
    public enum PopupMode { Ticket, Email }

    public class DashboardForm : Form
    {
        private PopupMode mode;
        private string itemContent;
        private System.Windows.Forms.Timer? autoCloseTimer;
        private int remainingSeconds = 7;
        private Label timerLabel = null!;
        private Label titleLabel = null!;
        private bool isMouseOverForm = false;

        // Cached App Icons
        private static Icon? chromeIcon;
        private static Icon? edgeIcon;
        private static Icon? teamsIcon;
        private static Icon? outlookIcon;
        private static Icon? rocketIcon;

        // Win32 Borderless Dragging
        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern int SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);

        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int HT_CAPTION = 0x2;

        public DashboardForm(PopupMode mode, string content)
        {
            this.mode = mode;
            this.itemContent = content;

            EnsureIconsLoaded();
            InitializeUI();
            PositionNearTaskbar();
            StartTimer();
        }

        private static void EnsureIconsLoaded()
        {
            try
            {
                if (rocketIcon == null)
                {
                    string exePath = Process.GetCurrentProcess().MainModule?.FileName ?? "";
                    if (!string.IsNullOrEmpty(exePath) && File.Exists(exePath))
                    {
                        rocketIcon = Icon.ExtractAssociatedIcon(exePath);
                    }
                }
            }
            catch { }

            try
            {
                if (chromeIcon == null)
                {
                    string p1 = @"C:\Program Files\Google\Chrome\Application\chrome.exe";
                    string p2 = @"C:\Program Files (x86)\Google\Chrome\Application\chrome.exe";
                    string target = File.Exists(p1) ? p1 : (File.Exists(p2) ? p2 : "");
                    if (!string.IsNullOrEmpty(target)) chromeIcon = Icon.ExtractAssociatedIcon(target);
                }
            }
            catch { }

            try
            {
                if (edgeIcon == null)
                {
                    string p1 = @"C:\Program Files\Microsoft\Edge\Application\msedge.exe";
                    string p2 = @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe";
                    string target = File.Exists(p1) ? p1 : (File.Exists(p2) ? p2 : "");
                    if (!string.IsNullOrEmpty(target)) edgeIcon = Icon.ExtractAssociatedIcon(target);
                }
            }
            catch { }

            try
            {
                if (outlookIcon == null)
                {
                    string p1 = @"C:\Program Files\Microsoft Office\root\Office16\OUTLOOK.EXE";
                    string p2 = @"C:\Program Files (x86)\Microsoft Office\root\Office16\OUTLOOK.EXE";
                    string target = File.Exists(p1) ? p1 : (File.Exists(p2) ? p2 : "");
                    if (!string.IsNullOrEmpty(target)) outlookIcon = Icon.ExtractAssociatedIcon(target);
                }
            }
            catch { }

            try
            {
                if (teamsIcon == null)
                {
                    string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                    string teamsPath = Path.Combine(localAppData, "Microsoft", "Teams", "current", "Teams.exe");
                    if (File.Exists(teamsPath)) teamsIcon = Icon.ExtractAssociatedIcon(teamsPath);
                }
            }
            catch { }
        }

        private void InitializeUI()
        {
            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.Manual;
            this.TopMost = true;
            this.ShowInTaskbar = false;
            this.BackColor = Color.FromArgb(28, 32, 42); // #1C202A VC++ Dark Theme
            this.DoubleBuffered = true;

            int width = 380;
            int height = (mode == PopupMode.Ticket) ? 200 : 154;
            this.Size = new Size(width, height);

            // 1. Header Panel (RGB 36, 41, 54)
            Panel headerPanel = new Panel
            {
                Location = new Point(0, 0),
                Size = new Size(width, 36),
                BackColor = Color.FromArgb(36, 41, 54) // #242936
            };
            headerPanel.MouseDown += (s, e) => DragWindow();

            // Rocket Icon Picture Box
            PictureBox rocketPic = new PictureBox
            {
                Location = new Point(10, 8),
                Size = new Size(18, 18),
                SizeMode = PictureBoxSizeMode.StretchImage,
                BackColor = Color.Transparent
            };
            if (rocketIcon != null)
            {
                rocketPic.Image = rocketIcon.ToBitmap();
            }
            rocketPic.MouseDown += (s, e) => DragWindow();
            headerPanel.Controls.Add(rocketPic);

            // Title Label (#61AFEF Blue)
            string subDomainSuffix = string.IsNullOrEmpty(App.SubDomain) ? "" : $" ({App.SubDomain})";
            titleLabel = new Label
            {
                Text = (mode == PopupMode.Ticket) ? $"SnowLauncher{subDomainSuffix}" : "SnowLauncher - Quick Comms",
                ForeColor = Color.FromArgb(97, 175, 239), // #61AFEF
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Location = new Point(34, 7),
                AutoSize = true,
                BackColor = Color.Transparent
            };
            titleLabel.MouseDown += (s, e) => DragWindow();
            headerPanel.Controls.Add(titleLabel);

            // Timer Label ("7s" / "Paused")
            timerLabel = new Label
            {
                Text = "7s",
                ForeColor = Color.FromArgb(171, 178, 191), // #ABB2BF
                Font = new Font("Segoe UI", 8.5f, FontStyle.Regular),
                Location = new Point(width - 85, 9),
                Size = new Size(50, 20),
                TextAlign = ContentAlignment.MiddleRight,
                BackColor = Color.Transparent
            };
            headerPanel.Controls.Add(timerLabel);

            // Close 'X' Button
            Button closeBtn = new Button
            {
                Text = "✕",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(171, 178, 191),
                BackColor = Color.Transparent,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(26, 26),
                Location = new Point(width - 30, 5),
                Cursor = Cursors.Hand
            };
            closeBtn.FlatAppearance.BorderSize = 0;
            closeBtn.FlatAppearance.MouseOverBackColor = Color.FromArgb(240, 70, 70);
            closeBtn.MouseEnter += (s, e) => closeBtn.ForeColor = Color.White;
            closeBtn.MouseLeave += (s, e) => closeBtn.ForeColor = Color.FromArgb(171, 178, 191);
            closeBtn.Click += (s, e) => this.Close();
            headerPanel.Controls.Add(closeBtn);

            this.Controls.Add(headerPanel);

            // 2. Main Instruction Label
            Label mainInstruction = new Label
            {
                Text = (mode == PopupMode.Ticket) ? $"Click below to open ticket: {itemContent}" : $"Chat With: {itemContent}",
                ForeColor = Color.FromArgb(220, 223, 228), // #DCDFE4
                Font = new Font("Segoe UI", 9.5f, FontStyle.Regular),
                Location = new Point(16, 44),
                Size = new Size(width - 32, 22),
                TextAlign = ContentAlignment.MiddleLeft,
                BackColor = Color.Transparent
            };
            this.Controls.Add(mainInstruction);

            // 3. Action Buttons Setup (VC++ Style)
            if (mode == PopupMode.Ticket)
            {
                // Row 1: Full-width Primary Button "Open INC1234567" (348px x 38px)
                Button btnPrimary = CreateVCButton($"Open {itemContent}", null, new Point(16, 74), new Size(348, 38));
                btnPrimary.Click += (s, e) => { LaunchBrowser("default"); this.Close(); };
                this.Controls.Add(btnPrimary);

                // Row 2: "Chrome" (170px x 38px) & "Edge" (170px x 38px)
                Button btnChrome = CreateVCButton("Chrome", chromeIcon, new Point(16, 120), new Size(170, 38));
                btnChrome.Click += (s, e) => { LaunchBrowser("chrome"); this.Close(); };
                this.Controls.Add(btnChrome);

                Button btnEdge = CreateVCButton("Edge", edgeIcon, new Point(194, 120), new Size(170, 38));
                btnEdge.Click += (s, e) => { LaunchBrowser("msedge"); this.Close(); };
                this.Controls.Add(btnEdge);
            }
            else
            {
                // Email Mode: "Teams Chat" (170px x 38px) & "Outlook Email" (170px x 38px)
                Button btnTeams = CreateVCButton("Teams Chat", teamsIcon, new Point(16, 74), new Size(170, 38));
                btnTeams.Click += (s, e) =>
                {
                    Process.Start(new ProcessStartInfo($"msteams:/l/chat/0/0?users={itemContent}") { UseShellExecute = true });
                    this.Close();
                };
                this.Controls.Add(btnTeams);

                Button btnOutlook = CreateVCButton("Outlook Email", outlookIcon, new Point(194, 74), new Size(170, 38));
                btnOutlook.Click += (s, e) =>
                {
                    string mailto = string.IsNullOrEmpty(App.LastTicketNumber)
                        ? $"mailto:{itemContent}"
                        : $"mailto:{itemContent}?subject={App.LastTicketNumber}";
                    Process.Start(new ProcessStartInfo(mailto) { UseShellExecute = true });
                    this.Close();
                };
                this.Controls.Add(btnOutlook);
            }

            // 4. Footer Link / Info (Feedback Link)
            string footerText = "Love this? Send Feedback";
            LinkLabel feedbackLink = new LinkLabel
            {
                Text = footerText,
                UseMnemonic = false,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Regular),
                ForeColor = Color.FromArgb(171, 178, 191), // #ABB2BF
                LinkColor = Color.FromArgb(97, 175, 239), // #61AFEF
                ActiveLinkColor = Color.FromArgb(61, 140, 209),
                VisitedLinkColor = Color.FromArgb(97, 175, 239),
                DisabledLinkColor = Color.FromArgb(171, 178, 191),
                LinkBehavior = LinkBehavior.HoverUnderline,
                Location = new Point(0, height - 32),
                Size = new Size(width, 22),
                TextAlign = ContentAlignment.MiddleCenter,
                AutoSize = false,
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand
            };
            int linkStart = footerText.IndexOf("Send Feedback", StringComparison.OrdinalIgnoreCase);
            if (linkStart >= 0)
            {
                feedbackLink.LinkArea = new LinkArea(linkStart, "Send Feedback".Length);
            }
            feedbackLink.LinkClicked += (s, e) => { App.OpenFeedback(); this.Close(); };
            this.Controls.Add(feedbackLink);

            // Hover Pause / Resume Timer Logic
            AttachHoverEvents(this);
            foreach (Control c in this.Controls)
            {
                AttachHoverEvents(c);
            }
        }

        private void AttachHoverEvents(Control ctrl)
        {
            ctrl.MouseEnter += (s, e) =>
            {
                isMouseOverForm = true;
                timerLabel.Text = "Paused";
            };
            ctrl.MouseLeave += (s, e) =>
            {
                Point pt = this.PointToClient(Cursor.Position);
                if (!this.ClientRectangle.Contains(pt))
                {
                    isMouseOverForm = false;
                    timerLabel.Text = $"{remainingSeconds}s";
                }
            };
        }

        private Button CreateVCButton(string text, Icon? icon, Point location, Size size)
        {
            Button btn = new Button
            {
                Text = text,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = Color.FromArgb(220, 223, 228), // #DCDFE4
                BackColor = Color.FromArgb(44, 50, 64),    // #2C3240
                FlatStyle = FlatStyle.Flat,
                Location = location,
                Size = size,
                Cursor = Cursors.Hand,
                TextAlign = ContentAlignment.MiddleCenter
            };

            btn.FlatAppearance.BorderSize = 1;
            btn.FlatAppearance.BorderColor = Color.FromArgb(60, 68, 86); // #3C4456

            if (icon != null)
            {
                btn.Image = new Bitmap(icon.ToBitmap(), new Size(18, 18));
                btn.ImageAlign = ContentAlignment.MiddleLeft;
                btn.TextImageRelation = TextImageRelation.ImageBeforeText;
            }

            // VC++ Hover Colors: #3D8CD1 background, #61AFEF border, #FFFFFF text
            btn.MouseEnter += (s, e) =>
            {
                btn.BackColor = Color.FromArgb(61, 140, 209);
                btn.FlatAppearance.BorderColor = Color.FromArgb(97, 175, 239);
                btn.ForeColor = Color.White;
            };
            btn.MouseLeave += (s, e) =>
            {
                btn.BackColor = Color.FromArgb(44, 50, 64);
                btn.FlatAppearance.BorderColor = Color.FromArgb(60, 68, 86);
                btn.ForeColor = Color.FromArgb(220, 223, 228);
            };

            return btn;
        }

        private void DragWindow()
        {
            ReleaseCapture();
            SendMessage(this.Handle, WM_NCLBUTTONDOWN, HT_CAPTION, 0);
        }

        private void PositionNearTaskbar()
        {
            Rectangle workArea = Screen.PrimaryScreen?.WorkingArea ?? SystemInformation.WorkingArea;
            int x = workArea.Right - this.Width - 16;
            int y = workArea.Bottom - this.Height - 16;
            this.Location = new Point(x, y);
        }

        private void StartTimer()
        {
            autoCloseTimer = new System.Windows.Forms.Timer();
            autoCloseTimer.Interval = 1000;
            autoCloseTimer.Tick += (s, e) =>
            {
                if (!isMouseOverForm)
                {
                    remainingSeconds--;
                    if (remainingSeconds <= 0)
                    {
                        autoCloseTimer?.Stop();
                        this.Close();
                    }
                    else
                    {
                        timerLabel.Text = $"{remainingSeconds}s";
                    }
                }
            };
            autoCloseTimer.Start();
        }

        private void LaunchBrowser(string browserType)
        {
            string domain = string.IsNullOrWhiteSpace(App.SubDomain) ? "service-now" : App.SubDomain;
            string url = $"https://{domain}.service-now.com/nav_to.do?uri=task.do%3Fsysparm_query%3Dnumber%3D{itemContent}";

            if (browserType == "chrome")
            {
                string p1 = @"C:\Program Files\Google\Chrome\Application\chrome.exe";
                string p2 = @"C:\Program Files (x86)\Google\Chrome\Application\chrome.exe";
                string target = File.Exists(p1) ? p1 : (File.Exists(p2) ? p2 : "");
                if (!string.IsNullOrEmpty(target))
                {
                    string args = string.IsNullOrEmpty(App.SelectedChromeProfile)
                        ? $"\"{url}\""
                        : $"--profile-directory=\"{App.SelectedChromeProfile}\" \"{url}\"";
                    Process.Start(new ProcessStartInfo(target, args) { UseShellExecute = true });
                    return;
                }
            }
            else if (browserType == "msedge")
            {
                string p1 = @"C:\Program Files\Microsoft\Edge\Application\msedge.exe";
                string p2 = @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe";
                string target = File.Exists(p1) ? p1 : (File.Exists(p2) ? p2 : "");
                if (!string.IsNullOrEmpty(target))
                {
                    string args = string.IsNullOrEmpty(App.SelectedEdgeProfile)
                        ? $"\"{url}\""
                        : $"--profile-directory=\"{App.SelectedEdgeProfile}\" \"{url}\"";
                    Process.Start(new ProcessStartInfo(target, args) { UseShellExecute = true });
                    return;
                }
            }

            // Default Browser fallback
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            // Outer Border Pen (#61AFEF Blue, 1.5px)
            using (Pen borderPen = new Pen(Color.FromArgb(97, 175, 239), 1.5f))
            {
                e.Graphics.DrawRectangle(borderPen, 0, 0, this.Width - 1, this.Height - 1);
            }
        }
    }
}
