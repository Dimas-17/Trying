using System;
using System.Collections.Generic;
using System.Globalization;

namespace DrinkReminder
{
    // How many glasses were logged today. Starts over when the date changes.
    class DailyLog
    {
        const string DateFormat = "yyyy-MM-dd";

        public int Glasses { get; private set; }
        public DateTime Date { get; private set; }

        public DailyLog(DateTime today)
        {
            Date = today.Date;
        }

        // Returns true when a new day started and the count was cleared.
        public bool RollOver(DateTime now)
        {
            if (now.Date == Date) return false;
            Date = now.Date;
            Glasses = 0;
            return true;
        }

        public void AddGlass(DateTime now)
        {
            RollOver(now);
            Glasses++;
        }

        public bool UndoGlass(DateTime now)
        {
            RollOver(now);
            if (Glasses == 0) return false;
            Glasses--;
            return true;
        }

        public void ReadFrom(IDictionary<string, string> values, DateTime now)
        {
            string rawDate;
            DateTime saved;
            if (values.TryGetValue("CountDate", out rawDate) &&
                DateTime.TryParseExact(rawDate, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out saved) &&
                saved.Date == now.Date)
            {
                Date = saved.Date;
                Glasses = Settings.ReadInt(values, "GlassesToday", 0, 999, 0);
            }
            else
            {
                Date = now.Date;
                Glasses = 0;
            }
        }

        public void WriteTo(IDictionary<string, string> values)
        {
            values["GlassesToday"] = Glasses.ToString(CultureInfo.InvariantCulture);
            values["CountDate"] = Date.ToString(DateFormat, CultureInfo.InvariantCulture);
        }
    }
}
