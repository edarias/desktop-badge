using System;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

namespace WorkStationSupport.DesktopBadge
{
    /// <summary>
    /// Raises <see cref="Changed"/> when anything under the VirtualDesktops registry key changes
    /// (switch, rename, add, remove). Uses the registry change notification, so it sleeps until
    /// Windows signals it: no polling. The event is raised on a background thread.
    /// </summary>
    internal sealed class DesktopWatcher : IDisposable
    {
        private const uint NotifyChangeName = 0x00000001;
        private const uint NotifyChangeLastSet = 0x00000004;
        private const uint NotifyThreadAgnostic = 0x10000000;

        private readonly AutoResetEvent changeSignal = new AutoResetEvent(false);
        private readonly ManualResetEvent stopSignal = new ManualResetEvent(false);
        private RegistryKey? key;
        private Thread? thread;

        public event EventHandler? Changed;

        /// <summary>Returns false when the key does not exist or the notification cannot be set.</summary>
        public bool Start()
        {
            key = Registry.CurrentUser.OpenSubKey(DesktopState.KeyPath);
            if (key == null || !Arm())
            {
                return false;
            }

            thread = new Thread(WaitLoop);
            thread.IsBackground = true;
            thread.Name = "DesktopWatcher";
            thread.Start();
            return true;
        }

        private void WaitLoop()
        {
            var handles = new WaitHandle[] { stopSignal, changeSignal };
            while (WaitHandle.WaitAny(handles) == 1)
            {
                // Re-arm before telling anyone, so a change made while they read is not lost.
                bool armed = Arm();
                Changed?.Invoke(this, EventArgs.Empty);
                if (!armed)
                {
                    return;
                }
            }
        }

        private bool Arm()
        {
            int error = RegNotifyChangeKeyValue(
                key!.Handle,
                true,
                NotifyChangeName | NotifyChangeLastSet | NotifyThreadAgnostic,
                changeSignal.SafeWaitHandle,
                true);
            return error == 0;
        }

        public void Dispose()
        {
            stopSignal.Set();
            if (thread != null && thread != Thread.CurrentThread)
            {
                thread.Join(1000);
            }

            key?.Dispose();
            changeSignal.Dispose();
            stopSignal.Dispose();
        }

        [DllImport("advapi32.dll")]
        private static extern int RegNotifyChangeKeyValue(
            SafeRegistryHandle key,
            bool watchSubtree,
            uint notifyFilter,
            SafeWaitHandle notifyEvent,
            bool asynchronous);
    }
}
