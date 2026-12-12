using System;
using System.IO;

namespace WorkStationSupport.DesktopBadge
{
    /// <summary>
    /// The folder that holds DesktopBadge.exe, where the settings file and the trace log go.
    /// Not AppContext.BaseDirectory: the release build unpacks itself to a temp folder at start,
    /// and BaseDirectory then points there instead of at the exe.
    /// </summary>
    internal static class AppFolder
    {
        public static string Path
        {
            get
            {
                string? exe = Environment.ProcessPath;
                string? folder = exe == null ? null : System.IO.Path.GetDirectoryName(exe);
                return string.IsNullOrEmpty(folder) ? AppContext.BaseDirectory : folder;
            }
        }
    }
}
