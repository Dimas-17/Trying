using System;

namespace DrinkReminder
{
    // Decides when the next reminder is due. Every method takes the current time
    // so the rules can be tested without waiting.
    class ReminderSchedule
    {
        readonly Settings settings;

        public DateTime NextReminder { get; private set; }
        public DateTime PausedUntil { get; private set; }

        public ReminderSchedule(Settings settings, DateTime now)
        {
            this.settings = settings;
            PausedUntil = DateTime.MinValue;
            Restart(now);
        }

        public bool IsPaused(DateTime now) { return now < PausedUntil; }

        // Counts a full interval from now. Used after a reminder, a logged glass, or a settings change.
        public void Restart(DateTime now)
        {
            NextReminder = now.AddMinutes(settings.IntervalMinutes);
        }

        public void Snooze(DateTime now, int minutes)
        {
            NextReminder = now.AddMinutes(minutes);
        }

        public void PauseFor(DateTime now, TimeSpan span)
        {
            PausedUntil = now + span;
        }

        public void PauseUntilNextStart(DateTime now)
        {
            PausedUntil = settings.NextActiveStart(now);
        }

        public void Resume(DateTime now)
        {
            PausedUntil = DateTime.MinValue;
            Restart(now);
        }

        // Called on every timer tick. Returns true when a reminder should show now.
        // While paused or outside active hours the clock keeps moving forward, so the
        // first reminder comes one full interval after reminders become possible again.
        public bool Tick(DateTime now)
        {
            if (IsPaused(now) || !settings.IsActiveHour(now))
            {
                if (NextReminder < now.AddMinutes(settings.IntervalMinutes)) Restart(now);
                return false;
            }
            return now >= NextReminder;
        }

        public string Describe(DateTime now)
        {
            if (IsPaused(now)) return "Paused until " + FormatTime(now, PausedUntil);
            if (!settings.IsActiveHour(now)) return "Off until " + FormatTime(now, settings.NextActiveStart(now));
            if (NextReminder <= now) return "Reminder waiting until you're free";
            return "Next reminder at " + FormatTime(now, NextReminder);
        }

        // "8:00 AM" today, "tomorrow 8:00 AM" otherwise, in the user's own time format.
        public static string FormatTime(DateTime now, DateTime t)
        {
            string time = t.ToString("t");
            return t.Date == now.Date ? time : "tomorrow " + time;
        }
    }
}
