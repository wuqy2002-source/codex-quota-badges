# Codex Quota Badges v2.0.0  |  Stacked

## Windows 10 x64

Use the classic horizontal taskbar at normal height. On Windows 11, use [v1.1.0](https://github.com/wuqy2002-source/codex-quota-badges/releases/tag/v1.1.0).

1. Sign in to Codex. Make sure the desktop CLI or a trusted codex.exe on PATH is available.
2. Right-click the previous edition and select Exit. Extract this ZIP into its own folder.
3. Run CodexQuotaBadges.exe as a regular user. Look next to the notification area.

5h and 7d show remaining percentages. Click to refresh, or right-click for Refresh quota / Exit. A dash pair means no reading. Dim numbers indicate a failed refresh. The optional icon depends on the locally installed app.

## 中文上手与排错

1. 开始前按 Win + R，输入 winver，确认是 Windows 10。使用 x64 系统、经典横向任务栏和常规高度。Windows 11 请下载 v1.1.0。
2. 确认 Codex 已登录。右键退出旧额度程序，解压到新文件夹并双击 CodexQuotaBadges.exe。不要把两个版本解压到同一位置。
3. 点击两行文字刷新，右键退出。若没有显示，先检查是否已有旧版运行，再检查任务栏高度。若始终为 --，请检查本机 Codex 的登录、网络与额度窗口。

开机启动可按 Win + R 输入 shell:startup，放入本版 EXE 的快捷方式。卸载时先退出，移除自己创建的快捷方式和解压目录即可。请保留 Codex 本身和登录资料。

## PowerShell

Run these optional commands from the folder containing the EXE. Exit and refresh target the running copy in this Windows session.

```powershell
.\CodexQuotaBadges.exe --refresh-quota
.\CodexQuotaBadges.exe --exit
.\CodexQuotaBadges.exe --preview sample.png
.\CodexQuotaBadges.exe --check
```

The preview uses sample data. A live check returns code 0 if at least one supported window is available, otherwise 2. It prints no account information.

This build is unsigned. Compare the archive hash with SHA256SUMS.txt before running. 在 ZIP 所在目录核对 SHA-256。

```powershell
Get-FileHash .\CodexQuotaBadges-v2.0.0-windows.zip -Algorithm SHA256
```
