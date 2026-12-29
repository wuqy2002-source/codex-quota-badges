# Inside the Windows build

## Quota data

1. Search the local desktop app's CLI directories, then PATH, for `codex.exe`. Use trusted installation folders.
2. Start `codex app-server --listen stdio://` as a child of the current user. An enabled Windows proxy of the form `127.0.0.1:port` is passed to that child as HTTP_PROXY and HTTPS_PROXY.
3. Initialize the session and call `account/rateLimits/read`. Inspect both primary and secondary windows by duration, in minutes. A 300-minute window supplies 5h and 10,080 minutes supplies 7d.
4. Display rounded `100 − usedPercent` in the range 0–100. Unsupported windows show `--`. On a read failure, keep the last known values in memory and dim them.

The app queries about every minute while running. It does not read chat content, parse sign-in files or store an account history. The Codex CLI handles its own credentials and network activity. A CLI protocol change can break the readout.

## Taskbar integration

The stacked edition creates a transparent child window and requests a band on Explorer's classic taskbar. It exchanges band metadata with Explorer using Windows messages and process-memory APIs. This is specific to the classic shell. The app is not a floating desktop widget. It does not require an Explorer patch or an elevated installer.

The optional icon is read from a local Codex application package. Windows decides the available space. Custom shells, very short taskbars and vertical layouts are outside the supported configuration. Windows 11 users should choose the tray edition.

## Checks

| Command-line argument | Effect |
| --- | --- |
| `--preview sample.png` | Draw fixed sample data offline, without attaching to Explorer |
| `--check` | Query the current local login, exit 0 for one or more valid windows, otherwise 2 |
| `--refresh-quota` | Request a refresh from the active instance |
| `--exit` | Request exit from the active instance |

Release builds are unsigned. The SHA-256 file detects a mismatch with the published archive. It does not authenticate the publisher. Check the source and use a trusted release channel.
