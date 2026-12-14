using System;
using System.Collections.Generic;

namespace DrinkReminder.Tests
{
    // Plain console tests for the rules that don't need a screen.
    // Run with: tests\run-tests.bat (Windows) or tests/run-tests.sh (Mono).
    static class Tests
    {
        static int failures;

        static int Main()
        {
            ActiveHoursNormalWindow();
            ActiveHoursWrapPastMidnight();
            ActiveHoursSameStartAndEndMeansAllDay();
            NextActiveStartIsLaterToday_BeforeStart();
            NextActiveStartIsTomorrow_AfterStart();
            ReminderDueAfterInterval();
            NoReminderWhilePausedAndFullIntervalAfter();
            NoReminderOutsideActiveHoursAndFullIntervalAfterOpening();
            SnoozeMovesNextReminder();
            ResumeClearsPause();
            DescribeSaysTomorrow();
            LogStartsOverOnNewDay();
            UndoNeverGoesNegative();
            SavedCountFromAnotherDayIsIgnored();
            SettingsRoundTrip();
            SettingsClampBadValues();
            ParseLinesSkipsJunk();
            OldMidnightEndHourStillMeansMidnight();
            DescribeHeldReminder();

            Console.WriteLine(failures == 0 ? "All tests passed." : failures + " test(s) failed.");
            return failures == 0 ? 0 : 1;
        }

        static readonly DateTime Day = new DateTime(2026, 3, 10);

        static void Check(bool ok, string name)
        {
            if (!ok) { failures++; Console.WriteLine("FAIL: " + name); }
        }

        static Settings Defaults() { return new Settings(); }   // 45 min, 8:00-22:00

        static void ActiveHoursNormalWindow()
        {
            Settings s = Defaults();
            Check(!s.IsActiveHour(Day.AddHours(7.99)), "7:59 is outside 8-22");
            Check(s.IsActiveHour(Day.AddHours(8)), "8:00 is inside 8-22");
            Check(s.IsActiveHour(Day.AddHours(21.99)), "21:59 is inside 8-22");
            Check(!s.IsActiveHour(Day.AddHours(22)), "22:00 is outside 8-22");
        }

        static void ActiveHoursWrapPastMidnight()
        {
            Settings s = Defaults();
            s.StartHour = 20; s.EndHour = 4;
            Check(s.IsActiveHour(Day.AddHours(23)), "23:00 inside 20-4");
            Check(s.IsActiveHour(Day.AddHours(2)), "2:00 inside 20-4");
            Check(!s.IsActiveHour(Day.AddHours(12)), "12:00 outside 20-4");
        }

        static void ActiveHoursSameStartAndEndMeansAllDay()
        {
            Settings s = Defaults();
            s.StartHour = 9; s.EndHour = 9;
            Check(s.IsActiveHour(Day.AddHours(3)), "all day includes 3:00");
        }

        static void NextActiveStartIsLaterToday_BeforeStart()
        {
            Check(Defaults().NextActiveStart(Day.AddHours(2)) == Day.AddHours(8), "2am pause ends 8am same day");
        }

        static void NextActiveStartIsTomorrow_AfterStart()
        {
            Check(Defaults().NextActiveStart(Day.AddHours(15)) == Day.AddDays(1).AddHours(8), "3pm pause ends 8am tomorrow");
        }

        static void ReminderDueAfterInterval()
        {
            DateTime t = Day.AddHours(10);
            ReminderSchedule r = new ReminderSchedule(Defaults(), t);
            Check(!r.Tick(t.AddMinutes(44)), "not due at 44 min");
            Check(r.Tick(t.AddMinutes(45)), "due at 45 min");
        }

        static void NoReminderWhilePausedAndFullIntervalAfter()
        {
            DateTime t = Day.AddHours(10);
            ReminderSchedule r = new ReminderSchedule(Defaults(), t);
            r.PauseFor(t, TimeSpan.FromHours(2));
            for (int m = 0; m < 120; m++) Check(!r.Tick(t.AddMinutes(m)), "no reminder while paused (" + m + ")");
            DateTime end = t.AddHours(2);
            Check(!r.Tick(end.AddMinutes(1)), "not due right after the pause ends");
            Check(r.Tick(end.AddMinutes(45)), "due a full interval after the pause ends");
        }

        static void NoReminderOutsideActiveHoursAndFullIntervalAfterOpening()
        {
            DateTime night = Day.AddHours(6);
            ReminderSchedule r = new ReminderSchedule(Defaults(), night);
            for (int m = 0; m <= 120; m += 5) r.Tick(night.AddMinutes(m));   // 6:00 to 8:00
            Check(!r.Tick(Day.AddHours(8).AddMinutes(30)), "not due 30 min after opening");
            Check(r.Tick(Day.AddHours(8).AddMinutes(45)), "due 45 min after opening");
        }

        static void SnoozeMovesNextReminder()
        {
            DateTime t = Day.AddHours(10);
            ReminderSchedule r = new ReminderSchedule(Defaults(), t);
            r.Snooze(t, 10);
            Check(r.Tick(t.AddMinutes(10)), "due after 10 min snooze");
        }

        static void ResumeClearsPause()
        {
            DateTime t = Day.AddHours(10);
            ReminderSchedule r = new ReminderSchedule(Defaults(), t);
            r.PauseUntilNextStart(t);
            Check(r.IsPaused(t.AddHours(5)), "paused until tomorrow");
            r.Resume(t.AddMinutes(1));
            Check(!r.IsPaused(t.AddMinutes(2)), "resume clears the pause");
        }

        static void DescribeSaysTomorrow()
        {
            DateTime t = Day.AddHours(23);
            ReminderSchedule r = new ReminderSchedule(Defaults(), t);
            Check(r.Describe(t).StartsWith("Off until tomorrow"), "late evening says 'Off until tomorrow': " + r.Describe(t));
        }

        static void LogStartsOverOnNewDay()
        {
            DailyLog log = new DailyLog(Day.AddHours(9));
            log.AddGlass(Day.AddHours(9));
            log.AddGlass(Day.AddHours(10));
            Check(log.Glasses == 2, "two glasses logged");
            Check(log.RollOver(Day.AddDays(1).AddHours(0.1)), "rollover reported on a new day");
            Check(log.Glasses == 0, "count cleared on a new day");
        }

        static void UndoNeverGoesNegative()
        {
            DailyLog log = new DailyLog(Day);
            Check(!log.UndoGlass(Day.AddHours(9)), "undo with nothing logged does nothing");
            Check(log.Glasses == 0, "count stays at 0");
        }

        static void SavedCountFromAnotherDayIsIgnored()
        {
            Dictionary<string, string> values = new Dictionary<string, string>();
            values["GlassesToday"] = "5";
            values["CountDate"] = "2026-03-09";
            DailyLog log = new DailyLog(Day);
            log.ReadFrom(values, Day.AddHours(9));
            Check(log.Glasses == 0, "yesterday's count is not carried over");

            values["CountDate"] = "2026-03-10";
            log.ReadFrom(values, Day.AddHours(9));
            Check(log.Glasses == 5, "today's saved count is restored");
        }

        static void SettingsRoundTrip()
        {
            Settings a = Defaults();
            a.IntervalMinutes = 30; a.DailyGoal = 10; a.StartHour = 7; a.EndHour = 23; a.PlaySound = false;
            Dictionary<string, string> values = new Dictionary<string, string>();
            a.WriteTo(values);
            Settings b = Defaults();
            b.ReadFrom(values);
            Check(b.IntervalMinutes == 30 && b.DailyGoal == 10 && b.StartHour == 7 && b.EndHour == 23 && !b.PlaySound,
                "settings survive a save and load");
        }

        static void SettingsClampBadValues()
        {
            Dictionary<string, string> values = new Dictionary<string, string>();
            values["IntervalMinutes"] = "0";
            values["DailyGoal"] = "9999";
            values["StartHour"] = "abc";
            values["EndHour"] = "-5";
            Settings s = Defaults();
            s.ReadFrom(values);
            Check(s.IntervalMinutes == Settings.MinInterval, "interval clamped up to the minimum");
            Check(s.DailyGoal == Settings.MaxGoal, "goal clamped down to the maximum");
            Check(s.StartHour == 8, "unparseable hour keeps the default");
            Check(s.EndHour == 0, "negative end hour clamped to 0");
        }

        static void OldMidnightEndHourStillMeansMidnight()
        {
            Dictionary<string, string> values = new Dictionary<string, string>();
            values["StartHour"] = "0";
            values["EndHour"] = "24";
            Settings s = Defaults();
            s.ReadFrom(values);
            Check(s.EndHour == 0 && s.IsActiveHour(Day.AddHours(23.5)), "v1 'until 24' keeps 23:00-24:00 active");
        }

        static void DescribeHeldReminder()
        {
            DateTime t = Day.AddHours(10);
            ReminderSchedule r = new ReminderSchedule(Defaults(), t);
            DateTime later = t.AddMinutes(60);
            Check(r.Tick(later), "due after an hour");
            Check(r.Describe(later) == "Reminder waiting until you're free", "a held reminder doesn't show a past time");
        }

        static void ParseLinesSkipsJunk()
        {
            Dictionary<string, string> v = SettingsStore.ParseLines(new[] { "", "no equals", "=novalue", " DailyGoal = 6 ", "A=b=c" });
            Check(v.Count == 2 && v["DailyGoal"] == "6" && v["A"] == "b=c", "parser keeps only key=value lines");
        }
    }
}
