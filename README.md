# Codex Quota Badges

![Codex Quota Badges 产品预览，画面使用模拟额度](assets/cover.png)

**在 Windows 任务栏查看 Codex 的 5 小时和 7 天剩余额度。** 选择一个便携版本，解压后直接运行。

| 版本 | 显示方式 | 系统 |
| --- | --- | --- |
| **v1.1.0 · 双徽标** | 通知区域显示青色 `5h` 和琥珀色 `7d` | Windows 10 / 11 |
| **v2.0.0 · 任务栏竖排** | 透明底，左侧图标，右侧上下两行额度 | Windows 10 x64 |

## 开始使用

1. 在 Windows 10 或 11 上安装并登录 Codex。此工具使用桌面版自带的 Codex CLI，也支持能从 PATH 找到的 `codex.exe`。
2. 从仓库的 **Releases** 下载 Windows ZIP，解压后双击 `CodexQuotaBadges.exe`。免安装，无需管理员权限。
3. 在任务栏右侧查看 `5h` 和 `7d`。若 v1.1.0 徽标被折叠，点击 **˄**，再把两个徽标拖到可见区域。

数字表示**剩余百分比**。显示 `--` 时，对应额度窗口暂时不可用。连接中断后，上次成功读取的数字会变灰，悬浮可见 **last known**。右键可刷新或退出。

## 工作方式

程序通过本地 Codex CLI 启动 app-server，并请求账号额度。沿用本机已有的 Codex 登录状态。工具自身不读取或分发登录文件，也不会把额度写入日志；Codex 正常联网以查询账号额度。如果 Windows 当前用户启用了单地址的本地代理，程序会把该代理传给它启动的 Codex 子进程。

Codex Quota Badges 是独立的社区工具。两个发布包各自包含对应的 EXE 和快速上手说明。竖排版从已安装的 ChatGPT 读取系统图标资源。原来的 Codex Usage 主面板由单独的 [Codex Usage Monitor 项目](https://github.com/upstream-ray/codex-usage-monitor) 提供。

## 从源码构建

在 Windows PowerShell 中进入项目目录，运行：

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

默认构建两个版本，ZIP 和校验文件分别输出到 `release/v1.1.0/` 与 `release/v2.0.0/`。也可用 `-Version 1.1.0` 或 `-Version 2.0.0` 单独构建。追加 `-Check` 可验证本机额度读取。

[双徽标上手](docs/QUICKSTART.md) · [竖排上手](docs/QUICKSTART-STACKED.md) · [GitHub 发布全流程](docs/PUBLISH.md)
