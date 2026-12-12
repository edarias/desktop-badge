using System;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.Win32;

namespace WorkStationSupport.DesktopBadge
{
    /// <summary>
    /// Reads the virtual desktop state Windows keeps in the user's registry.
    ///   VirtualDesktopIDs      binary, 16 bytes per desktop, in Task View order
    ///   CurrentVirtualDesktop  binary, 16 bytes
    ///   Desktops\{guid}\Name   only present for a desktop the user renamed
    /// </summary>
    internal static class DesktopState
    {
        public const string KeyPath = @"Software\Microsoft\Windows\CurrentVersion\Explorer\VirtualDesktops";

        private const int GuidSize = 16;

        public static DesktopInfo Read()
        {
            using (RegistryKey? key = Registry.CurrentUser.OpenSubKey(KeyPath))
            {
                List<Guid> order = SplitGuids(key?.GetValue("VirtualDesktopIDs") as byte[]);
                Guid current = ReadCurrentId(key, order);

                int index = order.IndexOf(current);
                if (index < 0)
                {
                    index = 0;
                }

                return new DesktopInfo(current, index + 1, Math.Max(order.Count, 1), ReadName(key, current));
            }
        }

        /// <summary>Names of all desktops in Task View order (used by the render test).</summary>
        public static List<DesktopInfo> ReadAll()
        {
            var all = new List<DesktopInfo>();
            using (RegistryKey? key = Registry.CurrentUser.OpenSubKey(KeyPath))
            {
                List<Guid> order = SplitGuids(key?.GetValue("VirtualDesktopIDs") as byte[]);
                for (int i = 0; i < order.Count; i++)
                {
                    all.Add(new DesktopInfo(order[i], i + 1, order.Count, ReadName(key, order[i])));
                }
            }

            return all;
        }

        private static Guid ReadCurrentId(RegistryKey? key, List<Guid> order)
        {
            byte[]? raw = key?.GetValue("CurrentVirtualDesktop") as byte[];
            if (raw == null || raw.Length != GuidSize)
            {
                raw = ReadSessionCurrent();
            }

            if (raw != null && raw.Length == GuidSize)
            {
                return new Guid(raw);
            }

            return order.Count > 0 ? order[0] : Guid.Empty;
        }

        /// <summary>Older builds keep the current desktop per session instead.</summary>
        private static byte[]? ReadSessionCurrent()
        {
            int session = Process.GetCurrentProcess().SessionId;
            string path = @"Software\Microsoft\Windows\CurrentVersion\Explorer\SessionInfo\"
                + session + @"\VirtualDesktops";
            using (RegistryKey? key = Registry.CurrentUser.OpenSubKey(path))
            {
                return key?.GetValue("CurrentVirtualDesktop") as byte[];
            }
        }

        private static string? ReadName(RegistryKey? key, Guid id)
        {
            if (key == null || id == Guid.Empty)
            {
                return null;
            }

            using (RegistryKey? desktop = key.OpenSubKey(@"Desktops\" + id.ToString("B")))
            {
                return desktop?.GetValue("Name") as string;
            }
        }

        private static List<Guid> SplitGuids(byte[]? raw)
        {
            var result = new List<Guid>();
            if (raw == null)
            {
                return result;
            }

            for (int offset = 0; offset + GuidSize <= raw.Length; offset += GuidSize)
            {
                var chunk = new byte[GuidSize];
                Array.Copy(raw, offset, chunk, 0, GuidSize);
                result.Add(new Guid(chunk));
            }

            return result;
        }
    }
}
