using System;
using System.Runtime.InteropServices;

namespace DrinkReminder
{
    // Windows API calls that WinForms doesn't expose.
    static class NativeMethods
    {
        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool DestroyIcon(IntPtr handle);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint modifiers, uint virtualKey);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        public const int WM_HOTKEY = 0x0312;
        public const uint MOD_ALT = 0x1, MOD_CONTROL = 0x2, MOD_NOREPEAT = 0x4000;

        [StructLayout(LayoutKind.Sequential)]
        struct LASTINPUTINFO
        {
            public uint cbSize;
            public uint dwTime;
        }

        [DllImport("user32.dll")]
        static extern bool GetLastInputInfo(ref LASTINPUTINFO info);

        // How long since the last keyboard or mouse input.
        public static TimeSpan IdleTime()
        {
            LASTINPUTINFO info = new LASTINPUTINFO();
            info.cbSize = (uint)Marshal.SizeOf(typeof(LASTINPUTINFO));
            if (!GetLastInputInfo(ref info)) return TimeSpan.Zero;
            uint idleMs = unchecked((uint)Environment.TickCount - info.dwTime);
            return TimeSpan.FromMilliseconds(idleMs);
        }

        [DllImport("shell32.dll")]
        static extern int SHQueryUserNotificationState(out int state);

        const int QUNS_NOT_PRESENT = 1;               // screen locked or screensaver
        const int QUNS_BUSY = 2;                      // a full-screen app is running
        const int QUNS_RUNNING_D3D_FULL_SCREEN = 3;   // full-screen game
        const int QUNS_PRESENTATION_MODE = 4;
        const int QUNS_QUIET_TIME = 6;                // first hour after a new Windows setup

        // True when Windows says this is a bad moment for a pop-up.
        public static bool UserIsBusy()
        {
            int state;
            try
            {
                if (SHQueryUserNotificationState(out state) != 0) return false;
            }
            catch (EntryPointNotFoundException) { return false; }
            catch (DllNotFoundException) { return false; }

            return state == QUNS_NOT_PRESENT || state == QUNS_BUSY || state == QUNS_RUNNING_D3D_FULL_SCREEN
                || state == QUNS_PRESENTATION_MODE || state == QUNS_QUIET_TIME;
        }
    }
}
