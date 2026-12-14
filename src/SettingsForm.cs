using System;
using System.Drawing;
using System.Security;
using System.Windows.Forms;

namespace DrinkReminder
{
    // Settings dialog. Uses standard Windows controls so it follows the system look,
    // High Contrast and screen readers. Alt+underlined letter jumps to each field.
    class SettingsForm : Form
    {
        readonly Settings settings;
        readonly NumericUpDown interval, goal;
        readonly ComboBox startHour, endHour;
        readonly CheckBox sound, startup;
        readonly Icon icon;

        public SettingsForm(Settings settings)
        {
            this.settings = settings;

            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = "Drink Reminder Settings";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = true;   // so it can be found again if it goes behind other windows
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9.5f);
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Padding = new Padding(16);
            icon = DropArt.MakeIcon(32, Theme.IconBlue, 1);
            Icon = icon;

            TableLayoutPanel grid = new TableLayoutPanel
            {
                ColumnCount = 3,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Dock = DockStyle.Fill
            };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            interval = MakeNumber(Settings.MinInterval, Settings.MaxInterval, settings.IntervalMinutes, 5);
            AddRow(grid, "&Remind me every", interval, "minutes");

            goal = MakeNumber(Settings.MinGoal, Settings.MaxGoal, settings.DailyGoal, 1);
            AddRow(grid, "Daily &goal", goal, "glasses");

            startHour = MakeHourPicker(settings.StartHour);
            AddRow(grid, "Remind me &from", startHour, null);

            endHour = MakeHourPicker(settings.EndHour);
            AddRow(grid, "&Until", endHour, null);

            Label hint = new Label
            {
                Text = "Pick the same time twice for all-day reminders.",
                AutoSize = true,
                MaximumSize = new Size(320, 0),
                Margin = new Padding(3, 0, 3, 12)
            };
            grid.Controls.Add(hint, 0, grid.RowCount);
            grid.SetColumnSpan(hint, 3);
            grid.RowCount++;

            sound = new CheckBox { Text = "&Play a sound with reminders", AutoSize = true, Checked = settings.PlaySound };
            AddFullRow(grid, sound);

            startup = new CheckBox { Text = "&Start when I sign in to Windows", AutoSize = true, Checked = SafeIsStartupEnabled() };
            AddFullRow(grid, startup);

            FlowLayoutPanel buttons = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.RightToLeft,
                AutoSize = true,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 12, 0, 0)
            };
            Button cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, AutoSize = true, MinimumSize = new Size(88, 30) };
            Button save = new Button { Text = "Save", AutoSize = true, MinimumSize = new Size(88, 30) };
            save.Click += delegate { if (Apply()) { DialogResult = DialogResult.OK; Close(); } };
            buttons.Controls.Add(cancel);
            buttons.Controls.Add(save);
            AddFullRow(grid, buttons);

            Controls.Add(grid);
            AcceptButton = save;
            CancelButton = cancel;
            ResumeLayout(false);
            PerformLayout();
        }

        static bool SafeIsStartupEnabled()
        {
            try { return Startup.IsEnabled(); }
            catch (SecurityException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }

        static NumericUpDown MakeNumber(int min, int max, int value, int step)
        {
            return new NumericUpDown
            {
                Minimum = min,
                Maximum = max,
                Increment = step,
                Value = Math.Max(min, Math.Min(max, value)),
                Width = 90
            };
        }

        // A list of hours shown in the user's own time format, so an invalid time can't be typed.
        static ComboBox MakeHourPicker(int selected)
        {
            ComboBox box = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 120 };
            for (int h = 0; h < 24; h++) box.Items.Add(DateTime.Today.AddHours(h).ToString("t"));
            box.SelectedIndex = Math.Max(0, Math.Min(23, selected));
            return box;
        }

        static void AddRow(TableLayoutPanel grid, string labelText, Control input, string unit)
        {
            int row = grid.RowCount;
            Label label = new Label { Text = labelText, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 8, 12, 8) };
            input.AccessibleName = labelText.Replace("&", "") + (unit == null ? "" : " (" + unit + ")");
            input.Anchor = AnchorStyles.Left;
            grid.Controls.Add(label, 0, row);
            grid.Controls.Add(input, 1, row);
            if (unit != null) grid.Controls.Add(new Label { Text = unit, AutoSize = true, Anchor = AnchorStyles.Left }, 2, row);
            grid.RowCount++;
        }

        static void AddFullRow(TableLayoutPanel grid, Control control)
        {
            grid.Controls.Add(control, 0, grid.RowCount);
            grid.SetColumnSpan(control, 3);
            grid.RowCount++;
        }

        // Returns false (and keeps the dialog open) if the startup setting couldn't be changed.
        bool Apply()
        {
            try
            {
                if (startup.Checked != SafeIsStartupEnabled()) Startup.Set(startup.Checked);
            }
            catch (Exception ex)
            {
                if (!(ex is SecurityException || ex is UnauthorizedAccessException || ex is System.IO.IOException)) throw;
                MessageBox.Show(this,
                    "Couldn't change the startup setting. Windows blocked access to your startup list. " +
                    "Your other settings weren't saved. Try again, or clear the startup option.",
                    "Drink Reminder", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            settings.IntervalMinutes = (int)interval.Value;
            settings.DailyGoal = (int)goal.Value;
            settings.StartHour = startHour.SelectedIndex;
            settings.EndHour = endHour.SelectedIndex;
            settings.PlaySound = sound.Checked;
            return true;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                icon.Dispose();
                Font.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
