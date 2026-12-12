using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace WorkStationSupport.DesktopBadge
{
    /// <summary>
    /// User choices, kept in DesktopBadge.settings.json beside the exe.
    /// </summary>
    internal sealed class BadgeSettings
    {
        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            WriteIndented = true,
            Converters = { new JsonStringEnumConverter() },
        };

        public bool ShowLabel { get; set; } = true;

        public LabelCorner Corner { get; set; } = LabelCorner.BottomRight;

        /// <summary>Ctrl+Alt+Win+1..9 jump to that desktop.</summary>
        public bool Hotkeys { get; set; } = true;

        private static string FilePath
        {
            get { return Path.Combine(AppContext.BaseDirectory, "DesktopBadge.settings.json"); }
        }

        public static BadgeSettings Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    BadgeSettings? loaded = JsonSerializer.Deserialize<BadgeSettings>(File.ReadAllText(FilePath), Options);
                    if (loaded != null)
                    {
                        return loaded;
                    }
                }
            }
            catch (Exception)
            {
                // A damaged settings file must not stop the badge; fall back to defaults.
            }

            return new BadgeSettings();
        }

        public void Save()
        {
            try
            {
                File.WriteAllText(FilePath, JsonSerializer.Serialize(this, Options));
            }
            catch (Exception)
            {
                // Not being able to save a preference is not worth an error dialog.
            }
        }
    }
}
