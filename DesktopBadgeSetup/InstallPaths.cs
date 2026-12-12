using System;
using System.IO;

namespace WorkStationSupport.DesktopBadgeSetup
{
    /// <summary>
    /// Every place the installer touches. The DESKTOPBADGE_SETUP_TEST environment variable adds a
    /// suffix to all of them, so the installer can be tested beside a real install.
    /// </summary>
    internal static class InstallPaths
    {
        public const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

        /// <summary>Must match Program.ExitSignalName in DesktopBadge.</summary>
        public const string ExitSignalName = @"Local\WorkStationSupport.DesktopBadge.Exit";

        public static readonly string TestSuffix =
            Environment.GetEnvironmentVariable("DESKTOPBADGE_SETUP_TEST") ?? string.Empty;

        public static bool IsTest
        {
            get { return TestSuffix.Length > 0; }
        }

        public static string AppName
        {
            get { return "DesktopBadge" + TestSuffix; }
        }

        public static string InstallDir
        {
            get
            {
                string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                return Path.Combine(local, "Programs", AppName);
            }
        }

        public static string AppExe
        {
            get { return Path.Combine(InstallDir, "DesktopBadge.exe"); }
        }

        public static string SetupExe
        {
            get { return Path.Combine(InstallDir, "DesktopBadgeSetup.exe"); }
        }

        public static string UninstallKey
        {
            get { return @"Software\Microsoft\Windows\CurrentVersion\Uninstall\" + AppName; }
        }
    }
}
