using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace WorkStationSupport.DesktopBadge
{
    /// <summary>
    /// Registers Ctrl+Alt+Win+1..9 as system-wide hotkeys (RegisterHotKey: no keyboard hook) and
    /// raises <see cref="Pressed"/> with the digit. Lives on a message-only window.
    /// </summary>
    internal sealed class HotkeyWindow : NativeWindow, IDisposable
    {
        public const string KeysText = "Ctrl+Alt+Win+";

        private const int WmHotkey = 0x0312;
        private const uint ModAlt = 0x0001;
        private const uint ModControl = 0x0002;
        private const uint ModWin = 0x0008;
        private const uint ModNoRepeat = 0x4000;
        private const int FirstDigit = 1;
        private const int LastDigit = 9;

        private static readonly IntPtr MessageOnlyParent = new IntPtr(-3);

        private readonly List<int> registered = new List<int>();

        public HotkeyWindow()
        {
            var cp = new CreateParams();
            cp.Parent = MessageOnlyParent;
            CreateHandle(cp);
        }

        public event Action<int>? Pressed;

        /// <summary>True when the hotkey for that digit is ours (another program may own it).</summary>
        public bool IsRegistered(int digit)
        {
            return registered.Contains(digit);
        }

        /// <summary>Returns how many of the nine hotkeys could be registered.</summary>
        public int RegisterAll()
        {
            for (int digit = FirstDigit; digit <= LastDigit; digit++)
            {
                if (registered.Contains(digit))
                {
                    continue;
                }

                uint key = (uint)('0' + digit);
                if (RegisterHotKey(Handle, digit, ModControl | ModAlt | ModWin | ModNoRepeat, key))
                {
                    registered.Add(digit);
                }
            }

            return registered.Count;
        }

        public void UnregisterAll()
        {
            foreach (int digit in registered)
            {
                UnregisterHotKey(Handle, digit);
            }

            registered.Clear();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WmHotkey)
            {
                Pressed?.Invoke((int)m.WParam);
            }

            base.WndProc(ref m);
        }

        public void Dispose()
        {
            if (Handle != IntPtr.Zero)
            {
                UnregisterAll();
                DestroyHandle();
            }
        }

        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr window, int id);
    }
}
