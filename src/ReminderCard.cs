using System;
using System.Drawing;
using System.Windows.Forms;

namespace DrinkReminder
{
    // The card that appears in the bottom-right corner. It doesn't steal focus from what
    // you're typing, but it can be clicked or reached with Alt+Tab, then used with the keyboard:
    // Enter logs a glass, Esc closes it.
    class ReminderCard : Form
    {
        public const int SnoozeMinutes = 10;
        static readonly TimeSpan AutoCloseAfter = TimeSpan.FromMinutes(2);

        static readonly string[] Messages = {
            "Take a short break and have a few sips.",
            "Grab your water and drink a glass.",
            "A glass of water now helps you stay focused.",
            "Time to top up. Have a glass of water."
        };

        public event EventHandler Drank;
        public event EventHandler Snoozed;

        readonly Theme theme;
        readonly int glasses, goal;
        readonly Font titleFont, bodyFont, smallFont;
        readonly Timer closeTimer;
        DateTime closeAt;

        public ReminderCard(int glasses, int goal, Theme theme)
        {
            this.glasses = glasses;
            this.goal = goal;
            this.theme = theme;
            titleFont = new Font("Segoe UI Semibold", 12f);
            bodyFont = new Font("Segoe UI", 10f);
            smallFont = new Font("Segoe UI", 9f);

            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            Text = "Drink Reminder";
            AccessibleName = "Drink reminder";
            AccessibleRole = AccessibleRole.Alert;
            KeyPreview = true;
            BackColor = theme.Background;
            ForeColor = theme.Text;
            Font = bodyFont;
            ClientSize = new Size(372, 180);

            Controls.Add(MakeLabel("Time for some water", titleFont, theme.Text, new Point(76, 16), new Size(240, 26)));
            Controls.Add(MakeLabel(Messages[new Random().Next(Messages.Length)], bodyFont, theme.Text,
                new Point(76, 44), new Size(280, 40)));

            ProgressBarStrip bar = new ProgressBarStrip(theme, goal == 0 ? 0 : (double)glasses / goal);
            bar.Location = new Point(76, 88);
            bar.Size = new Size(280, 8);
            Controls.Add(bar);

            Label progress = MakeLabel(ProgressText(), smallFont, theme.MutedText, new Point(76, 100), new Size(280, 20));
            Controls.Add(progress);

            Button drank = MakeButton("I drank a glass", new Point(76, 128), new Size(138, 36), true);
            drank.Click += delegate { Raise(Drank); if (!IsDisposed) Close(); };
            Controls.Add(drank);

            Button snooze = MakeButton("Snooze " + SnoozeMinutes + " min", new Point(222, 128), new Size(134, 36), false);
            snooze.Click += delegate { Raise(Snoozed); if (!IsDisposed) Close(); };
            Controls.Add(snooze);

            Button close = MakeButton("✕", new Point(332, 6), new Size(32, 32), false);
            close.FlatAppearance.BorderSize = 0;
            close.AccessibleName = "Close reminder";
            close.TabStop = false;   // Esc does the same thing
            close.Click += delegate { Close(); };
            Controls.Add(close);

            AcceptButton = drank;
            CancelButton = close;
            ResumeLayout(false);
            PerformLayout();

            closeTimer = new Timer { Interval = 1000 };
            closeTimer.Tick += delegate { CloseIfIgnored(); };
        }

        string ProgressText()
        {
            if (glasses >= goal) return glasses + " glasses today. You've reached your goal of " + goal + ".";
            return glasses + " of " + goal + " glasses today";
        }

        void Raise(EventHandler handler)
        {
            if (handler != null) handler(this, EventArgs.Empty);
        }

        // Closes by itself if ignored, but never while the pointer is over it or it has focus.
        void CloseIfIgnored()
        {
            if (Bounds.Contains(Cursor.Position) || ContainsFocus) closeAt = DateTime.Now + AutoCloseAfter;
            else if (DateTime.Now >= closeAt) Close();
        }

        Label MakeLabel(string text, Font font, Color color, Point location, Size size)
        {
            return new Label { Text = text, Font = font, ForeColor = color, Location = location, Size = size, UseMnemonic = false };
        }

        Button MakeButton(string text, Point location, Size size, bool primary)
        {
            Button b = new Button
            {
                Text = text,
                Location = location,
                Size = size,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                UseMnemonic = false,
                BackColor = primary ? theme.Accent : theme.Background,
                ForeColor = primary ? theme.AccentText : theme.Text
            };
            b.FlatAppearance.BorderColor = primary ? theme.Accent : theme.Border;
            b.FlatAppearance.BorderSize = 1;
            b.Paint += PaintFocusRing;
            return b;
        }

        // A clear 2px focus ring for keyboard users (the default flat-button cue is a faint dotted line).
        void PaintFocusRing(object sender, PaintEventArgs e)
        {
            Button b = (Button)sender;
            if (!b.Focused || !ShowFocusCues) return;
            using (Pen pen = new Pen(theme.Text, 2))
            {
                e.Graphics.DrawRectangle(pen, 2, 2, b.Width - 5, b.Height - 5);
            }
        }

        // Screen DPI relative to the 96 DPI the layout was designed at.
        float Scale96 { get { return CurrentAutoScaleDimensions.Width / 96f; } }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                const int WS_EX_TOPMOST = 0x8, CS_DROPSHADOW = 0x20000;
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= WS_EX_TOPMOST;   // on top without the activation that TopMost = true causes
                cp.ClassStyle |= CS_DROPSHADOW;
                return cp;
            }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            // Positioned after DPI scaling so the final size is known.
            Rectangle area = Screen.PrimaryScreen.WorkingArea;
            int margin = (int)(16 * Scale96);
            Location = new Point(area.Right - Width - margin, area.Bottom - Height - margin);
            closeAt = DateTime.Now + AutoCloseAfter;
            closeTimer.Start();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            float scale = Scale96;
            DropArt.Draw(e.Graphics, new RectangleF(22 * scale, 18 * scale, 36 * scale, 50 * scale), theme.Accent, 1);
            using (Pen p = new Pen(theme.Border))
            {
                e.Graphics.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                closeTimer.Dispose();
                titleFont.Dispose();
                bodyFont.Dispose();
                smallFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    // Today's progress as a thin bar. Exposed to screen readers as a progress bar with a value.
    class ProgressBarStrip : Control
    {
        readonly Theme theme;
        readonly double fraction;

        public ProgressBarStrip(Theme theme, double fraction)
        {
            this.theme = theme;
            this.fraction = Math.Max(0, Math.Min(1, fraction));
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            TabStop = false;
            AccessibleRole = AccessibleRole.ProgressBar;
            AccessibleName = "Daily goal";
            AccessibleDescription = Math.Round(this.fraction * 100) + "% of today's goal";
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            using (SolidBrush track = new SolidBrush(theme.Track))
            using (SolidBrush fill = new SolidBrush(theme.Accent))
            using (Pen outline = new Pen(theme.Accent))
            {
                e.Graphics.FillRectangle(track, ClientRectangle);
                e.Graphics.FillRectangle(fill, 0, 0, (int)(Width * fraction), Height);
                e.Graphics.DrawRectangle(outline, 0, 0, Width - 1, Height - 1);
            }
        }
    }
}
