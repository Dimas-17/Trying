using System;
using System.Collections.Generic;
using System.IO;

namespace DrinkReminder
{
    // Reads and writes %APPDATA%\DrinkReminder\settings.ini (simple key=value lines).
    static class SettingsStore
    {
        static string Folder
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DrinkReminder"); }
        }

        public static string FilePath
        {
            get { return Path.Combine(Folder, "settings.ini"); }
        }

        public static Dictionary<string, string> ParseLines(IEnumerable<string> lines)
        {
            Dictionary<string, string> values = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string line in lines)
            {
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                values[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim();
            }
            return values;
        }

        // A missing or unreadable file gives the defaults.
        public static void Load(Settings settings, DailyLog log, DateTime now)
        {
            Dictionary<string, string> values;
            try
            {
                values = File.Exists(FilePath)
                    ? ParseLines(File.ReadAllLines(FilePath))
                    : new Dictionary<string, string>();
            }
            catch (IOException) { values = new Dictionary<string, string>(); }
            catch (UnauthorizedAccessException) { values = new Dictionary<string, string>(); }

            settings.ReadFrom(values);
            log.ReadFrom(values, now);
        }

        // Writes to a temporary file first so a crash mid-write can't corrupt the saved file.
        // Returns false if the file couldn't be written.
        public static bool Save(Settings settings, DailyLog log)
        {
            Dictionary<string, string> values = new Dictionary<string, string>(StringComparer.Ordinal);
            settings.WriteTo(values);
            log.WriteTo(values);

            List<string> lines = new List<string>();
            foreach (KeyValuePair<string, string> pair in values) lines.Add(pair.Key + "=" + pair.Value);

            try
            {
                Directory.CreateDirectory(Folder);
                string temp = FilePath + ".tmp";
                File.WriteAllLines(temp, lines);
                if (File.Exists(FilePath)) File.Replace(temp, FilePath, null);
                else File.Move(temp, FilePath);
                return true;
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }
    }
}
