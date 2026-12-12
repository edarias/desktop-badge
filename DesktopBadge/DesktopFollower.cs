using System;
using System.Runtime.InteropServices;

namespace WorkStationSupport.DesktopBadge
{
    /// <summary>
    /// Fallback that keeps the label on the desktop the user is looking at, using the documented
    /// IVirtualDesktopManager (shobjidl_core.h). A tool window is normally shown on every desktop
    /// and this does nothing; if Windows ties the label to one desktop, it is moved to the current one.
    /// </summary>
    internal sealed class DesktopFollower : IDisposable
    {
        private static readonly Guid ManagerClsid = new Guid("aa509086-5ca9-4c25-8f95-589d3c07b48a");

        private IVirtualDesktopManager? manager;

        public DesktopFollower()
        {
            try
            {
                Type? type = Type.GetTypeFromCLSID(ManagerClsid);
                manager = type == null ? null : Activator.CreateInstance(type) as IVirtualDesktopManager;
            }
            catch (Exception)
            {
                manager = null;
            }
        }

        /// <summary>Returns a short description of what it found and did, for the trace log.</summary>
        public string Follow(IntPtr window, Guid currentDesktop)
        {
            if (manager == null)
            {
                return "manager unavailable";
            }

            try
            {
                int hr = manager.IsWindowOnCurrentVirtualDesktop(window, out int onCurrent);
                if (hr != 0)
                {
                    return "IsWindowOnCurrentVirtualDesktop hr=0x" + hr.ToString("X8");
                }

                if (onCurrent != 0)
                {
                    return "label already on current desktop";
                }

                Guid target = currentDesktop;
                hr = manager.MoveWindowToDesktop(window, ref target);
                return "label moved to current desktop, hr=0x" + hr.ToString("X8");
            }
            catch (Exception ex)
            {
                return "follow failed: " + ex.Message;
            }
        }

        /// <summary>Releases the COM object on the UI thread that created it.</summary>
        public void Dispose()
        {
            if (manager != null)
            {
                Marshal.ReleaseComObject(manager);
                manager = null;
            }
        }

        [ComImport]
        [Guid("a5cd92ff-29be-454c-8d04-d82879fb3f1b")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IVirtualDesktopManager
        {
            [PreserveSig]
            int IsWindowOnCurrentVirtualDesktop(IntPtr topLevelWindow, out int onCurrentDesktop);

            [PreserveSig]
            int GetWindowDesktopId(IntPtr topLevelWindow, out Guid desktopId);

            [PreserveSig]
            int MoveWindowToDesktop(IntPtr topLevelWindow, ref Guid desktopId);
        }
    }
}
