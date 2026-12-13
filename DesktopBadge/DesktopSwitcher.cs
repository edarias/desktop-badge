using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace WorkStationSupport.DesktopBadge
{
    /// <summary>
    /// Jumps to a desktop by number. Windows has no documented "go to desktop N", so this replays
    /// the built-in Win+Ctrl+Left/Right shortcut as many times as needed (SendInput), then checks
    /// the registry and sends the remaining steps if Windows dropped some.
    ///
    /// It first waits until the user has let go of the hotkey: keys still held would turn the
    /// replayed shortcut into a different one.
    ///
    /// Limit: Windows does not deliver simulated keys while an elevated (admin) window has focus.
    /// </summary>
    internal sealed class DesktopSwitcher : IDisposable
    {
        private const int TickMs = 20;
        private const int ReleaseTimeoutMs = 2000;
        private const int SettleBaseMs = 400;
        private const int SettlePerStepMs = 300;
        private const int MaxRounds = 3;

        private const ushort VkControl = 0x11;
        private const ushort VkLeft = 0x25;
        private const ushort VkRight = 0x27;
        private const ushort VkLeftWin = 0x5B;

        private static readonly int[] KeysToRelease =
        {
            0x10, 0x11, 0x12, 0x5B, 0x5C, // Shift, Ctrl, Alt, left Win, right Win
            0x70, 0x71, 0x72, 0x73, 0x74, 0x75, 0x76, 0x77, 0x78, // F1..F9
        };

        private readonly Timer timer = new Timer();
        private readonly Action<string> trace;
        private Phase phase = Phase.Idle;
        private int target;
        private int waitedMs;
        private int settleMs;
        private int rounds;

        public DesktopSwitcher(Action<string> trace)
        {
            this.trace = trace;
            timer.Interval = TickMs;
            timer.Tick += delegate { OnTick(); };
        }

        private enum Phase
        {
            Idle,
            WaitForRelease,
            Settle,
        }

        /// <summary>Raised when a jump has ended, whether or not it reached the target.</summary>
        public event EventHandler? Finished;

        public void GoTo(int number)
        {
            target = number;
            waitedMs = 0;
            rounds = 0;
            phase = Phase.WaitForRelease;
            timer.Start();
        }

        private void OnTick()
        {
            waitedMs += TickMs;
            if (phase == Phase.WaitForRelease)
            {
                if (AnyKeyHeld())
                {
                    if (waitedMs >= ReleaseTimeoutMs)
                    {
                        Finish("keys still held after " + ReleaseTimeoutMs + " ms, gave up");
                    }

                    return;
                }

                SendRemainingSteps();
            }
            else if (phase == Phase.Settle && waitedMs >= settleMs)
            {
                SendRemainingSteps();
            }
        }

        private void SendRemainingSteps()
        {
            DesktopInfo now = DesktopState.Read();
            int steps = target - now.Number;
            if (target < 1 || target > now.Count)
            {
                Finish("no desktop " + target + " (there are " + now.Count + ")");
                return;
            }

            if (steps == 0)
            {
                Finish("on desktop " + target + (rounds == 0 ? " already" : " after " + rounds + " round(s)"));
                return;
            }

            if (rounds >= MaxRounds)
            {
                Finish("stopped on desktop " + now.Number + ", wanted " + target);
                return;
            }

            rounds++;
            uint sent = SendSteps(steps);
            trace("goto " + target + ": round " + rounds + ", " + steps + " step(s), " + sent + " key events sent");

            waitedMs = 0;
            settleMs = SettleBaseMs + SettlePerStepMs * Math.Abs(steps);
            phase = Phase.Settle;
        }

        /// <summary>Holds Ctrl+Win and taps the arrow once per step: right for positive, left for negative.</summary>
        private static uint SendSteps(int steps)
        {
            ushort arrow = steps > 0 ? VkRight : VkLeft;
            int taps = Math.Abs(steps);
            var inputs = new Input[4 + taps * 2];
            int i = 0;
            inputs[i++] = Key(VkControl, false, false);
            inputs[i++] = Key(VkLeftWin, false, true);
            for (int tap = 0; tap < taps; tap++)
            {
                inputs[i++] = Key(arrow, false, true);
                inputs[i++] = Key(arrow, true, true);
            }

            inputs[i++] = Key(VkLeftWin, true, true);
            inputs[i] = Key(VkControl, true, false);
            return SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<Input>());
        }

        private static Input Key(ushort virtualKey, bool up, bool extended)
        {
            var input = new Input();
            input.Type = InputKeyboard;
            input.VirtualKey = virtualKey;
            input.Flags = (up ? KeyUp : 0u) | (extended ? ExtendedKey : 0u);
            return input;
        }

        private static bool AnyKeyHeld()
        {
            foreach (int key in KeysToRelease)
            {
                if ((GetAsyncKeyState(key) & 0x8000) != 0)
                {
                    return true;
                }
            }

            return false;
        }

        private void Finish(string outcome)
        {
            timer.Stop();
            phase = Phase.Idle;
            trace("goto " + target + ": " + outcome);
            Finished?.Invoke(this, EventArgs.Empty);
        }

        public void Dispose()
        {
            timer.Dispose();
        }

        private const uint InputKeyboard = 1;
        private const uint ExtendedKey = 0x0001;
        private const uint KeyUp = 0x0002;

        // INPUT with its KEYBDINPUT member, laid out for 64-bit Windows (the union starts at 8, 40 bytes in all).
        [StructLayout(LayoutKind.Explicit, Size = 40)]
        private struct Input
        {
            [FieldOffset(0)]
            public uint Type;

            [FieldOffset(8)]
            public ushort VirtualKey;

            [FieldOffset(10)]
            public ushort ScanCode;

            [FieldOffset(12)]
            public uint Flags;

            [FieldOffset(16)]
            public uint Time;

            [FieldOffset(24)]
            public IntPtr ExtraInfo;
        }

        [DllImport("user32.dll")]
        private static extern uint SendInput(uint count, Input[] inputs, int size);

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int virtualKey);
    }
}
