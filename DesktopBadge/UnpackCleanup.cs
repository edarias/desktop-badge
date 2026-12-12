using System;
using System.IO;
using System.Threading;

namespace WorkStationSupport.DesktopBadge
{
    /// <summary>
    /// The release build unpacks itself to %TEMP%\.net\DesktopBadge\&lt;id&gt;\ on first start, and every
    /// new version gets a new id, so an update would leave about 100 MB of the old version behind.
    /// At start this deletes the unpack folders of other versions. A folder still in use by another
    /// running copy has locked files and is left alone.
    /// </summary>
    internal static class UnpackCleanup
    {
        public static void StartInBackground()
        {
            var thread = new Thread(Run);
            thread.IsBackground = true;
            thread.Name = "UnpackCleanup";
            thread.Start();
        }

        private static void Run()
        {
            try
            {
                string mine = Path.GetFullPath(AppContext.BaseDirectory).TrimEnd(Path.DirectorySeparatorChar);
                DirectoryInfo? parent = Directory.GetParent(mine);

                // Only when running unpacked: ...\.net\DesktopBadge\<id>. A normal build runs from its own folder.
                if (parent == null || parent.Parent == null
                    || !string.Equals(parent.Name, "DesktopBadge", StringComparison.OrdinalIgnoreCase)
                    || !string.Equals(parent.Parent.Name, ".net", StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }

                foreach (DirectoryInfo other in parent.GetDirectories())
                {
                    if (string.Equals(other.FullName.TrimEnd(Path.DirectorySeparatorChar), mine, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    try
                    {
                        other.Delete(true);
                    }
                    catch (IOException)
                    {
                        // In use by another running copy.
                    }
                    catch (UnauthorizedAccessException)
                    {
                    }
                }
            }
            catch (Exception)
            {
                // Housekeeping only; never let it affect the badge.
            }
        }
    }
}
