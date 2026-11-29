# 快速上手

1. 在 Windows 10 或 11 上安装 Codex，并完成登录。
2. 将 ZIP 解压到固定位置，双击 `CodexQuotaBadges.exe`。
3. 点击任务栏右下角的 **˄** 找到 `5h` 与 `7d`，需要常驻显示时可将它们拖出折叠区。

数值是对应窗口的剩余百分比。程序约每分钟刷新一次。右键徽标可以手动刷新或退出。首次运行出现 `--` 时，先确认 Codex 处于登录状态，等待一次刷新。某些账号可能只有一个额度窗口。

需要随登录启动时，按 **Win + R** 打开 `shell:startup`，放入可执行文件的**快捷方式**。移除时，先右键徽标退出，再删除该快捷方式和解压目录。现有 Codex 应用可以继续使用。

用下列命令检查 ZIP 的 SHA-256，并与发布页的 `SHA256SUMS.txt` 比较。

```powershell
Get-FileHash .\CodexQuotaBadges-v1.0.0-windows.zip -Algorithm SHA256
```
