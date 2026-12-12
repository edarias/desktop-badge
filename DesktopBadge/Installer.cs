using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using Microsoft.Win32;

namespace WorkStationSupport.DesktopBadge
{
    /// <summary>
    /// Installs, updates and removes DesktopBadge for the current user. The app is its own
    /// installer: installing copies the running exe into the install folder. Everything is under
    /// %LOCALAPPDATA% and HKCU, so no step needs admin.
    /// </summary>
    internal sealed class Installer
    {
        private const int CopyAttempts = 20;
        private const int CopyRetryMs = 250;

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
            CopySelfAsApp();
            RemoveLegacyFiles();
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

        /// <summary>
        /// Copies the running exe to the install folder. Windows (or a security agent) can hold
        /// the old exe for a moment after its process ends, so the copy is retried for five seconds.
        /// </summary>
        private static void CopySelfAsApp()
        {
            string? self = Environment.ProcessPath;
            if (self == null)
            {
                throw new InvalidOperationException("Cannot find the path of the running program.");
            }

            if (SamePath(self, InstallPaths.AppExe))
            {
                return;
            }

            for (int attempt = 1; ; attempt++)
            {
                try
                {
                    File.Copy(self, InstallPaths.AppExe, true);
                    return;
                }
                catch (IOException) when (attempt < CopyAttempts)
                {
                    Thread.Sleep(CopyRetryMs);
                }
            }
        }

        private static void RemoveLegacyFiles()
        {
            try
            {
                File.Delete(InstallPaths.LegacySetupExe);
            }
            catch (IOException)
            {
                // Still in use (an update started from that old copy); it is harmless if it stays.
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

        private static void WriteUninstallEntry()
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(InstallPaths.UninstallKey))
            {
                string app = "\"" + InstallPaths.AppExe + "\"";
                key.SetValue("DisplayName", InstallPaths.AppName);
                key.SetValue("DisplayVersion", Version);
                key.SetValue("Publisher", "edarias");
                key.SetValue("InstallLocation", InstallPaths.InstallDir);
                key.SetValue("DisplayIcon", InstallPaths.AppExe);
                key.SetValue("UninstallString", app + " --uninstall");
                key.SetValue("QuietUninstallString", app + " --uninstall --quiet");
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
        /// This process is skipped: an uninstall runs as DesktopBadge.exe itself.
        /// Skipped entirely in a test install so the test never touches the real, running badge.
        /// </summary>
        private static void StopRunningBadge()
        {
            if (InstallPaths.IsTest)
            {
                return;
            }

            if (EventWaitHandle.TryOpenExisting(Program.ExitSignalName, out EventWaitHandle? signal))
            {
                signal.Set();
                signal.Dispose();
            }

            int self = Environment.ProcessId;
            foreach (Process process in Process.GetProcessesByName("DesktopBadge"))
            {
                using (process)
                {
                    if (process.Id == self)
                    {
                        continue;
                    }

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
            if (self == null || !SamePath(self, InstallPaths.AppExe))
            {
                return;
            }

            string parked = Path.Combine(Path.GetTempPath(), "DesktopBadge-removed-" + Guid.NewGuid().ToString("N") + ".exe");
            File.Move(self, parked);
        }

        private static bool SamePath(string a, string b)
        {
            return string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase);
        }
    }
}
