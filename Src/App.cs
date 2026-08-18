using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace SnowLauncher
{
    public class ProfileInfo
    {
        public string DirectoryName { get; set; } = "";
        public string DisplayName { get; set; } = "";
    }

    public static class App
    {
        public static string SubDomain { get; set; } = "";
        public static bool IsMonitoring { get; set; } = true;
        public static string SelectedChromeProfile { get; set; } = "";
        public static string SelectedEdgeProfile { get; set; } = "";
        public static List<ProfileInfo> ChromeProfiles { get; set; } = new List<ProfileInfo>();
        public static List<ProfileInfo> EdgeProfiles { get; set; } = new List<ProfileInfo>();

        public static string LastTicketNumber { get; set; } = "";
        public static string SendFeedback { get; set; } = "https://github.com/Dinesh6777/SnowLauncher/discussions/2";
        private static DashboardForm? currentDashboard;
        public static ClipboardWindow? ClipboardListener { get; private set; }
        public static NotifyIcon? SystemTrayIcon { get; private set; }

        public static void InitializeTrayAndClipboard()
        {
            LoadIniSettings();
            DiscoverBrowserProfiles();
            SyncStartupShortcutLocation();
            SetupTrayIcon();
            ClipboardListener = new ClipboardWindow();
        }

        private static void SetupTrayIcon()
        {
            SystemTrayIcon = new NotifyIcon();
            SystemTrayIcon.Text = string.IsNullOrEmpty(SubDomain) 
                ? "SnowLauncher v1.0" 
                : $"SnowLauncher v1.0 ({SubDomain})";

            try
            {
                string exePath = Process.GetCurrentProcess().MainModule?.FileName ?? "";
                if (!string.IsNullOrEmpty(exePath) && File.Exists(exePath))
                {
                    SystemTrayIcon.Icon = Icon.ExtractAssociatedIcon(exePath);
                }
            }
            catch { }

            if (SystemTrayIcon.Icon == null)
            {
                SystemTrayIcon.Icon = SystemIcons.Application;
            }

            SystemTrayIcon.Visible = true;
            SystemTrayIcon.ShowBalloonTip(3000, "SnowLauncher v1.0", $"Started running in System Tray. Sub-domain: {SubDomain}", ToolTipIcon.Info);

            SystemTrayIcon.ContextMenuStrip = BuildContextMenu();
            SystemTrayIcon.DoubleClick += (s, e) => ShowDashboard(PopupMode.Ticket, "INC1234567");
        }

        public static ContextMenuStrip BuildContextMenu()
        {
            var menu = new ContextMenuStrip();

            var titleItem = new ToolStripMenuItem("SnowLauncher v1.0") { Enabled = false };
            menu.Items.Add(titleItem);
            menu.Items.Add(new ToolStripSeparator());

            // ServiceNow Sub-domain setting item
            string subDomainLabel = string.IsNullOrEmpty(SubDomain) 
                ? "Configure ServiceNow Sub-Domain..." 
                : $"ServiceNow Sub-Domain ({SubDomain})...";
            var subDomainMenu = new ToolStripMenuItem(subDomainLabel);
            subDomainMenu.Click += (s, e) => PromptForSubDomain(false);
            menu.Items.Add(subDomainMenu);

            menu.Items.Add(new ToolStripSeparator());

            var monItem = new ToolStripMenuItem("Clipboard Monitoring Active")
            {
                Checked = IsMonitoring,
                CheckOnClick = true
            };
            monItem.CheckedChanged += (s, e) =>
            {
                IsMonitoring = monItem.Checked;
                SaveIniSettings();
            };
            menu.Items.Add(monItem);

            var startupItem = new ToolStripMenuItem("Run at Windows Startup (VDI & PC)")
            {
                Checked = IsStartupEnabled(),
                CheckOnClick = true
            };
            startupItem.CheckedChanged += (s, e) => ToggleStartup(startupItem.Checked);
            menu.Items.Add(startupItem);

            menu.Items.Add(new ToolStripSeparator());

            // Chrome Profile Submenu
            var chromeMenu = new ToolStripMenuItem("Chrome Profile");
            var defaultChrome = new ToolStripMenuItem("Auto / Default Profile")
            {
                Checked = string.IsNullOrEmpty(SelectedChromeProfile)
            };
            defaultChrome.Click += (s, e) => { SelectedChromeProfile = ""; SaveIniSettings(); UpdateMenuCheckStates(menu); };
            chromeMenu.DropDownItems.Add(defaultChrome);

            foreach (var p in ChromeProfiles)
            {
                var pItem = new ToolStripMenuItem(p.DisplayName)
                {
                    Checked = SelectedChromeProfile == p.DirectoryName
                };
                string dirName = p.DirectoryName;
                pItem.Click += (s, e) => { SelectedChromeProfile = dirName; SaveIniSettings(); UpdateMenuCheckStates(menu); };
                chromeMenu.DropDownItems.Add(pItem);
            }
            menu.Items.Add(chromeMenu);

            // Edge Profile Submenu
            var edgeMenu = new ToolStripMenuItem("Edge Profile");
            var defaultEdge = new ToolStripMenuItem("Auto / Default Profile")
            {
                Checked = string.IsNullOrEmpty(SelectedEdgeProfile)
            };
            defaultEdge.Click += (s, e) => { SelectedEdgeProfile = ""; SaveIniSettings(); UpdateMenuCheckStates(menu); };
            edgeMenu.DropDownItems.Add(defaultEdge);

            foreach (var p in EdgeProfiles)
            {
                var pItem = new ToolStripMenuItem(p.DisplayName)
                {
                    Checked = SelectedEdgeProfile == p.DirectoryName
                };
                string dirName = p.DirectoryName;
                pItem.Click += (s, e) => { SelectedEdgeProfile = dirName; SaveIniSettings(); UpdateMenuCheckStates(menu); };
                edgeMenu.DropDownItems.Add(pItem);
            }
            menu.Items.Add(edgeMenu);

            menu.Items.Add(new ToolStripSeparator());
            var testTicket = new ToolStripMenuItem("Test Ticket Popup (INC1234567)");
            testTicket.Click += (s, e) => ShowDashboard(PopupMode.Ticket, "INC1234567");
            menu.Items.Add(testTicket);

            var testEmail = new ToolStripMenuItem("Test Email Popup (user@company.com)");
            testEmail.Click += (s, e) => ShowDashboard(PopupMode.Email, "user@company.com");
            menu.Items.Add(testEmail);

            menu.Items.Add(new ToolStripSeparator());
            var starGithub = new ToolStripMenuItem("Give us a Star on GitHub");
            starGithub.Click += (s, e) =>
            {
                try
                {
                    Process.Start(new ProcessStartInfo("https://github.com/Dinesh6777/SnowLauncher") { UseShellExecute = true });
                }
                catch
                {
                    try
                    {
                        Process.Start(new ProcessStartInfo("cmd", "/c start \"\" \"https://github.com/Dinesh6777/SnowLauncher\"") { CreateNoWindow = true, UseShellExecute = false });
                    }
                    catch { }
                }
            };
            menu.Items.Add(starGithub);

            var feedback = new ToolStripMenuItem("Send Feedback");
            feedback.Click += (s, e) => OpenFeedback();
            menu.Items.Add(feedback);

            var exit = new ToolStripMenuItem("Exit");
            exit.Click += (s, e) =>
            {
                if (SystemTrayIcon != null)
                {
                    SystemTrayIcon.Visible = false;
                    SystemTrayIcon.Dispose();
                }
                ClipboardListener?.Dispose();
                Environment.Exit(0);
            };
            menu.Items.Add(exit);

            return menu;
        }

        public static bool PromptForSubDomain(bool isInitialStartup)
        {
            using (var form = new SubDomainForm(isInitialStartup))
            {
                var res = form.ShowDialog();
                if (res == DialogResult.OK && !string.IsNullOrEmpty(SubDomain))
                {
                    if (SystemTrayIcon != null)
                    {
                        SystemTrayIcon.Text = $"SnowLauncher v1.0 ({SubDomain})";
                        SystemTrayIcon.ContextMenuStrip = BuildContextMenu();
                        SystemTrayIcon.ShowBalloonTip(3000, "Sub-Domain Updated", $"SnowLauncher configured for: {SubDomain}.service-now.com", ToolTipIcon.Info);
                    }
                    return true;
                }
            }
            return false;
        }

        private static void UpdateMenuCheckStates(ContextMenuStrip menu)
        {
            if (menu.Items.Count > 5 && menu.Items[5] is ToolStripMenuItem chromeMenu)
            {
                foreach (ToolStripItem item in chromeMenu.DropDownItems)
                {
                    if (item is ToolStripMenuItem menuItem && menuItem.Text != null)
                    {
                        if (menuItem.Text.StartsWith("Auto"))
                            menuItem.Checked = string.IsNullOrEmpty(SelectedChromeProfile);
                        else
                            menuItem.Checked = SelectedChromeProfile != "" && menuItem.Text.Contains(SelectedChromeProfile);
                    }
                }
            }
            if (menu.Items.Count > 6 && menu.Items[6] is ToolStripMenuItem edgeMenu)
            {
                foreach (ToolStripItem item in edgeMenu.DropDownItems)
                {
                    if (item is ToolStripMenuItem menuItem && menuItem.Text != null)
                    {
                        if (menuItem.Text.StartsWith("Auto"))
                            menuItem.Checked = string.IsNullOrEmpty(SelectedEdgeProfile);
                        else
                            menuItem.Checked = SelectedEdgeProfile != "" && menuItem.Text.Contains(SelectedEdgeProfile);
                    }
                }
            }
        }

        // --- Windows Startup Folder Helper (VDI & Physical PC Compatible) ---
        private static string GetStartupShortcutPath()
        {
            string startupFolder = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
            return Path.Combine(startupFolder, "SnowLauncher.lnk");
        }

        public static bool IsStartupEnabled()
        {
            return File.Exists(GetStartupShortcutPath());
        }

        public static void ToggleStartup(bool enable)
        {
            string shortcutPath = GetStartupShortcutPath();
            string exePath = Process.GetCurrentProcess().MainModule?.FileName ?? "";

            if (enable)
            {
                if (!string.IsNullOrEmpty(exePath) && File.Exists(exePath))
                {
                    CreateShellLink(shortcutPath, exePath, Path.GetDirectoryName(exePath) ?? "");
                    SystemTrayIcon?.ShowBalloonTip(3000, "Startup Enabled", "SnowLauncher will run at Windows startup (VDI & PC).", ToolTipIcon.Info);
                }
            }
            else
            {
                if (File.Exists(shortcutPath))
                {
                    try
                    {
                        File.Delete(shortcutPath);
                        SystemTrayIcon?.ShowBalloonTip(3000, "Startup Disabled", "SnowLauncher removed from Windows startup folder.", ToolTipIcon.Info);
                    }
                    catch { }
                }
            }
            SaveIniSettings();
        }

        private static void SyncStartupShortcutLocation()
        {
            if (IsStartupEnabled())
            {
                string exePath = Process.GetCurrentProcess().MainModule?.FileName ?? "";
                if (!string.IsNullOrEmpty(exePath) && File.Exists(exePath))
                {
                    CreateShellLink(GetStartupShortcutPath(), exePath, Path.GetDirectoryName(exePath) ?? "");
                }
            }
        }

        private static void CreateShellLink(string shortcutPath, string targetPath, string workingDir)
        {
            try
            {
                var link = (IShellLinkW)new ShellLink();
                link.SetPath(targetPath);
                link.SetWorkingDirectory(workingDir);
                link.SetDescription("SnowLauncher ServiceNow Quick Launcher");

                var file = (IPersistFile)link;
                file.Save(shortcutPath, true);
            }
            catch
            {
                // Fallback: Internet Shortcut .url format if COM IShellLink is restricted
                try
                {
                    string urlShortcut = Path.ChangeExtension(shortcutPath, ".url");
                    string content = $"[InternetShortcut]\nURL=file:///{targetPath.Replace('\\', '/')}\nIconIndex=0\nIconFile={targetPath}\n";
                    File.WriteAllText(urlShortcut, content);
                }
                catch { }
            }
        }

        public static void ShowDashboard(PopupMode mode, string content)
        {
            if (currentDashboard != null && !currentDashboard.IsDisposed)
            {
                currentDashboard.Close();
                currentDashboard = null;
            }

            currentDashboard = new DashboardForm(mode, content);
            currentDashboard.Show();
        }

        public static void NotifyRunningInstance()
        {
            SystemTrayIcon?.ShowBalloonTip(3000, "SnowLauncher v1.0", "SnowLauncher is active in your System Tray!", ToolTipIcon.Info);
            ShowDashboard(PopupMode.Ticket, "INC1234567");
        }

        public static void OpenFeedback()
        {
            string defaultUrl = "https://github.com/Dinesh6777/SnowLauncher/discussions/2";
            string target = SendFeedback?.Trim() ?? "";

            if (string.IsNullOrWhiteSpace(target) || 
                target.Equals("email/hyperlink", StringComparison.OrdinalIgnoreCase) ||
                target.Equals("email", StringComparison.OrdinalIgnoreCase) ||
                target.Equals("hyperlink", StringComparison.OrdinalIgnoreCase))
            {
                target = defaultUrl;
            }

            // Extract raw email address if target has mailto: prefix
            string rawEmail = target.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase) 
                ? target.Substring(7).Split('?')[0].Trim() 
                : target.Trim();

            // Email handling
            if (rawEmail.Contains("@") && !rawEmail.StartsWith("http://", StringComparison.OrdinalIgnoreCase) && !rawEmail.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                // 1. Try launching native Microsoft Outlook directly if installed on PC
                string[] outlookPaths = new[]
                {
                    @"C:\Program Files\Microsoft Office\root\Office16\OUTLOOK.EXE",
                    @"C:\Program Files (x86)\Microsoft Office\root\Office16\OUTLOOK.EXE",
                    @"C:\Program Files\Microsoft Office\Office16\OUTLOOK.EXE",
                    @"C:\Program Files (x86)\Microsoft Office\Office16\OUTLOOK.EXE",
                    @"C:\Program Files\Microsoft Office\Office15\OUTLOOK.EXE",
                    @"C:\Program Files (x86)\Microsoft Office\Office15\OUTLOOK.EXE"
                };

                foreach (string path in outlookPaths)
                {
                    if (File.Exists(path))
                    {
                        try
                        {
                            Process.Start(path, $"/c ipm.note /m \"{rawEmail}?subject=SnowLauncher%20Feedback\"");
                            return;
                        }
                        catch { }
                    }
                }

                // 2. Try launching outlook.exe directly via system App Paths / PATH
                try
                {
                    Process.Start(new ProcessStartInfo("outlook.exe", $"/c ipm.note /m \"{rawEmail}?subject=SnowLauncher%20Feedback\"") { UseShellExecute = true });
                    return;
                }
                catch { }

                // 3. Fallback for Gmail webmail compose if Outlook is absent
                if (rawEmail.EndsWith("@gmail.com", StringComparison.OrdinalIgnoreCase))
                {
                    string gmailUrl = $"https://mail.google.com/mail/?view=cm&fs=1&to={Uri.EscapeDataString(rawEmail)}&su=SnowLauncher%20Feedback";
                    try
                    {
                        Process.Start(new ProcessStartInfo(gmailUrl) { UseShellExecute = true });
                        return;
                    }
                    catch { }
                }

                // 4. Standard mailto: protocol launch
                string mailtoUri = $"mailto:{rawEmail}?subject=SnowLauncher%20Feedback";
                try
                {
                    Process.Start(new ProcessStartInfo(mailtoUri) { UseShellExecute = true });
                    return;
                }
                catch
                {
                    try
                    {
                        Process.Start(new ProcessStartInfo("cmd", $"/c start \"\" \"{mailtoUri}\"") { CreateNoWindow = true, UseShellExecute = false });
                        return;
                    }
                    catch { }
                }
            }

            // Web URL handling
            if (!target.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
                !target.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                target = "https://" + target;
            }

            try
            {
                Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
            }
            catch
            {
                try
                {
                    Process.Start(new ProcessStartInfo("cmd", $"/c start \"\" \"{target.Replace("&", "^&")}\"") { CreateNoWindow = true, UseShellExecute = false });
                }
                catch { }
            }
        }

        public static void OpenFeedbackEmail()
        {
            OpenFeedback();
        }

        // --- INI Helper (App Directory Primary with Roaming APPDATA Fallback for Read-Only Locations) ---
        public static string GetAppDirectory()
        {
            try
            {
                string? exePath = Process.GetCurrentProcess().MainModule?.FileName;
                if (!string.IsNullOrEmpty(exePath) && File.Exists(exePath))
                {
                    string? dir = Path.GetDirectoryName(exePath);
                    if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
                    {
                        return dir;
                    }
                }
            }
            catch { }
            return AppContext.BaseDirectory;
        }

        public static string GetIniPath()
        {
            string appDir = GetAppDirectory();
            string appDataFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SnowLauncher");
            string[] possibleNames = new[] { "settings.ini", "SnowLauncher.ini" };

            // 1. Check local app directory first
            foreach (var name in possibleNames)
            {
                string path = Path.Combine(appDir, name);
                if (File.Exists(path)) return path;
            }

            // 2. Fallback to APPDATA if app directory is read-only
            foreach (var name in possibleNames)
            {
                string path = Path.Combine(appDataFolder, name);
                if (File.Exists(path)) return path;
            }

            return Path.Combine(appDir, "SnowLauncher.ini");
        }

        private static string GetWritableIniPath()
        {
            string appDir = GetAppDirectory();
            string localIni = Path.Combine(appDir, "SnowLauncher.ini");

            if (IsDirectoryWritable(appDir))
            {
                return localIni;
            }

            // App directory is read-only, fallback to APPDATA
            string appDataFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SnowLauncher");
            if (!Directory.Exists(appDataFolder))
            {
                try { Directory.CreateDirectory(appDataFolder); } catch { }
            }
            return Path.Combine(appDataFolder, "SnowLauncher.ini");
        }

        private static bool IsDirectoryWritable(string dirPath)
        {
            try
            {
                string testFile = Path.Combine(dirPath, $"_perm_test_{Guid.NewGuid():N}.tmp");
                File.WriteAllText(testFile, "test");
                if (File.Exists(testFile)) File.Delete(testFile);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static void LoadIniSettings()
        {
            string appDir = GetAppDirectory();
            string appDataFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SnowLauncher");

            string[] iniCandidates = new[]
            {
                Path.Combine(appDir, "SnowLauncher.ini"),
                Path.Combine(appDir, "settings.ini"),
                Path.Combine(appDataFolder, "SnowLauncher.ini"),
                Path.Combine(appDataFolder, "settings.ini")
            };

            foreach (string iniPath in iniCandidates)
            {
                if (!File.Exists(iniPath)) continue;

                try
                {
                    foreach (string line in File.ReadAllLines(iniPath))
                    {
                        string trimmed = line.Trim();
                        if (trimmed.StartsWith(";") || trimmed.StartsWith("#") || trimmed.StartsWith("[")) continue;
                        int idx = trimmed.IndexOf('=');
                        if (idx > 0)
                        {
                            string key = trimmed.Substring(0, idx).Trim();
                            string val = trimmed.Substring(idx + 1).Trim();

                            if (key.Equals("SubDomain", StringComparison.OrdinalIgnoreCase)) SubDomain = val;
                            else if (key.Equals("ChromeProfile", StringComparison.OrdinalIgnoreCase)) SelectedChromeProfile = val;
                            else if (key.Equals("EdgeProfile", StringComparison.OrdinalIgnoreCase)) SelectedEdgeProfile = val;
                            else if (key.Equals("IsMonitoring", StringComparison.OrdinalIgnoreCase)) IsMonitoring = (val != "0");
                            else if (key.Equals("SendFeedback", StringComparison.OrdinalIgnoreCase)) SendFeedback = val;
                        }
                    }
                }
                catch { }
            }
        }

        public static void SaveIniSettings()
        {
            string iniPath = GetWritableIniPath();
            try
            {
                string? dir = Path.GetDirectoryName(iniPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                var sb = new StringBuilder();
                sb.AppendLine("[Settings]");
                sb.AppendLine($"SubDomain={SubDomain}");
                sb.AppendLine($"ChromeProfile={SelectedChromeProfile}");
                sb.AppendLine($"EdgeProfile={SelectedEdgeProfile}");
                sb.AppendLine($"IsMonitoring={(IsMonitoring ? "1" : "0")}");
                sb.AppendLine($"RunAtStartup={(IsStartupEnabled() ? "1" : "0")}");
                sb.AppendLine($"SendFeedback={SendFeedback}");

                File.WriteAllText(iniPath, sb.ToString(), Encoding.UTF8);
            }
            catch { }
        }

        private static void DiscoverBrowserProfiles()
        {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string chromeDir = Path.Combine(localAppData, "Google", "Chrome", "User Data");
            string edgeDir = Path.Combine(localAppData, "Microsoft", "Edge", "User Data");

            ChromeProfiles = ScanProfiles(chromeDir);
            EdgeProfiles = ScanProfiles(edgeDir);
        }

        private static List<ProfileInfo> ScanProfiles(string userDataDir)
        {
            var list = new List<ProfileInfo>();
            if (!Directory.Exists(userDataDir)) return list;

            string defaultDir = Path.Combine(userDataDir, "Default");
            if (Directory.Exists(defaultDir))
            {
                string name = ReadProfileName(defaultDir, "Default Profile");
                list.Add(new ProfileInfo { DirectoryName = "Default", DisplayName = name });
            }

            foreach (var dir in Directory.GetDirectories(userDataDir, "Profile *"))
            {
                string dirName = Path.GetFileName(dir);
                string name = ReadProfileName(dir, dirName);
                list.Add(new ProfileInfo { DirectoryName = dirName, DisplayName = name });
            }
            return list;
        }

        private static string ReadProfileName(string profileDir, string fallback)
        {
            string prefFile = Path.Combine(profileDir, "Preferences");
            if (File.Exists(prefFile))
            {
                try
                {
                    string text = File.ReadAllText(prefFile);
                    var match = Regex.Match(text, "\"name\"\\s*:\\s*\"([^\"]+)\"");
                    if (match.Success)
                    {
                        return $"{fallback} ({match.Groups[1].Value})";
                    }
                }
                catch { }
            }
            return fallback;
        }
    }

    // COM ShellLink Interface Definitions for Shortcut Creation
    [ComImport]
    [Guid("00021401-0000-0000-C000-000000000046")]
    internal class ShellLink { }

    [ComImport]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("000214F9-0000-0000-C000-000000000046")]
    internal interface IShellLinkW
    {
        void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszFile, int cchMaxPath, out IntPtr pfd, uint fFlags);
        void GetIDList(out IntPtr ppidl);
        void SetIDList(IntPtr pidl);
        void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszName, int cchMax);
        void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string pszName);
        void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszDir, int cchMax);
        void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string pszDir);
        void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszArgs, int cchMax);
        void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string pszArgs);
        void GetHotkey(out short pwHotkey);
        void SetHotkey(short wHotkey);
        void GetShowCmd(out int piShowCmd);
        void SetShowCmd(int iShowCmd);
        void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszIconPath, int cchIconPath, out int piIcon);
        void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string pszIconPath, int iIcon);
        void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string pszPath, uint dwReserved);
        void Resolve(IntPtr hwnd, uint fFlags);
        void SetPath([MarshalAs(UnmanagedType.LPWStr)] string pszFile);
    }

    // Native Win32 Clipboard Listener Form
    public class ClipboardWindow : Form
    {
        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool AddClipboardFormatListener(IntPtr hwnd);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RemoveClipboardFormatListener(IntPtr hwnd);

        private const int WM_CLIPBOARDUPDATE = 0x031D;
        private const int WM_USER = 0x0400;
        private const int WM_SHOWEXISTING = WM_USER + 100;

        public ClipboardWindow()
        {
            this.FormBorderStyle = FormBorderStyle.None;
            this.ShowInTaskbar = false;
            this.WindowState = FormWindowState.Minimized;
            this.Size = new Size(0, 0);
            this.Opacity = 0;

            // Force immediate HWND creation so OnHandleCreated registers the format listener!
            this.CreateControl();
            IntPtr forceHandle = this.Handle;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            AddClipboardFormatListener(this.Handle);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_CLIPBOARDUPDATE && App.IsMonitoring)
            {
                CheckClipboardText();
            }
            else if (m.Msg == WM_SHOWEXISTING)
            {
                App.NotifyRunningInstance();
            }
            base.WndProc(ref m);
        }

        private void CheckClipboardText()
        {
            try
            {
                string text = "";
                for (int i = 0; i < 5; i++)
                {
                    try
                    {
                        var dataObj = Clipboard.GetDataObject();
                        if (dataObj != null)
                        {
                            if (dataObj.GetDataPresent(DataFormats.UnicodeText))
                            {
                                text = dataObj.GetData(DataFormats.UnicodeText) as string ?? "";
                            }
                            else if (dataObj.GetDataPresent(DataFormats.Text))
                            {
                                text = dataObj.GetData(DataFormats.Text) as string ?? "";
                            }
                        }

                        if (string.IsNullOrEmpty(text) && Clipboard.ContainsText())
                        {
                            text = Clipboard.GetText();
                        }

                        if (!string.IsNullOrEmpty(text)) break;
                    }
                    catch
                    {
                        Thread.Sleep(30);
                    }
                }

                if (!string.IsNullOrWhiteSpace(text))
                {
                    // Remove invisible Unicode spaces, BOMs, and zero-width characters inserted by Teams & Edge
                    text = Regex.Replace(text, @"[\u200B-\u200D\uFEFF\u202F\u2009]", "");
                    text = text.Replace('\u00A0', ' ').Trim();

                    // Match ticket number (INC, RITM, REQ, CHG, CTASK, SCTASK, PRB) with word boundaries
                    var ticketMatch = Regex.Match(text, @"\b(INC|RITM|REQ|CHG|CTASK|SCTASK|PRB)\d+\b", RegexOptions.IgnoreCase);

                    // Match email address with word boundaries
                    var emailMatch = Regex.Match(text, @"\b[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}\b");

                    if (ticketMatch.Success && text.Length < 300)
                    {
                        string matchedTicket = ticketMatch.Value.ToUpper();
                        App.LastTicketNumber = matchedTicket;
                        App.ShowDashboard(PopupMode.Ticket, matchedTicket);
                    }
                    else if (emailMatch.Success && text.Length < 300)
                    {
                        App.ShowDashboard(PopupMode.Email, emailMatch.Value.Trim());
                    }
                }
            }
            catch { }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (this.Handle != IntPtr.Zero)
            {
                RemoveClipboardFormatListener(this.Handle);
            }
            base.OnFormClosing(e);
        }
    }
}
