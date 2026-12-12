using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;

namespace WorkStationSupport.DesktopBadge
{
    /// <summary>
    /// A tray icon drawn at run time: the desktop number on a rounded square in that desktop's color.
    /// Owns the native icon handle; dispose it when the icon is replaced.
    /// </summary>
    internal sealed class BadgeIcon : IDisposable
    {
        private static readonly Color[] Palette =
        {
            Color.FromArgb(0, 120, 212),   // 1 blue
            Color.FromArgb(16, 137, 62),   // 2 green
            Color.FromArgb(202, 80, 16),   // 3 orange
            Color.FromArgb(135, 100, 184), // 4 purple
            Color.FromArgb(0, 130, 135),   // 5 teal
            Color.FromArgb(196, 43, 28),   // 6 red
            Color.FromArgb(194, 57, 179),  // 7 magenta
            Color.FromArgb(86, 100, 120),  // 8 slate
        };

        private IntPtr handle;

        public BadgeIcon(int number, Size size)
        {
            using (Bitmap bitmap = Draw(number, size))
            {
                handle = bitmap.GetHicon();
            }

            Icon = Icon.FromHandle(handle);
        }

        public Icon Icon { get; }

        public static Color ColorFor(int number)
        {
            return Palette[(Math.Max(number, 1) - 1) % Palette.Length];
        }

        public static Bitmap Draw(int number, Size size)
        {
            var bitmap = new Bitmap(size.Width, size.Height);
            using (Graphics g = Graphics.FromImage(bitmap))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.Clear(Color.Transparent);

                var box = new RectangleF(0.5f, 0.5f, size.Width - 1f, size.Height - 1f);
                using (GraphicsPath path = RoundedRectangle(box, size.Height * 0.22f))
                using (var fill = new SolidBrush(ColorFor(number)))
                {
                    g.FillPath(fill, path);
                }

                string text = number.ToString();
                float fontPixels = size.Height * (text.Length > 1 ? 0.58f : 0.78f);
                using (var font = new Font("Segoe UI", fontPixels, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var format = new StringFormat(StringFormat.GenericTypographic))
                {
                    format.Alignment = StringAlignment.Center;
                    format.LineAlignment = StringAlignment.Center;
                    var textBox = new RectangleF(0, 0, size.Width, size.Height);
                    g.DrawString(text, font, Brushes.White, textBox, format);
                }
            }

            return bitmap;
        }

        private static GraphicsPath RoundedRectangle(RectangleF box, float radius)
        {
            float d = radius * 2;
            var path = new GraphicsPath();
            path.AddArc(box.Left, box.Top, d, d, 180, 90);
            path.AddArc(box.Right - d, box.Top, d, d, 270, 90);
            path.AddArc(box.Right - d, box.Bottom - d, d, d, 0, 90);
            path.AddArc(box.Left, box.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public void Dispose()
        {
            Icon.Dispose();
            if (handle != IntPtr.Zero)
            {
                DestroyIcon(handle);
                handle = IntPtr.Zero;
            }
        }

        [DllImport("user32.dll")]
        private static extern bool DestroyIcon(IntPtr icon);
    }
}
