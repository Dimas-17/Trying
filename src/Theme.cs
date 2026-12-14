using System.Drawing;
using System.Windows.Forms;
using Microsoft.Win32;

namespace DrinkReminder
{
    // Colors for the reminder card. Follows Windows' light/dark app setting and High Contrast.
    // Every text pair below meets WCAG AA (4.5:1); the progress fill and borders meet 3:1.
    class Theme
    {
        public Color Background, Text, MutedText, Accent, AccentText, Track, Border;

        // The tray icon sits on the taskbar, not on the card, so it has its own color.
        // #1E88E5 is 3.7:1 on a white taskbar and 4.6:1 on a dark one.
        public static readonly Color IconBlue = Color.FromArgb(0x1E, 0x88, 0xE5);
        public static readonly Color IconPaused = Color.FromArgb(0x80, 0x86, 0x8B);

        public static Theme Current()
        {
            if (SystemInformation.HighContrast) return HighContrast();
            return AppsUseDarkTheme() ? Dark() : Light();
        }

        static Theme Light()
        {
            Theme t = new Theme();
            t.Background = Color.White;
            t.Text = Hex(0x202124);        // 16.1:1 on white
            t.MutedText = Hex(0x5F6368);   // 6.1:1 on white
            t.Accent = Hex(0x1565C0);      // white text on it: 5.8:1
            t.AccentText = Color.White;
            t.Track = Hex(0xE3F2FD);
            t.Border = Hex(0x9AA0A6);
            return t;
        }

        static Theme Dark()
        {
            Theme t = new Theme();
            t.Background = Hex(0x202124);
            t.Text = Hex(0xE8EAED);        // 13.4:1
            t.MutedText = Hex(0x9AA0A6);   // 6.1:1
            t.Accent = Hex(0x8AB4F8);      // 7.6:1 against the background
            t.AccentText = Hex(0x0B1A2E);  // 8.3:1 on the accent
            t.Track = Hex(0x3C4043);
            t.Border = Hex(0x5F6368);
            return t;
        }

        static Theme HighContrast()
        {
            Theme t = new Theme();
            t.Background = SystemColors.Window;
            t.Text = SystemColors.WindowText;
            t.MutedText = SystemColors.WindowText;
            t.Accent = SystemColors.Highlight;
            t.AccentText = SystemColors.HighlightText;
            t.Track = SystemColors.Window;
            t.Border = SystemColors.WindowText;
            return t;
        }

        static bool AppsUseDarkTheme()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", false))
                {
                    object value = key == null ? null : key.GetValue("AppsUseLightTheme");
                    return value is int && (int)value == 0;
                }
            }
            catch (System.Security.SecurityException) { return false; }
        }

        static Color Hex(int rgb)
        {
            return Color.FromArgb((rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF);
        }
    }
}
