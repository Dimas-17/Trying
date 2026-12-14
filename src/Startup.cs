using System;
using System.Security;
using System.Windows.Forms;
using Microsoft.Win32;

namespace DrinkReminder
{
    // "Start when I sign in" uses the current user's Run key, so no admin rights are needed.
    static class Startup
    {
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string ValueName = "DrinkReminder";

        static string Command
        {
            get { return "\"" + Application.ExecutablePath + "\""; }
        }

        public static bool IsEnabled()
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKey, false))
            {
                return key != null && key.GetValue(ValueName) != null;
            }
        }

        public static void Set(bool enabled)
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKey))
            {
                if (enabled) key.SetValue(ValueName, Command);
                else key.DeleteValue(ValueName, false);
            }
        }

        // If the exe was moved after startup was turned on, point the entry at the new location.
        public static void RefreshPathIfEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKey, true))
                {
                    if (key == null) return;
                    string current = key.GetValue(ValueName) as string;
                    if (current != null && current != Command) key.SetValue(ValueName, Command);
                }
            }
            catch (SecurityException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
