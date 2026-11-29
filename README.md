# Codex Quota Badges

![Codex Quota Badges 产品预览，画面使用模拟额度](assets/cover.png)

**把 Codex 的 5 小时和 7 天剩余额度放进 Windows 通知区域。** 直接看两个数字就知道还有多少额度。应用约每分钟更新一次，也可以右键立即刷新。

## 开始使用

1. 在 Windows 10 或 11 上安装并登录 Codex。此工具使用桌面版自带的 Codex CLI，也支持能从 PATH 找到的 `codex.exe`。
2. 从仓库的 **Releases** 下载 Windows ZIP，解压后双击 `CodexQuotaBadges.exe`。免安装，无需管理员权限。
3. 在任务栏右下角查看 `5h` 和 `7d`。如果图标折叠了，点击 **˄**，再把两个徽标拖到可见区域。

数字表示**剩余百分比**。显示 `--` 时，对应额度窗口暂时不可用。连接中断后，上次成功读取的数字会变灰，悬浮可见 **last known**。右键可刷新或退出。

## 工作方式

程序通过本地 Codex CLI 启动 app-server，并请求账号额度。沿用本机已有的 Codex 登录状态。工具自身不读取或分发登录文件，也不会把额度写入日志；Codex 正常联网以查询账号额度。如果 Windows 当前用户启用了单地址的本地代理，程序会把该代理传给它启动的 Codex 子进程。

Codex Quota Badges 是独立的社区工具。发布包仅包含双徽标程序和快速上手说明。原来的 Codex Usage 主面板由单独的 [Codex Usage Monitor 项目](https://github.com/upstream-ray/codex-usage-monitor) 提供。

## 从源码构建

在 Windows PowerShell 中进入项目目录，运行：

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

输出位于 `release/`。追加 `-Check` 会查询一次当前登录账号的额度，仅返回成功或失败，不打印额度。

[快速上手与移除](docs/QUICKSTART.md) · [GitHub 发布全流程](docs/PUBLISH.md)
