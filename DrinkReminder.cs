// Drink Reminder: a small Windows tray app that reminds you to drink water.
// Build with build.bat (uses the C# compiler that ships with Windows).
// Kept to C# 5 syntax so the built-in .NET Framework compiler can build it.

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Media;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: System.Reflection.AssemblyTitle("Drink Reminder")]
[assembly: System.Reflection.AssemblyProduct("Drink Reminder")]
[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]

namespace DrinkReminder
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            bool isNew;
            using (Mutex mutex = new Mutex(true, "DrinkReminder_SingleInstance", out isNew))
            {
                if (!isNew)
                {
                    MessageBox.Show("Drink Reminder is already running. Look for the water drop in the system tray.",
                        "Drink Reminder", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new TrayApp());
            }
        }
    }

    // Settings and today's count, saved to %APPDATA%\DrinkReminder\settings.ini
    class Settings
    {
        public int IntervalMinutes = 45;
        public int DailyGoal = 8;
        public int StartHour = 8;
        public int EndHour = 22;
        public bool PlaySound = true;
        public int GlassesToday = 0;
        public string CountDate = DateTime.Today.ToString("yyyy-MM-dd");

        static string Dir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DrinkReminder"); }
        }
        static string FilePath { get { return Path.Combine(Dir, "settings.ini"); } }

        public static Settings Load()
        {
            Settings s = new Settings();
            try
            {
                if (!File.Exists(FilePath)) return s;
                foreach (string line in File.ReadAllLines(FilePath))
                {
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = line.Substring(0, eq).Trim();
                    string v = line.Substring(eq + 1).Trim();
                    int n;
                    bool isInt = int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out n);
                    switch (k)
                    {
                        case "IntervalMinutes": if (isInt && n >= 1 && n <= 600) s.IntervalMinutes = n; break;
                        case "DailyGoal": if (isInt && n >= 1 && n <= 50) s.DailyGoal = n; break;
                        case "StartHour": if (isInt && n >= 0 && n <= 23) s.StartHour = n; break;
                        case "EndHour": if (isInt && n >= 1 && n <= 24) s.EndHour = n; break;
                        case "PlaySound": s.PlaySound = v == "1" || v.ToLowerInvariant() == "true"; break;
                        case "GlassesToday": if (isInt && n >= 0) s.GlassesToday = n; break;
                        case "CountDate": s.CountDate = v; break;
                    }
                }
            }
            catch { }
            return s;
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Dir);
                File.WriteAllLines(FilePath, new string[] {
                    "IntervalMinutes=" + IntervalMinutes,
                    "DailyGoal=" + DailyGoal,
                    "StartHour=" + StartHour,
                    "EndHour=" + EndHour,
                    "PlaySound=" + (PlaySound ? "1" : "0"),
                    "GlassesToday=" + GlassesToday,
                    "CountDate=" + CountDate
                });
            }
            catch { }
        }

        // Starts a new count when the date changes.
        public void RollDay()
        {
            string today = DateTime.Today.ToString("yyyy-MM-dd");
            if (CountDate != today)
            {
                CountDate = today;
                GlassesToday = 0;
                Save();
            }
        }

        public bool IsActiveHour(DateTime t)
        {
            int h = t.Hour;
            if (StartHour == EndHour) return true;            // all day
            if (StartHour < EndHour) return h >= StartHour && h < EndHour;
            return h >= StartHour || h < EndHour;              // wraps past midnight
        }
    }

    static class Startup
    {
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string Name = "DrinkReminder";

        public static bool IsEnabled()
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKey, false))
            {
                return key != null && key.GetValue(Name) != null;
            }
        }

        public static void Set(bool enabled)
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKey, true))
            {
                if (key == null) return;
                if (enabled) key.SetValue(Name, "\"" + Application.ExecutablePath + "\"");
                else if (key.GetValue(Name) != null) key.DeleteValue(Name);
            }
        }
    }

    static class Art
    {
        public static readonly Color Blue = Color.FromArgb(30, 136, 229);
        public static readonly Color DarkBlue = Color.FromArgb(13, 71, 161);

        public static GraphicsPath DropPath(RectangleF r)
        {
            GraphicsPath p = new GraphicsPath();
            float cx = r.X + r.Width / 2f;
            float circleD = r.Width;
            float circleTop = r.Bottom - circleD;
            p.AddLine(cx, r.Y, r.X + r.Width * 0.06f, circleTop + circleD * 0.42f);
            p.AddArc(r.X, circleTop, circleD, circleD, 160, 220);
            p.CloseFigure();
            return p;
        }

        public static void DrawDrop(Graphics g, RectangleF r, Color fill)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath p = DropPath(r))
            using (SolidBrush b = new SolidBrush(fill))
            {
                g.FillPath(b, p);
            }
            using (SolidBrush shine = new SolidBrush(Color.FromArgb(150, Color.White)))
            {
                g.FillEllipse(shine, r.X + r.Width * 0.22f, r.Bottom - r.Width * 0.62f, r.Width * 0.2f, r.Width * 0.28f);
            }
        }

        public static Icon MakeIcon(bool paused)
        {
            using (Bitmap bmp = new Bitmap(32, 32))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.Transparent);
                    DrawDrop(g, new RectangleF(5, 1, 22, 30), paused ? Color.Gray : Blue);
                }
                IntPtr h = bmp.GetHicon();
                return (Icon)Icon.FromHandle(h).Clone();
            }
        }
    }

    // The tray icon, timer and menu.
    class TrayApp : ApplicationContext
    {
        Settings settings;
        NotifyIcon tray;
        System.Windows.Forms.Timer tick;
        DateTime nextReminder;
        DateTime pausedUntil = DateTime.MinValue;
        ReminderPopup popup;
        ToolStripMenuItem statusItem, pauseItem, resumeItem;
        Icon normalIcon, pausedIcon;

        public TrayApp()
        {
            settings = Settings.Load();
            settings.RollDay();
            normalIcon = Art.MakeIcon(false);
            pausedIcon = Art.MakeIcon(true);

            ContextMenuStrip menu = new ContextMenuStrip();
            statusItem = new ToolStripMenuItem("") { Enabled = false };
            menu.Items.Add(statusItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("I drank a glass", null, delegate { LogDrink(); });
            menu.Items.Add("Remind me now", null, delegate { ShowReminder(); });
            pauseItem = new ToolStripMenuItem("Pause");
            pauseItem.DropDownItems.Add("For 1 hour", null, delegate { Pause(TimeSpan.FromHours(1)); });
            pauseItem.DropDownItems.Add("For 2 hours", null, delegate { Pause(TimeSpan.FromHours(2)); });
            pauseItem.DropDownItems.Add("Until tomorrow", null, delegate { Pause(DateTime.Today.AddDays(1).AddHours(settings.StartHour) - DateTime.Now); });
            menu.Items.Add(pauseItem);
            resumeItem = new ToolStripMenuItem("Resume reminders", null, delegate { Resume(); });
            menu.Items.Add(resumeItem);
            menu.Items.Add("Reset today's count", null, delegate { settings.GlassesToday = 0; settings.Save(); UpdateUi(); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Settings...", null, delegate { OpenSettings(); });
            menu.Items.Add("Exit", null, delegate { ExitApp(); });
            menu.Opening += delegate { UpdateUi(); };

            tray = new NotifyIcon();
            tray.Icon = normalIcon;
            tray.ContextMenuStrip = menu;
            tray.Visible = true;
            tray.MouseClick += delegate (object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left) ShowReminder();
            };

            ScheduleNext();
            tick = new System.Windows.Forms.Timer();
            tick.Interval = 15000;
            tick.Tick += delegate { OnTick(); };
            tick.Start();

            UpdateUi();
            tray.ShowBalloonTip(4000, "Drink Reminder is running",
                "I'll remind you every " + settings.IntervalMinutes + " minutes. Right-click the drop for options.",
                ToolTipIcon.Info);
        }

        bool IsPaused { get { return DateTime.Now < pausedUntil; } }

        void ScheduleNext()
        {
            nextReminder = DateTime.Now.AddMinutes(settings.IntervalMinutes);
        }

        void OnTick()
        {
            settings.RollDay();
            DateTime now = DateTime.Now;
            if (IsPaused || !settings.IsActiveHour(now))
            {
                if (now >= nextReminder) ScheduleNext();
            }
            else if (now >= nextReminder)
            {
                ShowReminder();
            }
            UpdateUi();
        }

        void ShowReminder()
        {
            ScheduleNext();
            if (popup != null && !popup.IsDisposed)
            {
                popup.Activate();
                return;
            }
            popup = new ReminderPopup(settings.GlassesToday, settings.DailyGoal);
            popup.Drank += delegate { LogDrink(); };
            popup.Snoozed += delegate (int minutes) { nextReminder = DateTime.Now.AddMinutes(minutes); UpdateUi(); };
            popup.Show();
            if (settings.PlaySound) SystemSounds.Asterisk.Play();
        }

        void LogDrink()
        {
            settings.RollDay();
            settings.GlassesToday++;
            settings.Save();
            ScheduleNext();
            UpdateUi();
            if (settings.GlassesToday == settings.DailyGoal)
            {
                tray.ShowBalloonTip(5000, "Goal reached!",
                    "You drank " + settings.DailyGoal + " glasses today. Nice work.", ToolTipIcon.Info);
            }
        }

        void Pause(TimeSpan span)
        {
            pausedUntil = DateTime.Now + span;
            UpdateUi();
        }

        void Resume()
        {
            pausedUntil = DateTime.MinValue;
            ScheduleNext();
            UpdateUi();
        }

        void OpenSettings()
        {
            using (SettingsForm f = new SettingsForm(settings))
            {
                if (f.ShowDialog() == DialogResult.OK)
                {
                    settings.Save();
                    ScheduleNext();
                    UpdateUi();
                }
            }
        }

        void UpdateUi()
        {
            string progress = settings.GlassesToday + " / " + settings.DailyGoal + " glasses today";
            string state;
            if (IsPaused) state = "Paused until " + pausedUntil.ToString("t");
            else if (!settings.IsActiveHour(DateTime.Now)) state = "Outside active hours";
            else state = "Next reminder " + nextReminder.ToString("t");

            statusItem.Text = progress + "  -  " + state;
            pauseItem.Visible = !IsPaused;
            resumeItem.Visible = IsPaused;
            tray.Icon = IsPaused ? pausedIcon : normalIcon;

            string tip = "Drink Reminder\n" + progress + "\n" + state;
            tray.Text = tip.Length > 63 ? tip.Substring(0, 63) : tip;  // Windows limit
        }

        void ExitApp()
        {
            tick.Stop();
            tray.Visible = false;
            tray.Dispose();
            if (popup != null && !popup.IsDisposed) popup.Close();
            ExitThread();
        }
    }

    delegate void SnoozeHandler(int minutes);

    // The reminder card that slides up in the bottom-right corner.
    class ReminderPopup : Form
    {
        public event EventHandler Drank;
        public event SnoozeHandler Snoozed;

        static readonly string[] Lines = {
            "Time for a glass of water.",
            "Your brain is about 75% water. Top it up.",
            "Stretch, breathe, and take a few sips.",
            "Hydration check! Grab your bottle.",
            "A glass of water now keeps the headache away."
        };

        System.Windows.Forms.Timer autoClose;

        public ReminderPopup(int glasses, int goal)
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            BackColor = Color.White;
            Size = new Size(340, 170);
            Font = new Font("Segoe UI", 10f);

            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            Location = new Point(wa.Right - Width - 16, wa.Bottom - Height - 16);

            Panel bar = new Panel { Dock = DockStyle.Left, Width = 6, BackColor = Art.Blue };
            Controls.Add(bar);

            PictureBox drop = new PictureBox { Location = new Point(22, 20), Size = new Size(40, 52) };
            drop.Paint += delegate (object s, PaintEventArgs e) { Art.DrawDrop(e.Graphics, new RectangleF(4, 2, 32, 46), Art.Blue); };
            Controls.Add(drop);

            Label title = new Label
            {
                Text = "Drink some water",
                Font = new Font("Segoe UI Semibold", 13f),
                ForeColor = Art.DarkBlue,
                Location = new Point(74, 16),
                AutoSize = true
            };
            Controls.Add(title);

            Label msg = new Label
            {
                Text = Lines[new Random().Next(Lines.Length)],
                ForeColor = Color.FromArgb(60, 60, 60),
                Location = new Point(76, 46),
                Size = new Size(250, 40)
            };
            Controls.Add(msg);

            Label progress = new Label
            {
                Text = glasses + " of " + goal + " glasses today",
                ForeColor = Color.Gray,
                Font = new Font("Segoe UI", 9f),
                Location = new Point(76, 88),
                AutoSize = true
            };
            Controls.Add(progress);

            Button drank = MakeButton("I drank one", 76, true);
            drank.Click += delegate { if (Drank != null) Drank(this, EventArgs.Empty); Close(); };
            Controls.Add(drank);

            Button snooze = MakeButton("Snooze 10 min", 204, false);
            snooze.Click += delegate { if (Snoozed != null) Snoozed(10); Close(); };
            Controls.Add(snooze);

            Label close = new Label
            {
                Text = "×",
                Font = new Font("Segoe UI", 14f),
                ForeColor = Color.Gray,
                Location = new Point(Width - 30, 4),
                AutoSize = true,
                Cursor = Cursors.Hand
            };
            close.Click += delegate { Close(); };
            Controls.Add(close);

            AcceptButton = drank;

            // Close by itself after 2 minutes if ignored.
            autoClose = new System.Windows.Forms.Timer { Interval = 120000 };
            autoClose.Tick += delegate { Close(); };
            autoClose.Start();
        }

        Button MakeButton(string text, int x, bool primary)
        {
            Button b = new Button
            {
                Text = text,
                Location = new Point(x, 118),
                Size = new Size(120, 34),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                BackColor = primary ? Art.Blue : Color.White,
                ForeColor = primary ? Color.White : Art.DarkBlue
            };
            b.FlatAppearance.BorderColor = Art.Blue;
            return b;
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (Pen p = new Pen(Color.FromArgb(200, 200, 200)))
            {
                e.Graphics.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            autoClose.Stop();
            autoClose.Dispose();
            base.OnFormClosed(e);
        }
    }

    class SettingsForm : Form
    {
        Settings settings;
        NumericUpDown interval, goal, startHour, endHour;
        CheckBox sound, startup;

        public SettingsForm(Settings s)
        {
            settings = s;
            Text = "Drink Reminder Settings";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(330, 290);
            Font = new Font("Segoe UI", 9.5f);
            Icon = Art.MakeIcon(false);

            int y = 18;
            interval = AddNumber("Remind me every (minutes):", ref y, 1, 600, s.IntervalMinutes);
            goal = AddNumber("Daily goal (glasses):", ref y, 1, 50, s.DailyGoal);
            startHour = AddNumber("Active from (hour, 0-23):", ref y, 0, 23, s.StartHour);
            endHour = AddNumber("Active until (hour, 1-24):", ref y, 1, 24, s.EndHour);

            sound = new CheckBox { Text = "Play a sound with reminders", Location = new Point(20, y), AutoSize = true, Checked = s.PlaySound };
            Controls.Add(sound);
            y += 30;

            bool startupOn = false;
            try { startupOn = Startup.IsEnabled(); } catch { }
            startup = new CheckBox { Text = "Start when I sign in to Windows", Location = new Point(20, y), AutoSize = true, Checked = startupOn };
            Controls.Add(startup);
            y += 44;

            Button ok = new Button { Text = "Save", DialogResult = DialogResult.OK, Location = new Point(140, y), Size = new Size(80, 30) };
            Button cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Location = new Point(230, y), Size = new Size(80, 30) };
            ok.Click += delegate { Apply(); };
            Controls.Add(ok);
            Controls.Add(cancel);
            AcceptButton = ok;
            CancelButton = cancel;
        }

        NumericUpDown AddNumber(string label, ref int y, int min, int max, int value)
        {
            Controls.Add(new Label { Text = label, Location = new Point(20, y + 3), AutoSize = true });
            NumericUpDown n = new NumericUpDown
            {
                Minimum = min,
                Maximum = max,
                Value = Math.Max(min, Math.Min(max, value)),
                Location = new Point(230, y),
                Width = 80
            };
            Controls.Add(n);
            y += 36;
            return n;
        }

        void Apply()
        {
            settings.IntervalMinutes = (int)interval.Value;
            settings.DailyGoal = (int)goal.Value;
            settings.StartHour = (int)startHour.Value;
            settings.EndHour = (int)endHour.Value;
            settings.PlaySound = sound.Checked;
            try { Startup.Set(startup.Checked); }
            catch (Exception ex)
            {
                MessageBox.Show("Couldn't change the startup setting: " + ex.Message, "Drink Reminder");
            }
        }
    }
}
