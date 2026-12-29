![Codex Quota Badges · 任务栏竖排版示意图，数字为模拟值](../assets/cover.png)

<p align="center"><strong>在 Windows 任务栏看 Codex 还剩多少额度。</strong><br>
<a href="../README.md">English</a> · <a href="https://github.com/wuqy2002-source/codex-quota-badges/releases">全部版本</a> · <a href="../CHANGELOG.md">更新记录</a></p>

## 先按系统选版本

| 系统 | 推荐版本 | 下载 |
| --- | --- | --- |
| Windows 10 x64 经典横向任务栏 | v2.0.0 · 上下两行，透明背景 | [下载竖排版 ZIP](https://github.com/wuqy2002-source/codex-quota-badges/releases/download/v2.0.0/CodexQuotaBadges-v2.0.0-windows.zip) · [校验文件](https://github.com/wuqy2002-source/codex-quota-badges/releases/download/v2.0.0/SHA256SUMS.txt) |
| Windows 11 或偏好通知区的 Windows 10 用户 | v1.1.0 · 青黄双徽标 | [下载双徽标 ZIP](https://github.com/wuqy2002-source/codex-quota-badges/releases/download/v1.1.0/CodexQuotaBadges-v1.1.0-windows.zip) · [校验文件](https://github.com/wuqy2002-source/codex-quota-badges/releases/download/v1.1.0/SHA256SUMS.txt) |

![两个版本的实际绘制效果，使用模拟数字并放大](../assets/editions.png)

1. 在本机登录 Codex。需要桌面应用自带的 CLI 或 PATH 中的 `codex.exe`。
2. 右键退出旧版，把 ZIP 解压到独立目录，双击 **CodexQuotaBadges.exe**。
3. 上方 `5h` 是五小时剩余额度，下方 `7d` 是七天剩余额度。程序约每分钟查询一次。点击竖排数字立即刷新，右键打开菜单。

`--` 表示对应窗口没有可用数据。数字变灰表示刷新失败，保留上次成功的读数。两个版本可切换，同一时间只能运行一个。

## 隐私与兼容性

程序启动本机 Codex CLI 查询限额，沿用已有登录状态，Codex 会正常联网。工具不另外收集分析数据，不记录额度历史。竖排版会与 Windows 资源管理器的经典任务栏控件通信。程序未签名，建议校验 ZIP 或从源码构建。可选图标取自本机应用，缺少图标时仍可显示数字。

[竖排版使用与排错](QUICKSTART-STACKED.md) · [双徽标版说明](QUICKSTART.md) · [技术细节](INTERNALS.md)

本项目为独立社区工具，与 OpenAI 无隶属关系。原 [Codex Usage Monitor](https://github.com/upstream-ray/codex-usage-monitor) 主面板独立发布。
