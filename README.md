# QuietLedger
### A quiet place for your study hours.

A portable Windows study timer with a movable desktop widget, editable session history, daily goals, and a yearly activity calendar. Neutral light and dark themes keep the interface simple.

## Build and run

Requires Windows and the .NET Framework 4.x Windows Forms runtime/compiler. Rounded window corners depend on Windows support. No external NuGet packages, account, or internet connection is required by the app.

1. Clone or download this repository into a writable folder.
2. Open PowerShell in that folder.
3. Run:
   ` powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 `
4. Double-click **StudyTimer.exe**. The executable retains this filename for compatibility.

The build script invokes the local Microsoft C# compiler. The app is unsigned; this repository does not include a prebuilt executable.

## How to use

1. Enter a subject and press **Start**.
2. **Pause** excludes breaks; **Resume** continues the session.
3. **Finish** saves the session and unlocks the subject field.
4. Use the header chevron for compact mode. It hides elapsed time while retaining Start/Pause, Finish, and Expand.
5. Drag the title, icon/grip, or empty widget background to move it. **Pinned** keeps it above other windows.
6. Hide the widget with the minus button; double-click its system-tray icon to restore it. Hiding does not pause a running timer.
7. Right-click the widget or tray icon and choose **Exit (pause and save)** before moving, restoring, or upgrading its files.

### Reports and corrections

Open **Reports**, choose Day, Week, Month, Year, or Custom, and select a subject. Previous/next arrows move between periods. Totals exclude breaks; averages distinguish elapsed calendar days from days with study activity.

Double-click a session to edit its subject, notes, and individual start/end intervals. Gaps remain excluded. **Add study time** records missed sessions; **Undo last edit** reverses the latest edit. Editing pauses the timer; resume explicitly afterward. Overlapping and future intervals are rejected.

**Set daily goal** assigns a date-specific target, with an optional default for other days. Goal progress includes all subjects.

**Activity calendar** shows a full year of daily study hours. Hover over a square for details, filter by year/subject, and click a day to open its report. Calendar values refresh when opened or filters change.

### Export and backup

**Export CSV** exports filtered daily totals. **Backup** saves all sessions, notes, goals, and edit history to JSON. Treat both as personal files.

## Keep your history when updating

History is stored in **data/sessions.json beside the executable**. A newly extracted folder starts empty.

1. Exit every running copy using **Exit (pause and save)**.
2. Make a separate backup of the entire old data folder.
3. Replace application files in the existing folder, keeping data intact; or copy the entire data folder into the new app folder before launching it.
4. Open Reports with the appropriate period and **All subjects**.

Never replace data while an old instance is running: its next save can overwrite the restored file. Do not keep using two different app folders as separate copies of the same journal.

## Time and recovery

UTC intervals are grouped by the current Windows time zone. Changing that zone can change historical daily grouping. Locking or suspending Windows pauses the timer. A callback gap longer than five seconds pauses at the last checkpoint; a very busy computer can therefore undercount. Interrupted sessions reopen paused.

The app validates saved data and can recover a valid previous-save backup. Damaged primary files are preserved. Neither primary data nor backups are encrypted.

## Tests

Run `powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\run-tests.ps1`.
The runner compiles an isolated source snapshot and writes fixtures/results under ignored **test-results/**. It does not read your study history.

The backend suite covers intervals, breaks, midnight, daylight-saving transitions, leap days, averaging, goals, edits, Undo, recovery, and CSV formula prefixes. See [SECURITY.md](SECURITY.md) for review scope and limitations.

## Current limitations

This is an early desktop app, not a signed installer. Some native Windows controls retain light styling in dark mode. Multi-monitor dragging and all DPI configurations have not been fully verified. There is no cloud sync, startup registration, or auto-update.

The source is a single C# Windows Forms application. No license has been selected yet; no open-source license grant is implied.

