@echo off
rem Runs the logic tests with the C# compiler that ships with Windows.
setlocal
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
cd /d "%~dp0.."
"%CSC%" /nologo /out:"%TEMP%\DrinkReminderTests.exe" tests\Tests.cs src\Settings.cs src\DailyLog.cs src\SettingsStore.cs src\ReminderSchedule.cs || exit /b 1
"%TEMP%\DrinkReminderTests.exe"
