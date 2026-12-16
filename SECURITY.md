# Security and privacy

QuietLedger stores sessions, notes, goals, settings and edit history in plaintext beside the executable. Anyone with access to that folder can read them. Keep it in a private, writable Windows folder. The app has no account, telemetry or network client.

## Local files

- Treat the data folder, backups, damaged-file copies and exports as personal records. Editing an entry can leave earlier values in the revision history and backups.
- Open only trusted backups. The app reads typed JSON with a 32 MiB file limit and a nesting limit. If a journal exceeds the size limit, loading stops and the original stays intact. A damaged journal can recover from a valid previous save.
- CSV export quotes subject names and prefixes potential formulas, including common invisible and full-width prefixes. Import untrusted spreadsheets as text.
- The executable is unsigned. The build uses the Windows .NET Framework compiler and installed Windows libraries. Keep Windows and the framework up to date.

## Reporting problems

Please use GitHub private vulnerability reporting if available, or contact the maintainer privately. Include steps to reproduce using synthetic data. Keep personal sessions, notes, access tokens and machine-specific paths out of public issues.

The regression suite covers time calculations, recovery and export safeguards. It cannot guarantee that every security issue has been found.
