using System;
using System.Drawing;
using System.Windows.Forms;

namespace WorkStationSupport.DesktopBadgeSetup
{
    /// <summary>
    /// The one installer window: what it does, where it goes, two choices, Install / Uninstall / Close.
    /// </summary>
    internal sealed class SetupForm : Form
    {
        private readonly Installer installer = new Installer();
        private readonly CheckBox signInBox = new CheckBox();
        private readonly CheckBox startNowBox = new CheckBox();
        private readonly Label statusLabel = new Label();
        private readonly Button installButton = new Button();
        private readonly Button uninstallButton = new Button();
        private readonly Button closeButton = new Button();

        public SetupForm()
        {
            // Scaled by hand (see Place): WinForms auto-scaling left this window unscaled at 125 %.
            AutoScaleMode = AutoScaleMode.None;

            Text = InstallPaths.AppName + " Setup";
            Font = new Font("Segoe UI", 9F);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(Scale(480), Scale(318));

            var title = new Label();
            title.Text = InstallPaths.AppName + " " + Installer.Version;
            title.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            Place(title, 12, 12, 456, 26);

            var description = new Label();
            description.Text =
                "Shows which virtual desktop you are on: the number in the tray and the name in a small label."
                + Environment.NewLine + Environment.NewLine
                + "Installs for your user only, with a Start menu shortcut. No admin, no service, no scheduled task.";
            Place(description, 12, 44, 456, 86);

            var folder = new Label();
            folder.Text = "Folder: " + InstallPaths.InstallDir;
            folder.AutoEllipsis = true;
            Place(folder, 12, 136, 456, 30);

            signInBox.Text = "Start DesktopBadge when I sign in";
            signInBox.Checked = !installer.IsInstalled || installer.StartsAtSignIn;
            Place(signInBox, 14, 170, 454, 24);

            startNowBox.Text = "Start it now";
            startNowBox.Checked = true;
            Place(startNowBox, 14, 196, 454, 24);

            Place(statusLabel, 12, 228, 456, 36);

            Place(installButton, 196, 276, 88, 28);
            installButton.Click += delegate { RunLocked(RunInstall); };

            uninstallButton.Text = "Uninstall";
            Place(uninstallButton, 290, 276, 88, 28);
            uninstallButton.Click += delegate { RunLocked(RunUninstall); };

            closeButton.Text = "Close";
            Place(closeButton, 384, 276, 84, 28);
            closeButton.Click += delegate { Close(); };

            Controls.AddRange(new Control[]
            {
                title, description, folder, signInBox, startNowBox, statusLabel,
                installButton, uninstallButton, closeButton,
            });

            AcceptButton = installButton;
            CancelButton = closeButton;
            ShowState(installer.IsInstalled ? "Already installed. Install again to update it." : string.Empty);
        }

        /// <summary>Positions a control given in 96-DPI units, scaled to the screen's DPI.</summary>
        private void Place(Control control, int x, int y, int width, int height)
        {
            control.SetBounds(Scale(x), Scale(y), Scale(width), Scale(height));
        }

        private int Scale(int value)
        {
            return (int)Math.Round(value * DeviceDpi / 96.0);
        }

        private void ShowState(string status)
        {
            bool installed = installer.IsInstalled;
            installButton.Text = installed ? "Update" : "Install";
            uninstallButton.Enabled = installed;
            statusLabel.Text = status;
        }

        /// <summary>
        /// Runs one action with the buttons off, and throws away clicks made meanwhile, so a
        /// double-click on Install does not run a second install on top of the first.
        /// </summary>
        private void RunLocked(Action action)
        {
            installButton.Enabled = false;
            uninstallButton.Enabled = false;
            statusLabel.Text = "Working...";
            statusLabel.Refresh();
            try
            {
                action();
            }
            finally
            {
                Application.DoEvents();
                installButton.Enabled = true;
                uninstallButton.Enabled = installer.IsInstalled;
            }
        }

        private void RunInstall()
        {
            try
            {
                installer.Install(signInBox.Checked, startNowBox.Checked);
                ShowState("Installed." + (startNowBox.Checked ? " DesktopBadge is running; look for it in the tray." : string.Empty));
            }
            catch (Exception ex)
            {
                ShowState("Install failed: " + ex.Message);
            }
        }

        private void RunUninstall()
        {
            try
            {
                installer.Uninstall();
                ShowState("Removed.");
            }
            catch (Exception ex)
            {
                ShowState("Uninstall failed: " + ex.Message);
            }
        }
    }
}
