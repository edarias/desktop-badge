using System;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace WorkStationSupport.DesktopBadge
{
    /// <summary>
    /// Ties the parts together: tray icon, corner label, registry watcher, tray menu.
    /// </summary>
    internal sealed class BadgeApp : ApplicationContext
    {
        private const int MaxTooltipLength = 120;

        private readonly BadgeSettings settings;
        private readonly TraceLog trace;
        private readonly NotifyIcon trayIcon = new NotifyIcon();
        private readonly NameLabel label = new NameLabel();
        private readonly DesktopWatcher watcher = new DesktopWatcher();
        private readonly DesktopFollower follower = new DesktopFollower();
        private readonly HotkeyWindow hotkeys = new HotkeyWindow();
        private readonly DesktopSwitcher switcher;
        private readonly ToolStripMenuItem hotkeysItem = new ToolStripMenuItem("Desktop hotkeys (" + HotkeyWindow.KeysText + "number)");
        private readonly ToolStripMenuItem showLabelItem = new ToolStripMenuItem("Show name label");
        private readonly ToolStripMenuItem cornerMenu = new ToolStripMenuItem("Label position");

        private readonly EventWaitHandle exitSignal =
            new EventWaitHandle(false, EventResetMode.AutoReset, Program.ExitSignalName);

        private RegisteredWaitHandle? exitWait;
        private bool disposed;
        private int desktopItemCount;
        private BadgeIcon? badge;
        private DesktopInfo? current;

        public BadgeApp(BadgeSettings settings, TraceLog trace)
        {
            this.settings = settings;
            this.trace = trace;
            switcher = new DesktopSwitcher(trace.Write);

            // Create the label's window now so background events can be marshalled through it.
            IntPtr unused = label.Handle;
            label.SetCorner(settings.Corner);

            trayIcon.ContextMenuStrip = BuildMenu();
            trayIcon.MouseClick += OnTrayClick;

            RefreshDesktop("start");
            trayIcon.Visible = true;

            watcher.Changed += OnRegistryChanged;
            bool watching = watcher.Start();
            trace.Write("watcher started: " + watching);

            SystemEvents.DisplaySettingsChanged += OnDisplayChanged;

            // Lets the installer (or "DesktopBadge.exe --exit") close this instance cleanly.
            exitWait = ThreadPool.RegisterWaitForSingleObject(exitSignal, OnExitSignal, null, Timeout.Infinite, true);

            hotkeys.Pressed += switcher.GoTo;
            ApplyHotkeys();
        }

        private void ApplyHotkeys()
        {
            if (settings.Hotkeys)
            {
                trace.Write("hotkeys registered: " + hotkeys.RegisterAll() + " of 9");
            }
            else
            {
                hotkeys.UnregisterAll();
                trace.Write("hotkeys off");
            }
        }

        private void ToggleHotkeys()
        {
            settings.Hotkeys = !settings.Hotkeys;
            settings.Save();
            hotkeysItem.Checked = settings.Hotkeys;
            ApplyHotkeys();
        }

        /// <summary>
        /// Puts one entry per desktop at the top of the tray menu each time it opens; clicking an
        /// entry jumps to that desktop.
        /// </summary>
        private void RebuildDesktopItems(ContextMenuStrip menu)
        {
            for (; desktopItemCount > 0; desktopItemCount--)
            {
                ToolStripItem old = menu.Items[0];
                menu.Items.RemoveAt(0);
                old.Dispose();
            }

            int currentNumber = current == null ? 0 : current.Number;
            foreach (DesktopInfo desktop in DesktopState.ReadAll())
            {
                int number = desktop.Number;
                var item = new ToolStripMenuItem(desktop.Caption.Replace("&", "&&"));
                item.Checked = number == currentNumber;
                if (hotkeys.IsRegistered(number))
                {
                    item.ShortcutKeyDisplayString = HotkeyWindow.KeysText + number;
                }

                item.Click += delegate { switcher.GoTo(number); };
                menu.Items.Insert(desktopItemCount++, item);
            }
        }

        private void OnExitSignal(object? state, bool timedOut)
        {
            try
            {
                label.BeginInvoke(new Action(ExitThread));
            }
            catch (InvalidOperationException)
            {
                // Already exiting.
            }
        }

        private ContextMenuStrip BuildMenu()
        {
            var menu = new ContextMenuStrip();
            menu.Items.Add(new ToolStripSeparator());
            RebuildDesktopItems(menu);
            menu.Opening += delegate { RebuildDesktopItems(menu); };

            hotkeysItem.Checked = settings.Hotkeys;
            hotkeysItem.Click += delegate { ToggleHotkeys(); };
            menu.Items.Add(hotkeysItem);

            showLabelItem.Checked = settings.ShowLabel;
            showLabelItem.Click += delegate { ToggleLabel(); };
            menu.Items.Add(showLabelItem);

            foreach (LabelCorner corner in Enum.GetValues<LabelCorner>())
            {
                LabelCorner choice = corner;
                var item = new ToolStripMenuItem(CornerText(choice));
                item.Checked = choice == settings.Corner;
                item.Tag = choice;
                item.Click += delegate { ChooseCorner(choice); };
                cornerMenu.DropDownItems.Add(item);
            }

            menu.Items.Add(cornerMenu);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Exit", null, delegate { ExitThread(); });
            return menu;
        }

        private static string CornerText(LabelCorner corner)
        {
            switch (corner)
            {
                case LabelCorner.TopLeft: return "Top left";
                case LabelCorner.TopCenter: return "Top center";
                case LabelCorner.TopRight: return "Top right";
                case LabelCorner.BottomLeft: return "Bottom left";
                default: return "Bottom right";
            }
        }

        private void OnTrayClick(object? sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                ToggleLabel();
            }
        }

        private void ToggleLabel()
        {
            settings.ShowLabel = !settings.ShowLabel;
            settings.Save();
            showLabelItem.Checked = settings.ShowLabel;
            ApplyLabelVisibility();
        }

        private void ChooseCorner(LabelCorner corner)
        {
            settings.Corner = corner;
            settings.Save();
            foreach (ToolStripMenuItem item in cornerMenu.DropDownItems)
            {
                item.Checked = (LabelCorner)item.Tag! == corner;
            }

            label.SetCorner(corner);
        }

        private void ApplyLabelVisibility()
        {
            if (settings.ShowLabel && !label.Visible)
            {
                label.Show();
            }
            else if (!settings.ShowLabel && label.Visible)
            {
                label.Hide();
            }
        }

        private void OnRegistryChanged(object? sender, EventArgs e)
        {
            // Raised on the watcher thread; hop to the UI thread.
            try
            {
                label.BeginInvoke(new Action(delegate { RefreshDesktop("registry change"); }));
            }
            catch (InvalidOperationException)
            {
                // The label is gone: the app is exiting.
            }
        }

        private void OnDisplayChanged(object? sender, EventArgs e)
        {
            RefreshDesktop("display change", true);
        }

        private void RefreshDesktop(string reason, bool force = false)
        {
            DesktopInfo info;
            try
            {
                info = DesktopState.Read();
            }
            catch (Exception ex)
            {
                trace.Write(reason + ": read failed: " + ex.Message);
                return;
            }

            if (force || !info.Equals(current))
            {
                current = info;
                ShowDesktop(info);
                trace.Write(reason + ": now " + info.Number + "/" + info.Count + " '" + info.Name + "'");
            }

            if (label.Visible)
            {
                trace.Write("  " + follower.Follow(label.Handle, info.Id));
            }
        }

        private void ShowDesktop(DesktopInfo info)
        {
            BadgeIcon? old = badge;
            badge = new BadgeIcon(info.Number, SystemInformation.SmallIconSize);
            trayIcon.Icon = badge.Icon;
            old?.Dispose();

            string tip = "Desktop " + info.Caption + " (of " + info.Count + ")";
            if (info.HasCustomName == false)
            {
                tip = info.Caption + " (of " + info.Count + ")";
            }

            trayIcon.Text = tip.Length > MaxTooltipLength ? tip.Substring(0, MaxTooltipLength) : tip;

            label.SetDesktop(info);
            ApplyLabelVisibility();
        }

        protected override void Dispose(bool disposing)
        {
            // Runs twice: Application.Run disposes the context when the loop ends, then the using
            // block in Main does. A second pass over the disposed handles crashes the exit.
            if (disposing && !disposed)
            {
                disposed = true;
                SystemEvents.DisplaySettingsChanged -= OnDisplayChanged;
                exitWait?.Unregister(null);
                exitSignal.Dispose();
                watcher.Dispose();
                follower.Dispose();
                hotkeys.Dispose();
                switcher.Dispose();
                trayIcon.Visible = false;
                trayIcon.Dispose();
                label.Dispose();
                badge?.Dispose();
                trace.Write("exit");
            }

            base.Dispose(disposing);
        }
    }
}
