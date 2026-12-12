using System;
using System.IO;

namespace WorkStationSupport.DesktopBadge
{
    /// <summary>
    /// Optional trace (--trace): one timestamped line per event in DesktopBadge.trace.log beside
    /// the exe. Off by default, so a normal run writes nothing.
    /// </summary>
    internal sealed class TraceLog
    {
        private readonly string? path;

        public TraceLog(bool enabled)
        {
            path = enabled ? Path.Combine(AppContext.BaseDirectory, "DesktopBadge.trace.log") : null;
        }

        public void Write(string message)
        {
            if (path == null)
            {
                return;
            }

            try
            {
                File.AppendAllText(path, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + "  " + message + Environment.NewLine);
            }
            catch (Exception)
            {
                // Tracing is a test aid; never let it break the badge.
            }
        }
    }
}
