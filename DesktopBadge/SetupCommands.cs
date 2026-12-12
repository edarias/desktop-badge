using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace WorkStationSupport.DesktopBadge
{
    /// <summary>
    /// The installer side of the exe. DesktopBadge is its own installer, so the download is one
    /// file: when the exe is named like a setup file (DesktopBadge-Setup-1.0.1.exe) or gets
    /// --setup, it shows the installer window instead of starting the tray app.
    ///
    ///   --setup                 show the installer window
    ///   --install --quiet       install with sign-in start, without a window, without starting it
    ///   --uninstall [--quiet]   remove (Installed apps runs this); asks first unless --quiet
    ///   --render-setup-png FILE draw the installer window to FILE and exit (test aid)
    /// </summary>
    internal static class SetupCommands
    {
        /// <summary>Returns the exit code when the arguments were a setup command, otherwise null.</summary>
        public static int? TryRun(string[] args)
        {
            bool quiet = Array.IndexOf(args, "--quiet") >= 0;

            if (Array.IndexOf(args, "--uninstall") >= 0)
            {
                return Uninstall(quiet);
            }

            if (Array.IndexOf(args, "--install") >= 0 && quiet)
            {
                return Run(delegate { new Installer().Install(true, false); });
            }

            if (args.Length == 2 && args[0] == "--render-setup-png")
            {
                return RenderPng(args[1]);
            }

            if (Array.IndexOf(args, "--setup") >= 0 || (args.Length == 0 && HasSetupName()))
            {
                Application.Run(new SetupForm());
                return ExitCodes.Ok;
            }

            return null;
        }

        private static bool HasSetupName()
        {
            string? path = Environment.ProcessPath;
            return path != null
                && Path.GetFileNameWithoutExtension(path).IndexOf("setup", StringComparison.OrdinalIgnoreCase) >= 0;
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

        /// <summary>Shows the window fully transparent, draws it to a PNG, and exits.</summary>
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
}
