using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace WorkStationSupport.DesktopBadgeSetup
{
    /// <summary>
    /// Entry point. Usage:
    ///   DesktopBadgeSetup.exe                       show the installer window
    ///   DesktopBadgeSetup.exe --uninstall           ask, then remove (used by Installed apps)
    ///   DesktopBadgeSetup.exe --uninstall --quiet   remove without any window
    ///   DesktopBadgeSetup.exe --install --quiet     install with sign-in start, without starting it
    ///   DesktopBadgeSetup.exe --render-png FILE     draw the installer window to FILE and exit
    /// </summary>
    public static class Program
    {
        [STAThread]
        public static int Main(string[] args)
        {
            Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            bool quiet = Array.IndexOf(args, "--quiet") >= 0;

            if (Array.IndexOf(args, "--uninstall") >= 0)
            {
                return Uninstall(quiet);
            }

            if (Array.IndexOf(args, "--install") >= 0 && quiet)
            {
                return Run(delegate { new Installer().Install(true, false); });
            }

            if (args.Length == 2 && args[0] == "--render-png")
            {
                return RenderPng(args[1]);
            }

            Application.Run(new SetupForm());
            return ExitCodes.Ok;
        }

        private static int Uninstall(bool quiet)
        {
            if (quiet)
            {
                return Run(delegate { new Installer().Uninstall(); });
            }

            string name = InstallPaths.AppName;
            DialogResult answer = MessageBox.Show(
                "Remove " + name + " from this PC?", name + " Setup",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (answer != DialogResult.Yes)
            {
                return ExitCodes.Ok;
            }

            try
            {
                new Installer().Uninstall();
                MessageBox.Show(name + " was removed.", name + " Setup", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return ExitCodes.Ok;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Uninstall failed: " + ex.Message, name + " Setup", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return ExitCodes.Failed;
            }
        }

        private static int Run(Action action)
        {
            try
            {
                action();
                return ExitCodes.Ok;
            }
            catch (Exception)
            {
                return ExitCodes.Failed;
            }
        }

        /// <summary>Test aid: shows the window fully transparent, draws it to a PNG, and exits.</summary>
        private static int RenderPng(string file)
        {
            using (var form = new SetupForm())
            {
                form.Opacity = 0;
                form.ShowInTaskbar = false;
                form.Show();
                using (var bitmap = new Bitmap(form.Width, form.Height))
                {
                    form.DrawToBitmap(bitmap, new Rectangle(Point.Empty, form.Size));
                    bitmap.Save(file, ImageFormat.Png);
                }

                form.Close();
            }

            return ExitCodes.Ok;
        }
    }

    public static class ExitCodes
    {
        public const int Ok = 0;
        public const int Failed = 1;
    }
}
