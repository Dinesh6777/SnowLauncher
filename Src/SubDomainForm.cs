using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace SnowLauncher
{
    public class SubDomainForm : Form
    {
        private TextBox txtSubDomain = null!;
        private Label lblLivePreview = null!;
        private RichTextBox rtbExample = null!;
        private Button btnSave = null!;
        private Button btnCancel = null!;
        private bool isInitialStartup;

        // Win32 Borderless Dragging
        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern int SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);

        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int HT_CAPTION = 0x2;

        public SubDomainForm(bool isInitialStartup = false)
        {
            this.isInitialStartup = isInitialStartup;
            InitializeUI();
        }

        private void InitializeUI()
        {
            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.TopMost = true;
            this.ShowInTaskbar = true;
            this.BackColor = Color.FromArgb(28, 32, 42); // #1C202A VC++ Dark Theme
            this.DoubleBuffered = true;
            this.Size = new Size(380, 335);

            // 1. Header Panel
            Panel headerPanel = new Panel
            {
                Location = new Point(0, 0),
                Size = new Size(380, 36),
                BackColor = Color.FromArgb(36, 41, 54) // #242936
            };
            headerPanel.MouseDown += (s, e) => DragWindow();

            // App Icon in Title Bar & Form Icon
            Icon? rocketIcon = null;
            try
            {
                string appDir = App.GetAppDirectory();
                string icoPath = System.IO.Path.Combine(appDir, "Assets", "rocket.ico");
                if (System.IO.File.Exists(icoPath))
                {
                    rocketIcon = new Icon(icoPath);
                }
                else
                {
                    string exePath = Process.GetCurrentProcess().MainModule?.FileName ?? "";
                    if (!string.IsNullOrEmpty(exePath) && System.IO.File.Exists(exePath))
                    {
                        rocketIcon = Icon.ExtractAssociatedIcon(exePath);
                    }
                }
            }
            catch { }

            if (rocketIcon != null)
            {
                this.Icon = rocketIcon;
            }

            PictureBox rocketPic = new PictureBox
            {
                Size = new Size(16, 16),
                Location = new Point(10, 10),
                SizeMode = PictureBoxSizeMode.StretchImage,
                BackColor = Color.Transparent
            };
            if (rocketIcon != null)
            {
                rocketPic.Image = rocketIcon.ToBitmap();
            }
            else
            {
                rocketPic.Image = SystemIcons.Application.ToBitmap();
            }
            rocketPic.MouseDown += (s, e) => DragWindow();
            headerPanel.Controls.Add(rocketPic);

            Label titleLabel = new Label
            {
                Text = "SnowLauncher - ServiceNow Setup",
                ForeColor = Color.FromArgb(97, 175, 239), // #61AFEF Blue
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Location = new Point(32, 8),
                AutoSize = true,
                BackColor = Color.Transparent
            };
            titleLabel.MouseDown += (s, e) => DragWindow();
            headerPanel.Controls.Add(titleLabel);

            Button closeBtn = new Button
            {
                Text = "✕",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(171, 178, 191),
                BackColor = Color.Transparent,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(26, 26),
                Location = new Point(348, 5),
                Cursor = Cursors.Hand
            };
            closeBtn.FlatAppearance.BorderSize = 0;
            closeBtn.FlatAppearance.MouseOverBackColor = Color.FromArgb(240, 70, 70);
            closeBtn.MouseEnter += (s, e) => closeBtn.ForeColor = Color.White;
            closeBtn.MouseLeave += (s, e) => closeBtn.ForeColor = Color.FromArgb(171, 178, 191);
            closeBtn.Click += (s, e) =>
            {
                this.DialogResult = DialogResult.Cancel;
                this.Close();
            };
            headerPanel.Controls.Add(closeBtn);
            this.Controls.Add(headerPanel);

            // 2. Instruction Label
            Label lblInstruction = new Label
            {
                Text = "Enter your company's ServiceNow sub-domain:",
                ForeColor = Color.FromArgb(220, 223, 228), // #DCDFE4
                Font = new Font("Segoe UI", 9.5f, FontStyle.Regular),
                Location = new Point(16, 48),
                Size = new Size(348, 22),
                TextAlign = ContentAlignment.MiddleLeft,
                BackColor = Color.Transparent
            };
            this.Controls.Add(lblInstruction);

            // 3. Input Textbox
            txtSubDomain = new TextBox
            {
                Location = new Point(16, 74),
                Size = new Size(348, 28),
                Font = new Font("Segoe UI", 10.5f, FontStyle.Regular),
                BackColor = Color.FromArgb(44, 50, 64),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Text = App.SubDomain
            };
            txtSubDomain.TextChanged += TxtSubDomain_TextChanged;
            this.Controls.Add(txtSubDomain);

            // 4. Example Display RichTextBox (Highlighting Sub-Domain)
            rtbExample = new RichTextBox
            {
                Location = new Point(16, 108),
                Size = new Size(348, 66),
                ReadOnly = true,
                BorderStyle = BorderStyle.None,
                BackColor = Color.FromArgb(28, 32, 42),
                ScrollBars = RichTextBoxScrollBars.None,
                Font = new Font("Segoe UI", 9f)
            };
            UpdateExampleFormatting();
            this.Controls.Add(rtbExample);

            // 5. Live Preview Label
            lblLivePreview = new Label
            {
                Location = new Point(16, 180),
                Size = new Size(348, 40),
                Font = new Font("Segoe UI", 9f, FontStyle.Italic),
                ForeColor = Color.FromArgb(171, 178, 191),
                BackColor = Color.FromArgb(36, 41, 54),
                TextAlign = ContentAlignment.MiddleCenter
            };
            this.Controls.Add(lblLivePreview);
            UpdateLivePreview();

            // 6. Action Buttons (Save & Cancel)
            btnSave = CreateVCButton("Save Sub-Domain", new Point(110, 236), new Size(140, 36), true);
            btnSave.Click += BtnSave_Click;
            this.Controls.Add(btnSave);

            btnCancel = CreateVCButton(isInitialStartup ? "Exit App" : "Cancel", new Point(258, 236), new Size(106, 36), false);
            btnCancel.Click += (s, e) =>
            {
                this.DialogResult = DialogResult.Cancel;
                this.Close();
            };
            this.Controls.Add(btnCancel);

            this.AcceptButton = btnSave;
            this.CancelButton = btnCancel;
        }

        private void UpdateExampleFormatting()
        {
            rtbExample.Clear();
            
            // Format: Example URL: https://[acme].service-now.com  ➔ Sub-domain: acme
            rtbExample.SelectionColor = Color.FromArgb(171, 178, 191);
            rtbExample.SelectionFont = new Font("Segoe UI", 9f, FontStyle.Regular);
            rtbExample.AppendText("Example: If your ServiceNow URL is ");

            rtbExample.SelectionColor = Color.FromArgb(220, 223, 228);
            rtbExample.AppendText("https://");

            // HIGHLIGHT SUB-DOMAIN IN BOLD BLUE (#61AFEF) WITH BACKGROUND SHADING
            rtbExample.SelectionColor = Color.FromArgb(97, 175, 239); // #61AFEF
            rtbExample.SelectionFont = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            rtbExample.AppendText("acme");

            rtbExample.SelectionColor = Color.FromArgb(220, 223, 228);
            rtbExample.SelectionFont = new Font("Segoe UI", 9f, FontStyle.Regular);
            rtbExample.AppendText(".service-now.com\n");

            rtbExample.SelectionColor = Color.FromArgb(171, 178, 191);
            rtbExample.AppendText("Enter ");

            rtbExample.SelectionColor = Color.FromArgb(97, 175, 239);
            rtbExample.SelectionFont = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            rtbExample.AppendText("acme");

            rtbExample.SelectionColor = Color.FromArgb(171, 178, 191);
            rtbExample.SelectionFont = new Font("Segoe UI", 9f, FontStyle.Regular);
            rtbExample.AppendText(" in the box above.");
        }

        private string CleanSubDomainInput(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "";
            string cleaned = raw.Trim();
            cleaned = Regex.Replace(cleaned, @"^https?://", "", RegexOptions.IgnoreCase);
            cleaned = Regex.Replace(cleaned, @"\.service-now\.com.*$", "", RegexOptions.IgnoreCase);
            cleaned = cleaned.Trim('/', '\\', ' ');
            return cleaned;
        }

        private void TxtSubDomain_TextChanged(object? sender, EventArgs e)
        {
            UpdateLivePreview();
        }

        private void UpdateLivePreview()
        {
            string cleaned = CleanSubDomainInput(txtSubDomain.Text);
            if (string.IsNullOrEmpty(cleaned))
            {
                lblLivePreview.Text = "Resulting URL: https://<subdomain>.service-now.com";
                lblLivePreview.ForeColor = Color.FromArgb(171, 178, 191);
            }
            else
            {
                lblLivePreview.Text = $"Resulting URL: https://{cleaned}.service-now.com";
                lblLivePreview.ForeColor = Color.FromArgb(97, 175, 239);
            }
        }

        private void BtnSave_Click(object? sender, EventArgs e)
        {
            string sub = CleanSubDomainInput(txtSubDomain.Text);
            if (string.IsNullOrWhiteSpace(sub))
            {
                MessageBox.Show("Please enter a valid ServiceNow sub-domain name.", "Invalid Input", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtSubDomain.Focus();
                return;
            }

            txtSubDomain.Text = sub;
            App.SubDomain = sub;
            App.SaveIniSettings();

            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        private Button CreateVCButton(string text, Point location, Size size, bool isPrimary)
        {
            Button btn = new Button
            {
                Text = text,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = Color.FromArgb(220, 223, 228),
                BackColor = isPrimary ? Color.FromArgb(61, 140, 209) : Color.FromArgb(44, 50, 64),
                FlatStyle = FlatStyle.Flat,
                Location = location,
                Size = size,
                Cursor = Cursors.Hand,
                TextAlign = ContentAlignment.MiddleCenter
            };

            btn.FlatAppearance.BorderSize = 1;
            btn.FlatAppearance.BorderColor = isPrimary ? Color.FromArgb(97, 175, 239) : Color.FromArgb(60, 68, 86);

            btn.MouseEnter += (s, e) =>
            {
                btn.BackColor = Color.FromArgb(97, 175, 239);
                btn.ForeColor = Color.White;
            };
            btn.MouseLeave += (s, e) =>
            {
                btn.BackColor = isPrimary ? Color.FromArgb(61, 140, 209) : Color.FromArgb(44, 50, 64);
                btn.ForeColor = Color.FromArgb(220, 223, 228);
            };

            return btn;
        }

        private void DragWindow()
        {
            ReleaseCapture();
            SendMessage(this.Handle, WM_NCLBUTTONDOWN, HT_CAPTION, 0);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (Pen borderPen = new Pen(Color.FromArgb(97, 175, 239), 1.5f))
            {
                e.Graphics.DrawRectangle(borderPen, 0, 0, this.Width - 1, this.Height - 1);
            }
        }
    }
}
