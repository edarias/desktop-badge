using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;
using Microsoft.Win32;

namespace WorkStationSupport.DesktopBadgeSetup
{
    /// <summary>
    /// Installs, updates and removes DesktopBadge for the current user. Everything is under
    /// %LOCALAPPDATA% and HKCU, so no step needs admin.
    /// </summary>
    internal sealed class Installer
    {
        private const string AppResource = "DesktopBadge.exe";

        public static string Version
        {
            get
            {
                Version? version = typeof(Installer).Assembly.GetName().Version;
                return version == null ? "1.0.0" : version.ToString(3);
            }
        }

        public bool IsInstalled
        {
            get { return File.Exists(InstallPaths.AppExe); }
        }

        public bool StartsAtSignIn
        {
            get
            {
                using (RegistryKey? run = Registry.CurrentUser.OpenSubKey(InstallPaths.RunKey))
                {
                    return run?.GetValue(InstallPaths.AppName) != null;
                }
            }
        }

        public void Install(bool startAtSignIn, bool startNow)
        {
            StopRunningBadge();
            Directory.CreateDirectory(InstallPaths.InstallDir);
            ExtractApp();
            CopySelf();
            WriteUninstallEntry();
            SetStartAtSignIn(startAtSignIn);
            StartMenuShortcut.Create(InstallPaths.AppExe, InstallPaths.InstallDir, "Shows which virtual desktop is active");

            if (startNow)
            {
                var start = new ProcessStartInfo(InstallPaths.AppExe);
                start.UseShellExecute = false;
                start.WorkingDirectory = InstallPaths.InstallDir;
                using (Process.Start(start))
                {
                }
            }
        }

        public void Uninstall()
        {
            StopRunningBadge();
            SetStartAtSignIn(false);
            StartMenuShortcut.Remove();
            Registry.CurrentUser.DeleteSubKeyTree(InstallPaths.UninstallKey, false);
            MoveSelfOutOfInstallDir();

            if (Directory.Exists(InstallPaths.InstallDir))
            {
                Directory.Delete(InstallPaths.InstallDir, true);
            }
        }

        private static void ExtractApp()
        {
            Assembly assembly = typeof(Installer).Assembly;
            using (Stream? source = assembly.GetManifestResourceStream(AppResource))
            {
                if (source == null)
                {
                    throw new InvalidOperationException("The installer does not contain " + AppResource + ".");
                }

                using (FileStream target = OpenForWrite(InstallPaths.AppExe))
                {
                    source.CopyTo(target);
                }
            }
        }

        /// <summary>
        /// Windows (or the security agent) can hold an exe for a moment after its process ends,
        /// so a replace right after stopping the badge is retried for up to five seconds.
        /// </summary>
        private static FileStream OpenForWrite(string path)
        {
            for (int attempt = 1; ; attempt++)
            {
                try
                {
                    return new FileStream(path, FileMode.Create, FileAccess.Write);
                }
                catch (IOException) when (attempt < 20)
                {
                    Thread.Sleep(250);
                }
            }
        }

        /// <summary>Keeps a copy of this installer in the install folder; Installed apps uses it to uninstall.</summary>
        private static void CopySelf()
        {
            string? self = Environment.ProcessPath;
            if (self == null || SamePath(self, InstallPaths.SetupExe))
            {
                return;
            }

            File.Copy(self, InstallPaths.SetupExe, true);
        }

        private static void WriteUninstallEntry()
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(InstallPaths.UninstallKey))
            {
                string setup = "\"" + InstallPaths.SetupExe + "\"";
                key.SetValue("DisplayName", InstallPaths.AppName);
                key.SetValue("DisplayVersion", Version);
                key.SetValue("Publisher", "edarias");
                key.SetValue("InstallLocation", InstallPaths.InstallDir);
                key.SetValue("DisplayIcon", InstallPaths.AppExe);
                key.SetValue("UninstallString", setup + " --uninstall");
                key.SetValue("QuietUninstallString", setup + " --uninstall --quiet");
                key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                key.SetValue("EstimatedSize", InstalledKilobytes(), RegistryValueKind.DWord);
            }
        }

        private static int InstalledKilobytes()
        {
            long bytes = 0;
            foreach (string file in Directory.GetFiles(InstallPaths.InstallDir))
            {
                bytes += new FileInfo(file).Length;
            }

            return (int)(bytes / 1024);
        }

        private static void SetStartAtSignIn(bool enabled)
        {
            using (RegistryKey run = Registry.CurrentUser.CreateSubKey(InstallPaths.RunKey))
            {
                if (enabled)
                {
                    run.SetValue(InstallPaths.AppName, "\"" + InstallPaths.AppExe + "\"");
                }
                else
                {
                    run.DeleteValue(InstallPaths.AppName, false);
                }
            }
        }

        /// <summary>
        /// Asks a running DesktopBadge to exit through its named event, then ends whatever is left.
        /// Skipped in a test install so the test never touches the real, running badge.
        /// </summary>
        private static void StopRunningBadge()
        {
            if (InstallPaths.IsTest)
            {
                return;
            }

            if (EventWaitHandle.TryOpenExisting(InstallPaths.ExitSignalName, out EventWaitHandle? signal))
            {
                signal.Set();
                signal.Dispose();
            }

            foreach (Process process in Process.GetProcessesByName("DesktopBadge"))
            {
                using (process)
                {
                    try
                    {
                        if (!process.WaitForExit(3000))
                        {
                            process.Kill();
                            process.WaitForExit(3000);
                        }
                    }
                    catch (Exception)
                    {
                        // It exited on its own between the checks.
                    }
                }
            }
        }

        /// <summary>
        /// A running exe cannot be deleted but can be renamed, so when the uninstall runs from the
        /// install folder this file moves itself to the temp folder first. No helper process.
        /// </summary>
        private static void MoveSelfOutOfInstallDir()
        {
            string? self = Environment.ProcessPath;
            if (self == null || !SamePath(self, InstallPaths.SetupExe))
            {
                return;
            }

            string parked = Path.Combine(Path.GetTempPath(), "DesktopBadgeSetup-removed-" + Guid.NewGuid().ToString("N") + ".exe");
            File.Move(self, parked);
        }

        private static bool SamePath(string a, string b)
        {
            return string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase);
        }
    }
}
