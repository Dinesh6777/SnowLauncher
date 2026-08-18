using System;
using System.Windows.Forms;

namespace SnowLauncher
{
    internal static class Program
    {
        [STAThread]
        public static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Load settings first to check for ServiceNow sub-domain
            App.LoadIniSettings();

            if (string.IsNullOrWhiteSpace(App.SubDomain))
            {
                bool configured = App.PromptForSubDomain(isInitialStartup: true);
                if (!configured || string.IsNullOrWhiteSpace(App.SubDomain))
                {
                    // User canceled initial setup or didn't set a sub-domain, exit app
                    return;
                }
            }

            App.InitializeTrayAndClipboard();
            Application.Run();
        }
    }
}
