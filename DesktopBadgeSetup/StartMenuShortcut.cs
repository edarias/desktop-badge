using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;

namespace WorkStationSupport.DesktopBadgeSetup
{
    /// <summary>
    /// Creates and removes the per-user Start menu shortcut, through the Windows shell link object
    /// (IShellLinkW + IPersistFile). No script host involved.
    /// </summary>
    internal static class StartMenuShortcut
    {
        public static string FilePath
        {
            get
            {
                string programs = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
                return Path.Combine(programs, InstallPaths.AppName + ".lnk");
            }
        }

        public static void Create(string targetExe, string workingDirectory, string description)
        {
            Type? type = Type.GetTypeFromCLSID(new Guid("00021401-0000-0000-C000-000000000046"));
            if (type == null)
            {
                throw new InvalidOperationException("The Windows shell link object is not available.");
            }

            object link = Activator.CreateInstance(type)!;
            try
            {
                var shellLink = (IShellLinkW)link;
                shellLink.SetPath(targetExe);
                shellLink.SetWorkingDirectory(workingDirectory);
                shellLink.SetDescription(description);
                shellLink.SetIconLocation(targetExe, 0);
                ((IPersistFile)link).Save(FilePath, false);
            }
            finally
            {
                Marshal.ReleaseComObject(link);
            }
        }

        public static void Remove()
        {
            if (File.Exists(FilePath))
            {
                File.Delete(FilePath);
            }
        }

        // Methods must stay in this order: it is the COM vtable order of IShellLinkW.
        [ComImport]
        [Guid("000214F9-0000-0000-C000-000000000046")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IShellLinkW
        {
            void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder file, int maxPath, IntPtr findData, uint flags);

            void GetIDList(out IntPtr idList);

            void SetIDList(IntPtr idList);

            void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder name, int maxName);

            void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string name);

            void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder dir, int maxPath);

            void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string dir);

            void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder args, int maxPath);

            void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string args);

            void GetHotkey(out short hotkey);

            void SetHotkey(short hotkey);

            void GetShowCmd(out int showCmd);

            void SetShowCmd(int showCmd);

            void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder iconPath, int maxIconPath, out int icon);

            void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string iconPath, int icon);

            void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string relativePath, uint reserved);

            void Resolve(IntPtr window, uint flags);

            void SetPath([MarshalAs(UnmanagedType.LPWStr)] string file);
        }
    }
}
