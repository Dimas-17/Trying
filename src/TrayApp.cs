using System;
using System.Drawing;
using System.Media;
using System.Windows.Forms;

namespace DrinkReminder
{
    // Wires everything together: the tray icon and menu, the timer, the card and the shortcut.
    class TrayApp : ApplicationContext
    {
        // Away from the keyboard this long and a reminder waits until you're back.
        static readonly TimeSpan AwayAfter = TimeSpan.FromMinutes(5);

        readonly Settings settings = new Settings();
        readonly DailyLog log;
        readonly ReminderSchedule schedule;
        readonly NotifyIcon tray;
        readonly Timer timer;
        readonly HotKey hotKey;
        readonly ToolStripMenuItem statusItem, drankItem, undoItem, pauseItem, pauseUntilStartItem, resumeItem;
        Icon currentIcon;
        string currentIconKey;
        ReminderCard card;
        SettingsForm settingsForm;
        bool warnedAboutSaving;

        public TrayApp()
        {
            DateTime now = DateTime.Now;
            log = new DailyLog(now);
            SettingsStore.Load(settings, log, now);
            schedule = new ReminderSchedule(settings, now);
            Startup.RefreshPathIfEnabled();

            hotKey = new HotKey();
            hotKey.Pressed += delegate { LogGlass(true); };

            ContextMenuStrip menu = new ContextMenuStrip();
            statusItem = new ToolStripMenuItem { Enabled = false };
            drankItem = new ToolStripMenuItem("I drank a glass", null, delegate { LogGlass(false); });
            if (hotKey.IsRegistered) drankItem.ShortcutKeyDisplayString = HotKey.Label;
            undoItem = new ToolStripMenuItem("Undo last glass", null, delegate { UndoGlass(); });
            pauseItem = new ToolStripMenuItem("Pause reminders");
            pauseItem.DropDownItems.Add("For 1 hour", null, delegate { PauseFor(TimeSpan.FromHours(1)); });
            pauseItem.DropDownItems.Add("For 2 hours", null, delegate { PauseFor(TimeSpan.FromHours(2)); });
            pauseUntilStartItem = new ToolStripMenuItem("", null, delegate { schedule.PauseUntilNextStart(DateTime.Now); UpdateUi(); });
            pauseItem.DropDownItems.Add(pauseUntilStartItem);
            resumeItem = new ToolStripMenuItem("Resume reminders", null, delegate { schedule.Resume(DateTime.Now); UpdateUi(); });

            menu.Items.Add(statusItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(drankItem);
            menu.Items.Add(undoItem);
            menu.Items.Add("Remind me now", null, delegate { ShowCard(); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(pauseItem);
            menu.Items.Add(resumeItem);
            menu.Items.Add("Settings...", null, delegate { OpenSettings(); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Exit", null, delegate { ExitThread(); });
            menu.Opening += delegate { UpdateUi(); };

            tray = new NotifyIcon { ContextMenuStrip = menu, Visible = true };
            tray.MouseClick += delegate (object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left) ShowCard();
            };

            timer = new Timer { Interval = 15000 };
            timer.Tick += delegate { OnTick(); };
            timer.Start();

            UpdateUi();
            string shortcut = hotKey.IsRegistered ? " Press " + HotKey.Label + " any time to log a glass." : "";
            tray.ShowBalloonTip(5000, "Drink Reminder is running",
                "Reminders every " + settings.IntervalMinutes + " minutes." + shortcut, ToolTipIcon.None);
        }

        void OnTick()
        {
            DateTime now = DateTime.Now;
            RollDayIfNeeded(now);

            // Hold a due reminder while you're away, presenting, or in a full-screen app.
            // It shows on the first tick after that ends.
            if (schedule.Tick(now) && NativeMethods.IdleTime() < AwayAfter && !NativeMethods.UserIsBusy())
            {
                ShowCard();
            }
            UpdateUi();
        }

        void ShowCard()
        {
            schedule.Restart(DateTime.Now);
            CloseCard();
            card = new ReminderCard(log.Glasses, settings.DailyGoal, Theme.Current());
            card.Drank += delegate { LogGlass(false); };
            card.Snoozed += delegate { schedule.Snooze(DateTime.Now, ReminderCard.SnoozeMinutes); UpdateUi(); };
            card.Show();
            if (settings.PlaySound) SystemSounds.Asterisk.Play();
            UpdateUi();
        }

        void CloseCard()
        {
            if (card != null && !card.IsDisposed) card.Close();
            card = null;
        }

        void RollDayIfNeeded(DateTime now)
        {
            if (log.RollOver(now)) Save();
        }

        void LogGlass(bool confirm)
        {
            DateTime now = DateTime.Now;
            CloseCard();   // its count is out of date, and its button would log the same glass again
            log.AddGlass(now);
            schedule.Restart(now);
            Save();
            UpdateUi();

            if (log.Glasses == settings.DailyGoal)
            {
                tray.ShowBalloonTip(5000, "Goal reached",
                    "That's " + settings.DailyGoal + " glasses today. Well done.", ToolTipIcon.None);
            }
            else if (confirm)
            {
                // The shortcut has no other visible feedback, so confirm it here.
                tray.ShowBalloonTip(2500, "Glass logged",
                    log.Glasses + " of " + settings.DailyGoal + " today. Undo it from the tray menu.", ToolTipIcon.None);
            }
        }

        void UndoGlass()
        {
            if (log.UndoGlass(DateTime.Now)) Save();
            UpdateUi();
        }

        void PauseFor(TimeSpan span)
        {
            schedule.PauseFor(DateTime.Now, span);
            UpdateUi();
        }

        void OpenSettings()
        {
            // The tray menu keeps working while the dialog is open, so don't open a second one.
            if (settingsForm != null)
            {
                settingsForm.Activate();
                return;
            }
            DialogResult result;
            using (settingsForm = new SettingsForm(settings))
            {
                result = settingsForm.ShowDialog();
            }
            settingsForm = null;
            if (result != DialogResult.OK) return;
            Save();
            schedule.Restart(DateTime.Now);
            UpdateUi();
        }

        void Save()
        {
            if (SettingsStore.Save(settings, log) || warnedAboutSaving) return;
            warnedAboutSaving = true;
            tray.ShowBalloonTip(8000, "Couldn't save your progress",
                "Windows blocked writing to " + SettingsStore.FilePath +
                ". Reminders still work, but your count resets if you restart.", ToolTipIcon.Warning);
        }

        void UpdateUi()
        {
            DateTime now = DateTime.Now;
            RollDayIfNeeded(now);
            bool paused = schedule.IsPaused(now);
            string progress = log.Glasses + " of " + settings.DailyGoal + " glasses today";
            string state = schedule.Describe(now);

            statusItem.Text = progress + " · " + state;
            undoItem.Enabled = log.Glasses > 0;
            pauseUntilStartItem.Text = "Until " + ReminderSchedule.FormatTime(now, settings.NextActiveStart(now));
            pauseItem.Visible = !paused;
            resumeItem.Visible = paused;

            // Tooltips are limited to 63 characters.
            string tip = progress + "\n" + state;
            tray.Text = tip.Length > 63 ? tip.Substring(0, 63) : tip;
            SetIcon(paused, settings.DailyGoal == 0 ? 0 : (double)log.Glasses / settings.DailyGoal);
        }

        // The tray drop fills up as you drink, and turns grey while paused.
        void SetIcon(bool paused, double fill)
        {
            int size = SystemInformation.SmallIconSize.Width;
            double steps = Math.Round(Math.Min(1, fill) * 8) / 8;   // redraw only when it visibly changes
            string key = paused + "|" + steps + "|" + size;
            if (key == currentIconKey) return;

            Icon next = DropArt.MakeIcon(size, paused ? Theme.IconPaused : Theme.IconBlue, steps);
            tray.Icon = next;
            if (currentIcon != null) currentIcon.Dispose();
            currentIcon = next;
            currentIconKey = key;
        }

        protected override void ExitThreadCore()
        {
            timer.Stop();
            CloseCard();
            if (settingsForm != null) settingsForm.Close();
            tray.Visible = false;
            base.ExitThreadCore();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                timer.Dispose();
                hotKey.Dispose();
                tray.Dispose();
                if (currentIcon != null) currentIcon.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
