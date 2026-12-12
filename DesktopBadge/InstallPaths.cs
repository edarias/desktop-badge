using System;
using System.IO;

namespace WorkStationSupport.DesktopBadge
{
    /// <summary>
    /// Every place the installer touches. The DESKTOPBADGE_SETUP_TEST environment variable adds a
    /// suffix to all of them, so the installer can be tested beside a real install.
    /// </summary>
    internal static class InstallPaths
    {
        public const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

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

        /// <summary>Version 1.0.0 kept a separate installer copy here; removed on update.</summary>
        public static string LegacySetupExe
        {
            get { return Path.Combine(InstallDir, "DesktopBadgeSetup.exe"); }
        }

        public static string UninstallKey
        {
            get { return @"Software\Microsoft\Windows\CurrentVersion\Uninstall\" + AppName; }
        }
    }
}
