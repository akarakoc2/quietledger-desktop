# QuietLedger

A monochrome Windows study timer with a movable widget, optional Pomodoro rounds, and a journal you can explore by date or subject. Study records stay on your computer.

<p align="center">
  <img src="docs/screenshots/stopwatch.png" width="310" alt="Light stopwatch showing 42 minutes of linear algebra and progress toward a two-hour daily goal">
  &nbsp;&nbsp;
  <img src="docs/screenshots/pomodoro.png" width="310" alt="Dark Pomodoro timer showing 14 minutes and 36 seconds left in the second focus round">
</p>

Want the clock out of sight? Click the up arrow to switch to **compact mode**. You can still pause, resume, or finish a session. Drag the six dots to move the widget.

<p align="center">
  <img src="docs/screenshots/compact-running.png" width="196" alt="Compact widget while running, with Pause, Finish, and Expand controls">
  &nbsp;&nbsp;
  <img src="docs/screenshots/compact-paused.png" width="196" alt="Compact widget while paused, with Resume, Finish, and Expand controls">
</p>

## First launch

For the portable build, extract the ZIP into a writable folder and run **StudyTimer.exe**. Keep using that same folder so every session goes into the same journal. The app uses the Windows .NET Framework and WPF. It needs no account or external packages.

If you already use QuietLedger, see **Updating and restoring** below before starting a new copy.

## Track study time

1. Enter a subject or pick one from the recent list. Finish the open session first if the subject is locked.
2. Select **Stopwatch** for open-ended work or **Pomodoro** for timed rounds.
3. Choose **Start**. Pause for interruptions and resume to add another interval to the same session.
4. Choose **Finish** to close the session. A session can span days and contain multiple breaks.

The ring shows the current minute in Stopwatch mode and progress through the current phase in Pomodoro mode. Choose the sliders beside the mode buttons to set focus and break lengths. Finish the current Pomodoro session before changing its timing.

### Pomodoro

The defaults are 25 minutes of focus and a 5-minute break, with a 15-minute break after every fourth focus round. A break starts automatically when the focus countdown ends. A sound and tray notification mark the transition. **Start focus** begins the next round when you are ready. **Skip break** ends a break early and waits for you. Breaks and paused time never enter study totals. Finishing early saves the time already studied.

Pause before switching modes. Switching resets the round count and keeps the study time already recorded. When you exit, the app remembers the open session and any remaining countdown. It reopens paused.

### Widget controls

Drag the header or empty background to move the widget. The top controls pin it above other apps, change theme, switch to compact mode, or hide it. In compact mode, select the down arrow to bring the clock back.

Hiding keeps the timer running. Double-click the tray icon to return. Right-click the widget background or tray icon for controls, including **Exit (pause and save)**. The timer pauses on lock, suspend, or a gap of more than five seconds between timer updates. A very busy computer may cause a pause.

## Reports

- **Overview** shows time studied, active days, averages, daily goal progress and subject shares. Choose a subject or click a subject row to filter. Daily averages include elapsed dates with no study. The study-day average counts only dates with recorded time. Goal progress always includes all subjects.
- Click a chart bar to open the corresponding day or month. The journal opens on the latest recorded month if the last session was more than a week ago. Select **Today** to return to the current period.
- **Sessions** shows the portion of each session within the filter. Choose **Edit** to see all its intervals. Editing pauses the timer. Enter local start and end dates and times as YYYY-MM-DD HH:mm or YYYY-MM-DD HH:mm:ss. Gaps remain excluded. Use **Add time** for missed sessions and **Undo last edit** to reverse the latest change.
- **Activity** shows one square per day, the longest streak in the selected year, and monthly totals. Hover for hours by subject or click to open a date. Tab to the calendar and use arrow keys and Enter for keyboard navigation.
- **Daily goal** sets a target in minutes for a date, optionally as the default. Zero disables the goal. **Export CSV** saves daily subject totals for the current filter. **Backup** copies the entire journal, including notes, goals and revisions.

## Updating and restoring

QuietLedger stores plaintext history in `data/sessions.json` beside the executable and keeps the preceding save in `data/sessions.json.bak`. A fresh folder starts with an empty journal. Different copies do not sync.

1. Choose **Backup** and save a separate copy. Exit the running app with **Exit (pause and save)**.
2. Replace the application files in the original folder, preserving the data directory. When moving the app, move the whole folder.
3. To restore a backup, keep a copy of the current data directory and copy the backup JSON to `data/sessions.json` while the app is closed.
4. Reopen Reports and check **Activity** with **All subjects** for the relevant year.

Intervals are stored in UTC. Changing the Windows time zone can change which day a session appears on. See [SECURITY.md](SECURITY.md) for privacy and storage details.

## Build and test

On 64-bit Windows with .NET Framework 4.8, open PowerShell in this repository.

```powershell
.\build.ps1
.\tests\run-tests.ps1
.\tests\visual-review.ps1
```

The build uses the Windows .NET Framework compiler and produces an unsigned StudyTimer.exe. The backend tests use isolated fixtures. The visual review opens temporary WPF windows with synthetic sessions and saves rendered views in the ignored test-results folder. It does not read real study records.

StudyTimer.cs holds storage, time calculations and phase transitions. Desktop.cs implements the widget and tray. Journal.cs implements reports and editing. Mixed-DPI multi-monitor layouts have not been exhaustively tested.
