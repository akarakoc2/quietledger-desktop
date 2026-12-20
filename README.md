# QuietLedger

QuietLedger is a movable Windows study timer with a stopwatch, Pomodoro rounds, and reports by date or subject. You can [continue your last session](#continue-a-finished-session) even after closing the app. Your journal stays on your computer.

**[Download QuietLedger for Windows (ZIP)](https://github.com/akarakoc2/quietledger-desktop/releases/latest/download/QuietLedger-Windows.zip)** · [Release notes and checksum](https://github.com/akarakoc2/quietledger-desktop/releases/latest)

Choose **Extract All**, then open **StudyTimer.exe**. No installer or build step is needed.

<p align="center">
  <img src="docs/screenshots/stopwatch.png" width="310" alt="Light stopwatch showing 42 minutes of linear algebra and progress toward a two-hour daily goal">
  &nbsp;&nbsp;
  <img src="docs/screenshots/pomodoro.png" width="310" alt="Dark Pomodoro timer showing 14 minutes and 36 seconds left in the second focus round">
</p>

Want the clock out of sight? Click the up arrow for **compact mode**. Drag the six dots to move the widget. The controls below show a running, paused, and finished session.

<p align="center">
  <img src="docs/screenshots/compact-running.png" width="196" alt="Compact widget while running, with Pause, Finish, and Expand controls">
  &nbsp;&nbsp;
  <img src="docs/screenshots/compact-paused.png" width="196" alt="Compact widget while paused, with Resume, Finish, and Expand controls">
  &nbsp;&nbsp;
  <img src="docs/screenshots/compact-continue.png" width="196" alt="Compact widget after Finish, with Continue, New session (+), and Expand controls">
</p>

## First launch

Use Windows with .NET Framework 4.8. The portable app is unsigned, so Windows may show an unknown publisher warning.

1. Download **QuietLedger-Windows.zip** from [Releases](https://github.com/akarakoc2/quietledger-desktop/releases/latest). GitHub's **Source code** archives are for developers.
2. Right-click the ZIP and choose **Extract All**. Pick a private folder you can write to, such as **Documents → QuietLedger**.
3. Open **StudyTimer.exe** in the extracted folder. Keep using that folder so your journal stays together.

Already tracking time? Follow [Updating and restoring](#updating-and-restoring) to keep your history.

## Track study time

1. Enter a subject or pick one from the recent list. If the widget shows a saved session, choose **New session** to change subjects.
2. Select **Stopwatch** for open-ended work or **Pomodoro** for timed rounds.
3. Choose **Start**. For a short interruption, use **Pause** and **Resume**. Only active study time counts.
4. Choose **Finish** to save. The stopwatch saves immediately. Pomodoro first shows your study time and completed rounds. Select **Save and finish** to confirm, or **Keep session** or Esc to return to the previous state.

## Continue a finished session

Choose **Continue session** on the widget, in the tray menu, or beside the saved entry in **Reports → Sessions**. In compact mode, click **Continue**. The timer immediately resumes the same stopwatch, focus round, or break. The gap stays out of your totals.

<p align="center">
  <img src="docs/screenshots/confirm-break.png" width="364" alt="Pomodoro finish confirmation showing 25 minutes studied and one completed round">
  &nbsp;&nbsp;
  <img src="docs/screenshots/continue-session.png" width="250" alt="Saved five-minute break with Continue session and New session buttons">
</p>

| What you want to do | Which control to use |
| --- | --- |
| Reopen without starting the clock | Right-click the widget or tray icon and choose **Undo finish (reopen paused)**. |
| Start over with zero rounds | Choose **New session** (**+** in compact mode), select a subject, then press **Start**. Use **Back** before starting if you change your mind. |
| Return to an open session | Use **Resume** or the compact play button. If the next round is ready, choose **Start focus**. |

**If Continue is missing**, switch back to the timer mode you used. Only the last finished timer session can be continued. Starting a new session or changing the saved Pomodoro lengths removes that option. The study time and completed rounds stay in Reports.

## Pomodoro

The defaults are 25 minutes of focus and a 5-minute break, with a 15-minute break after every fourth focus round. Use the sliders beside the mode buttons to adjust these lengths. The ring shows progress through the current phase. In Stopwatch mode it tracks the current minute.

Breaks begin automatically with a sound and tray notification. **Skip break** ends a break early. Choose **Start focus** when you're ready for the next round. Finishing partway through a round saves the time studied without marking the round complete.

Pause before switching modes. Switching modes ends the current countdown and keeps the study time and completed rounds already recorded. When you exit, the app remembers the open session and any remaining countdown. It reopens paused.

## Widget controls

Drag the header or empty background to move the widget. The top controls pin it above other apps, change theme, switch to compact mode, or hide it. In compact mode, select the down arrow to bring the clock back.

Hiding keeps the timer running. Open QuietLedger again from the taskbar or double-click the tray icon to return. Right-click the widget background or tray icon for controls, including **Exit (pause and save)**. The timer pauses on lock, suspend, or a gap of more than five seconds between timer updates. A very busy computer may cause a pause.

## Reports

**Sessions** shows completed rounds under the subject. In this example, two study intervals add up to one 25-minute round. **Continue session** returns to the timer and resumes that entry.

<p align="center">
  <img src="docs/screenshots/continue-report.png" width="746" alt="Weekly Sessions report with a Continue session button beside the Calculus entry">
</p>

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
