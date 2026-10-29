# Security and privacy

## Data handling
The application source contains no network client, telemetry, authentication, or cloud synchronization. Sessions, notes, goals, and revision history are stored as plaintext local JSON beside the executable. Anyone who can access that folder or its backups can read them. Use operating-system access controls and disk encryption for sensitive records.

Exports and backups intentionally contain user data. Share them only deliberately. CSV subject cells neutralize leading formula markers, including whitespace/control prefixes, but CSV should still be treated as untrusted input by other software.

## Pre-publication review
Only source code, generated app icons, build scripts, synthetic tests, and documentation were selected. Personal history, backup files, local screenshots, generated executables, test output, account email addresses, and absolute user paths were excluded. The selected text was scanned for credential patterns and personal paths.

Data validation and recovery tests cover malformed JSON, invalid collections, invalid intervals, missing primary files, and preservation of good backups. JSON input uses the framework serializer rather than executable object deserialization.

## Limits
This was a source review and regression-test pass, not a penetration test or a security certification. JSON loading does not have a small file-size limit; use only trusted local backups. The app and its backups are not encrypted or signed. Same-user processes can modify the data directory. Dependencies are Windows/.NET Framework components and should be kept updated through Windows maintenance.

Do not post real session files or credentials in issue reports. Provide a minimal synthetic example instead. Use GitHub private vulnerability reporting if enabled, otherwise contact the repository owner privately.
