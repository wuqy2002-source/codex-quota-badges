# Contributing

For display issues, include the Windows build, display scale, taskbar position, edition and a short reproduction. Prefer a simulated preview to a real desktop screenshot. Never post login files, API keys, account identifiers, private paths or raw CLI output.

## Local checks

Use Windows PowerShell in the repository root with the .NET Framework 4.x C# compiler.

```powershell
.\build.ps1
.\tests\Smoke.ps1 -Version 1.1.0
.\tests\Smoke.ps1 -Version 2.0.0
```

These checks do not need a Codex login. For a live read, run `.\build.ps1 -Version 2.0.0 -Check`. The check does not test Explorer placement.

Before proposing a layout change, verify 0%, 100%, missing and stale values, light and dark taskbars, click-to-refresh and clean exit on a supported machine. Report any untested cases. Keep release binaries outside Git. See [release procedure](docs/PUBLISH.md).
