# Drink Reminder

A small Windows tray app that reminds you to drink water.

## Get it running

1. Download this folder (on GitHub: **Code → Download ZIP**) and unzip it.
2. Double-click **`build.bat`**. It builds `DrinkReminder.exe` using the C# compiler that is already part of Windows 10/11, so you don't need to install anything.
3. Double-click **`DrinkReminder.exe`**. A blue water drop appears in the system tray, near the clock. If you don't see it, click the **^** arrow.

If Windows SmartScreen warns you about the new exe, click **More info → Run anyway**. That happens because you built the exe yourself and it isn't signed.

## Using it

- A card pops up in the bottom-right corner every 45 minutes. Click **I drank one** to log a glass, or **Snooze 10 min**.
- **Left-click** the drop to get a reminder now.
- **Right-click** the drop to log a glass, pause reminders (1 h, 2 h, until tomorrow), reset today's count, open settings, or exit.
- In **Settings** you can change:
  - how often it reminds you
  - your daily goal (default 8 glasses)
  - active hours (default 8:00 to 22:00, with no reminders outside them)
  - the sound
  - **Start when I sign in to Windows**

Settings and today's count are saved in `%APPDATA%\DrinkReminder\settings.ini`. The count starts again at 0 each day.
