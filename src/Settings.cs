using System;
using System.Collections.Generic;
using System.Globalization;

namespace DrinkReminder
{
    // The user's preferences. Parsing is kept here so it can be tested without touching disk.
    class Settings
    {
        public const int MinInterval = 5, MaxInterval = 600;
        public const int MinGoal = 1, MaxGoal = 30;

        public int IntervalMinutes = 45;
        public int DailyGoal = 8;
        public int StartHour = 8;   // 0-23
        public int EndHour = 22;    // 0-23; equal to StartHour means all day
        public bool PlaySound = true;

        // Same start and end hour means reminders all day.
        public bool IsActiveHour(DateTime t)
        {
            int h = t.Hour;
            if (StartHour == EndHour) return true;
            if (StartHour < EndHour) return h >= StartHour && h < EndHour;
            return h >= StartHour || h < EndHour;   // window wraps past midnight
        }

        // The next moment (strictly after now) when the active window opens.
        public DateTime NextActiveStart(DateTime now)
        {
            DateTime candidate = now.Date.AddHours(StartHour);
            if (candidate <= now) candidate = candidate.AddDays(1);
            return candidate;
        }

        public void ReadFrom(IDictionary<string, string> values)
        {
            IntervalMinutes = ReadInt(values, "IntervalMinutes", MinInterval, MaxInterval, IntervalMinutes);
            DailyGoal = ReadInt(values, "DailyGoal", MinGoal, MaxGoal, DailyGoal);
            StartHour = ReadInt(values, "StartHour", 0, 23, StartHour);
            // Version 1 stored midnight as 24; it's 0 now.
            EndHour = ReadInt(values, "EndHour", 0, 24, EndHour) % 24;
            string sound;
            if (values.TryGetValue("PlaySound", out sound)) PlaySound = sound == "1";
        }

        public void WriteTo(IDictionary<string, string> values)
        {
            values["IntervalMinutes"] = IntervalMinutes.ToString(CultureInfo.InvariantCulture);
            values["DailyGoal"] = DailyGoal.ToString(CultureInfo.InvariantCulture);
            values["StartHour"] = StartHour.ToString(CultureInfo.InvariantCulture);
            values["EndHour"] = EndHour.ToString(CultureInfo.InvariantCulture);
            values["PlaySound"] = PlaySound ? "1" : "0";
        }

        internal static int ReadInt(IDictionary<string, string> values, string key, int min, int max, int fallback)
        {
            string raw;
            int n;
            if (!values.TryGetValue(key, out raw)) return fallback;
            if (!int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) return fallback;
            return Math.Max(min, Math.Min(max, n));
        }
    }
}
