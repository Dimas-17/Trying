# Drink Reminder

A small Windows app that reminds you to drink water. It lives in the system tray as a water drop that fills up as you drink through the day.

![The reminder card in light and dark mode](docs/reminder-card.png)

## Get it running

**Easiest:** open the latest run on this repo's **Actions** tab (the "Build" workflow) and download the **DrinkReminder** artifact. It contains a ready-made `DrinkReminder.exe`.

**Or build it yourself** (nothing to install on Windows 10/11):

1. Download this folder (on GitHub: **Code → Download ZIP**) and unzip it.
2. Double-click **`build.bat`**. It makes `DrinkReminder.exe` with the C# compiler that's already part of Windows.
3. Double-click **`DrinkReminder.exe`**. The drop appears near the clock. If you don't see it, click the **^** arrow next to the clock.

If Windows SmartScreen warns you, click **More info → Run anyway**. That happens because the exe isn't signed.

## Using it

- **The reminder card** appears in the bottom-right corner every 45 minutes. Click **I drank a glass**, or **Snooze 10 min**. It doesn't take focus from what you're typing. Click it or press Alt+Tab to reach it, then press **Enter** to log a glass or **Esc** to close it.
- **Win+Alt+W** logs a glass from any app.
- **The tray drop** fills up as you get closer to your daily goal, and turns grey while reminders are paused.
- **Left-click** the drop to bring up the card now.
- **Right-click** the drop to:
  - see today's count and when the next reminder is due
  - log a glass, or undo the last one
  - pause reminders for 1 hour, 2 hours, or until your reminders start again the next day
  - open Settings, or exit

**It stays out of your way.** If a reminder comes due while you're away from the computer, presenting, or using a full-screen app or game, it waits and shows when you're back.

**Settings** let you choose how often to be reminded, your daily goal (8 glasses by default), the hours reminders run (8:00 to 22:00 by default), the sound, and whether the app starts when you sign in to Windows.

The card and tray icon follow Windows' light or dark mode and High Contrast, and they scale on high-DPI screens.

Settings and today's count are saved in `%APPDATA%\DrinkReminder\settings.ini`. The count starts again at 0 each day.

## For developers

- `src/` holds the app, one class per file. `TrayApp.cs` connects the tray icon, timer, card and shortcut. `ReminderSchedule.cs` decides when a reminder is due.
- The code sticks to C# 5 so the compiler that ships with Windows (`csc.exe` from .NET Framework 4) can build it.
- Tests cover the scheduling, day-count and settings rules. Run `tests\run-tests.bat` on Windows, or `tests/run-tests.sh` with Mono.
- On every push, GitHub Actions runs the tests, builds the exe on Windows, starts it to check it stays running, and uploads it.
