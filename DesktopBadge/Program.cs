using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace WorkStationSupport.DesktopBadge
{
    /// <summary>
    /// Entry point. Usage:
    ///   DesktopBadge.exe                    run the tray badge (one instance per user session)
    ///   DesktopBadge.exe --trace            same, and log every event to DesktopBadge.trace.log
    ///   DesktopBadge.exe --goto N           jump to desktop N (logs to DesktopBadge.trace.log)
    ///   DesktopBadge.exe --exit            ask the running instance to exit
    ///   DesktopBadge.exe --dump FILE       write the desktop state as text to FILE and exit
    ///   DesktopBadge.exe --render-png DIR   draw the icons and labels as PNG files in DIR and exit
    /// The exe is also its own installer; see <see cref="SetupCommands"/> for --setup, --install, --uninstall.
    /// </summary>
    public static class Program
    {
        /// <summary>Named event a running instance waits on; setting it makes that instance exit.</summary>
        public const string ExitSignalName = @"Local\WorkStationSupport.DesktopBadge.Exit";

        private const string InstanceName = @"Local\WorkStationSupport.DesktopBadge";

        [STAThread]
        public static int Main(string[] args)
        {
            Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            if (args.Length == 2 && args[0] == "--dump")
            {
                return Dump(args[1]);
            }

            if (args.Length == 2 && args[0] == "--render-png")
            {
                return RenderPng(args[1]);
            }

            int? setupResult = SetupCommands.TryRun(args);
            if (setupResult.HasValue)
            {
                return setupResult.Value;
            }

            if (args.Length == 1 && args[0] == "--exit")
            {
                if (EventWaitHandle.TryOpenExisting(ExitSignalName, out EventWaitHandle? signal))
                {
                    signal.Set();
                    signal.Dispose();
                }

                return ExitCodes.Ok;
            }

            if (args.Length == 2 && args[0] == "--goto" && int.TryParse(args[1], out int number))
            {
                return GoTo(number);
            }

            using (var instance = new Mutex(true, InstanceName, out bool first))
            {
                if (!first)
                {
                    return ExitCodes.AlreadyRunning;
                }

                UnpackCleanup.StartInBackground();
                bool traceOn = Array.IndexOf(args, "--trace") >= 0;
                using (var app = new BadgeApp(BadgeSettings.Load(), new TraceLog(traceOn)))
                {
                    Application.Run(app);
                }
            }

            return ExitCodes.Ok;
        }

        /// <summary>Jumps to a desktop from the command line; works with or without a running badge.</summary>
        private static int GoTo(int number)
        {
            var log = new TraceLog(true);
            using (var switcher = new DesktopSwitcher(log.Write))
            {
                switcher.Finished += delegate { Application.ExitThread(); };
                switcher.GoTo(number);
                Application.Run();
            }

            return DesktopState.Read().Number == number ? ExitCodes.Ok : ExitCodes.NotReached;
        }

        private static int Dump(string file)
        {
            DesktopInfo current = DesktopState.Read();
            var lines = new List<string>();
            lines.Add("current: " + current.Number + "/" + current.Count + " " + current.Id.ToString("B") + " '" + current.Name + "'");
            foreach (DesktopInfo desktop in DesktopState.ReadAll())
            {
                lines.Add(desktop.Number + ": " + desktop.Id.ToString("B") + " '" + desktop.Name + "' caption='" + desktop.Caption + "'");
            }

            File.WriteAllLines(file, lines);
            return ExitCodes.Ok;
        }

        private static int RenderPng(string directory)
        {
            Directory.CreateDirectory(directory);
            int dpi = SystemInformation.SmallIconSize.Width * 96 / 16;
            using (var font = new Font("Segoe UI Semibold", 11f))
            {
                foreach (DesktopInfo desktop in DesktopState.ReadAll())
                {
                    foreach (int pixels in new[] { 16, 20, 32 })
                    {
                        using (Bitmap icon = BadgeIcon.Draw(desktop.Number, new Size(pixels, pixels)))
                        {
                            icon.Save(Path.Combine(directory, "icon-" + desktop.Number + "-" + pixels + ".png"), ImageFormat.Png);
                        }
                    }

                    Size size = NameLabel.Measure(desktop.Caption, font, dpi);
                    using (var bitmap = new Bitmap(size.Width, size.Height))
                    using (Graphics g = Graphics.FromImage(bitmap))
                    {
                        NameLabel.Draw(g, new Rectangle(Point.Empty, size), desktop.Caption, BadgeIcon.ColorFor(desktop.Number), font, dpi);
                        bitmap.Save(Path.Combine(directory, "label-" + desktop.Number + ".png"), ImageFormat.Png);
                    }
                }
            }

            return ExitCodes.Ok;
        }
    }

    public static class ExitCodes
    {
        public const int Ok = 0;
        public const int Failed = 1;
        public const int AlreadyRunning = 3;
        public const int NotReached = 4;
    }
}
