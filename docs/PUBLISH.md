# 发布维护指南 · v2.0.0

本次从现有 main 分支发布竖排版。保留 v1.1.0 标签和双徽标附件。已有公开仓库无需新建、改名或更改可见性。

## 1　构建与检查

从源码重建时，在仓库根目录的 Windows PowerShell 中执行以下命令。若已持有测试通过的 ZIP 与同批校验文件，可直接使用。

```powershell
.\build.ps1 -Version 2.0.0 -Check
.\tests\Smoke.ps1 -Version 2.0.0
```

每次重新构建后重新核对同一目录下的两个附件。真实桌面验收需在 Windows 10 x64 经典任务栏中单独运行，检查两行是否清晰、刷新与退出是否正常。离线预览和在线额度检查不测试任务栏挂载。

## 2　GitHub Desktop

1. **Current repository** 选择 codex-quota-badges，**Current branch** 选择 main。点 **Fetch origin**。若显示 Pull origin，先检查远端提交并同步，遇到冲突不要强推。
2. 在 **Changes** 核对源码、测试、文档、问题模板与美术资产。排除本机配置、日志、真实账号截图、编译目录、ZIP 和 EXE。核对仓库的提交署名及 GitHub noreply 邮箱。
3. **Summary** 填 `Release v2.0.0 — Stacked quota for the Windows 10 taskbar`。点 **Commit to main** → **Push origin**。在 **History** 核对提交，再点 **View on GitHub**。

## 3　GitHub Release

1. [打开新版本页面](https://github.com/wuqy2002-source/codex-quota-badges/releases/new)。**Select tag** → 输入 `v2.0.0` → **Create new tag**。**Target** 选刚推送的 main 提交。若标签已存在，先确认其目标，勿覆盖旧标签。
2. **Release title** 填 `Codex Quota Badges v2.0.0 · Stacked for Windows 10`。将 [发布正文](releases/v2.0.0.md) 的 Markdown 源文本粘贴到 **Release notes**。若在网页复制，先点 Raw。不要再点 Generate release notes。
3. 在 **Attach binaries** 区从 release/v2.0.0/ 拖入 `CodexQuotaBadges-v2.0.0-windows.zip` 和 `SHA256SUMS.txt`，等待两个附件上传完成。发布前新标签的图片和下载链接可能还不能访问。
4. 核验后，正式版选 **None**，不要勾 Pre-release。若显示 **Set as latest release**，决定将其作为最新版本时勾选。最后点 **Publish release**。仓库公开，发布后公众可直接下载。

## 4　展示与核验

- 仓库首页 **About** 齿轮中更新 Description 和 Topics。建议标签为 `codex`、`windows`、`taskbar`、`system-tray`、`quota`、`csharp`。
- **Settings → General → Social preview → Edit → Upload an image** 选择 `assets/social-preview.png`。该操作独立于提交。
- 用未登录窗口打开 [v2.0.0](https://github.com/wuqy2002-source/codex-quota-badges/releases/tag/v2.0.0)，检查预览图，从 Assets 重新下载两个附件到空目录。运行 `Get-FileHash .\CodexQuotaBadges-v2.0.0-windows.zip -Algorithm SHA256` 并与校验文件和本机留存结果比较。确认旧版入口仍可下载。
- 项目若尚未声明许可证，发布时不要标注 MIT 或其他未经授权的许可。

[GitHub Desktop 提交文档](https://docs.github.com/en/desktop/making-changes-in-a-branch/committing-and-reviewing-changes-to-your-project-in-github-desktop) · [GitHub Release 文档](https://docs.github.com/en/repositories/releasing-projects-on-github/managing-releases-in-a-repository)
