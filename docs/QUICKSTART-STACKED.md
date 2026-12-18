# v2.0.0 快速上手 · 任务栏竖排

1. 在 **Windows 10 x64** 上安装并登录 Codex。如果另一个版本正在运行，先退出它。
2. 解压 ZIP，双击 `CodexQuotaBadges.exe`。程序会在 Windows 原生任务栏中取得一个位置。
3. 在任务栏右侧查看上下两行额度。上方是 `5h`，下方是 `7d`。数字是剩余百分比。程序约每分钟更新一次。

默认使用透明底色。如果在本机找到已安装 ChatGPT 的图标资源，左侧会显示对应主题的图标。资源读取失败时仍显示两行额度。点击文字可手动刷新，右键额度文字可刷新或退出。

需要随登录启动时，按 **Win + R** 打开 `shell:startup`，放入 EXE 的快捷方式。如果右键菜单暂时不可用，可从解压目录运行 `.CodexQuotaBadges.exe --exit`。退出后可移除开机快捷方式和解压目录。

在 Windows 11 上使用 v1.1.0 的通知区域双徽标。这两个版本共享单实例保护，可按需切换。

```powershell
Get-FileHash .\CodexQuotaBadges-v2.0.0-windows.zip -Algorithm SHA256
```

将结果与 Release 附件 `SHA256SUMS.txt` 对照。
