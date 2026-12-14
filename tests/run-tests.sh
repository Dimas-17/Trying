#!/bin/sh
# Runs the logic tests with Mono (Linux/macOS). On Windows use tests\run-tests.bat.
set -e
cd "$(dirname "$0")/.."
out="${TMPDIR:-/tmp}/DrinkReminderTests.exe"
mcs -langversion:5 -nologo -out:"$out" tests/Tests.cs src/Settings.cs src/DailyLog.cs src/SettingsStore.cs src/ReminderSchedule.cs
mono "$out"
