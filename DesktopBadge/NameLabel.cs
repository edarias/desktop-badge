using System;
using System.Drawing;
using System.Windows.Forms;

namespace WorkStationSupport.DesktopBadge
{
    internal enum LabelCorner
    {
        TopLeft,
        TopCenter,
        TopRight,
        BottomLeft,
        BottomRight,
    }

    /// <summary>
    /// The small always-on-top label with the desktop name. Click-through, never takes focus,
    /// not in the taskbar or Alt+Tab.
    /// </summary>
    internal sealed class NameLabel : Form
    {
        private const int ExTopMost = 0x00000008;
        private const int ExTransparent = 0x00000020;
        private const int ExToolWindow = 0x00000080;
        private const int ExLayered = 0x00080000;
        private const int ExNoActivate = 0x08000000;

        private static readonly Color Background = Color.FromArgb(32, 32, 32);

        private readonly Font labelFont = new Font("Segoe UI Semibold", 11f);
        private string caption = string.Empty;
        private Color accent = Color.Gray;
        private LabelCorner corner = LabelCorner.BottomRight;

        public NameLabel()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            TopMost = true;
            Opacity = 0.88;
            DoubleBuffered = true;
            BackColor = Background;
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= ExTopMost | ExTransparent | ExToolWindow | ExLayered | ExNoActivate;
                return cp;
            }
        }

        public void SetCorner(LabelCorner value)
        {
            corner = value;
            Place();
        }

        public void SetDesktop(DesktopInfo info)
        {
            caption = info.Caption;
            accent = BadgeIcon.ColorFor(info.Number);
            Size = Measure(caption, labelFont, DeviceDpi);
            Place();
            Invalidate();
        }

        /// <summary>Moves the label to its corner of the primary screen's working area.</summary>
        public void Place()
        {
            Screen? screen = Screen.PrimaryScreen;
            if (screen == null)
            {
                return;
            }

            Rectangle area = screen.WorkingArea;
            int margin = Scale(12, DeviceDpi);
            int x;
            switch (corner)
            {
                case LabelCorner.TopLeft:
                case LabelCorner.BottomLeft:
                    x = area.Left + margin;
                    break;
                case LabelCorner.TopCenter:
                    x = area.Left + (area.Width - Width) / 2;
                    break;
                default:
                    x = area.Right - Width - margin;
                    break;
            }

            bool top = corner == LabelCorner.TopLeft || corner == LabelCorner.TopCenter || corner == LabelCorner.TopRight;
            int y = top ? area.Top + margin : area.Bottom - Height - margin;
            Location = new Point(x, y);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Draw(e.Graphics, ClientRectangle, caption, accent, labelFont, DeviceDpi);
        }

        public static Size Measure(string text, Font font, int dpi)
        {
            Size textSize = TextRenderer.MeasureText(text, font, Size.Empty, TextFlags);
            int width = Scale(AccentWidth, dpi) + Scale(PadX, dpi) * 2 + textSize.Width;
            int height = textSize.Height + Scale(PadY, dpi) * 2;
            return new Size(width, height);
        }

        public static void Draw(Graphics g, Rectangle bounds, string text, Color accentColor, Font font, int dpi)
        {
            using (var back = new SolidBrush(Background))
            using (var bar = new SolidBrush(accentColor))
            {
                g.FillRectangle(back, bounds);
                g.FillRectangle(bar, bounds.Left, bounds.Top, Scale(AccentWidth, dpi), bounds.Height);
            }

            var textBox = new Rectangle(
                bounds.Left + Scale(AccentWidth, dpi) + Scale(PadX, dpi),
                bounds.Top,
                bounds.Width - Scale(AccentWidth, dpi) - Scale(PadX, dpi) * 2,
                bounds.Height);
            TextRenderer.DrawText(g, text, font, textBox, Color.White, Background,
                TextFlags | TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
        }

        private const int AccentWidth = 6;
        private const int PadX = 10;
        private const int PadY = 5;
        private const TextFormatFlags TextFlags =
            TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;

        private static int Scale(int value, int dpi)
        {
            return (int)Math.Round(value * dpi / 96.0);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                labelFont.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
