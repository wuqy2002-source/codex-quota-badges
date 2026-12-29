![Codex Quota Badges · v2.0.0 · Enlarged taskbar illustration with sample values](assets/cover.png)

<p align="center">
  <strong>See how much Codex quota you have left without leaving your editor.</strong><br>
  <a href="docs/README.zh-CN.md">简体中文</a> &nbsp; · &nbsp;
  <a href="https://github.com/wuqy2002-source/codex-quota-badges/releases">All releases</a> &nbsp; · &nbsp;
  <a href="CHANGELOG.md">Changelog</a> &nbsp; · &nbsp;
  <a href="docs/INTERNALS.md">How it works</a>
</p>

## Choose your Windows build

| | **Stacked** · v2.0.0 | **Twin badges** · v1.1.0 |
| --- | --- | --- |
| Where | Two lines inside the taskbar | Two icons in the notification area |
| Windows | **10 x64** · classic horizontal taskbar | **10 or 11** |
| Download | [**↓ Stacked ZIP**](https://github.com/wuqy2002-source/codex-quota-badges/releases/download/v2.0.0/CodexQuotaBadges-v2.0.0-windows.zip) · [SHA-256](https://github.com/wuqy2002-source/codex-quota-badges/releases/download/v2.0.0/SHA256SUMS.txt) | [**↓ Tray ZIP**](https://github.com/wuqy2002-source/codex-quota-badges/releases/download/v1.1.0/CodexQuotaBadges-v1.1.0-windows.zip) · [SHA-256](https://github.com/wuqy2002-source/codex-quota-badges/releases/download/v1.1.0/SHA256SUMS.txt) |

**On Windows 11?** Choose the tray ZIP. The newer layout requires the classic Windows 10 taskbar. Only one edition runs at a time.

## Get started

1. Sign in to Codex on this PC. The utility needs a local `codex.exe` from the desktop app or your PATH.
2. Exit any previous copy. Extract the ZIP to a folder you want to keep.
3. Run **CodexQuotaBadges.exe** as your regular Windows user. No separate login or installer.

![Demo output from the two Windows builds, enlarged for comparison](assets/editions.png)

The numbers show **remaining** quota. With the sample values above, 72% remains in the five-hour window and 41% in the seven-day window. The two windows refresh independently of each other on the service. The utility checks about once a minute.

- **Click** the stacked readout to refresh. **Right-click** for Refresh quota or Exit.
- **`--`** means that window is unavailable. A dimmed value is the last successful reading after a failed refresh.
- **Switch editions** by exiting the first copy before launching the other. Both ZIPs contain an EXE with the same name. Keep them in separate folders.

[Stacked setup & troubleshooting](docs/QUICKSTART-STACKED.md) · [Tray setup](docs/QUICKSTART.md)

## What runs on your PC

The app starts a local Codex CLI child process and requests rate limits over standard input/output. Codex uses its existing sign-in and network connection. The app has no separate analytics service and does not write a quota history.

The stacked build reserves space through Windows Explorer's classic taskbar control. This uses cross-process Windows APIs. The binaries are **unsigned**. Review the [integration details](docs/INTERNALS.md) and verify downloads or build locally.

<details>
<summary><strong>Build and test on Windows</strong></summary>

Use Windows PowerShell with the .NET Framework 4.x compiler. From the repository root:

```powershell
.\build.ps1 -Version 2.0.0
.\tests\Smoke.ps1
```

The ZIP and checksum go to `release/v2.0.0/`. The smoke test checks the archive and renders sample values offline. Add `-Check` to the build command for a live quota check with the current Codex login. See [contributing](CONTRIBUTING.md) for the release checklist.
</details>

---

Independent community utility. Not affiliated with or endorsed by OpenAI. The optional taskbar icon comes from a locally installed application. The [Codex Usage Monitor](https://github.com/upstream-ray/codex-usage-monitor) dashboard is a separate project.
