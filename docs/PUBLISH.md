# 从本地项目到 GitHub Release

同一仓库维护两份 Windows 便携包。`v1.1.0` 是青黄通知区双徽标，`v2.0.0` 是 Windows 10 x64 任务栏竖排版。每个版本有自己的 ZIP、快速上手说明和 SHA-256。原安装目录里的第三方主面板和个人运行数据不参与打包。

## 1. 确定仓库身份和授权

- 用你愿意公开的 GitHub 账号或组织创建仓库。GitHub 会展示仓库名、发布账号、提交署名和时间。先在 GitHub 的 **Settings → Emails** 中打开邮箱隐私保护，复制 GitHub 提供的 `noreply` 邮箱。
- 确认你有权发布 `src/CodexQuotaBadges.cs`，并选择对使用者授予的许可证。该项目暂未替你授予许可证。如决定开源，在 GitHub 创建仓库时或首次提交时添加你选定的许可证，并在打包前把相同文本置于项目根目录。若以后并入其他项目的代码、二进制或素材，先审查并保留其许可证和署名。
- 应用名称、描述和预览已经使用通用品牌与模拟数据。公开仓库路径和发布说明也使用你认可的公开称呼。

## 2. 本机重建和试用

从项目根目录执行：

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Check
Get-ChildItem .\release\v1.1.0
Get-ChildItem .\release\v2.0.0
```

构建脚本生成便携 ZIP 和 `SHA256SUMS.txt`。如果根目录包含许可证，构建也会将它放入 ZIP。首次安装验收最好在另一台 Windows 电脑或干净的 Windows 虚拟机完成。先装好并登录 Codex，再验证显示、手动刷新、退出和重新运行。如果同一台电脑已运行旧版徽标，先正常退出旧版再点新版，以免单实例保护拦住试用。

本次 EXE 未签名，部分电脑可能显示 Microsoft Defender SmartScreen 提示。发布说明中应如实标注。保持系统保护开启，采用可信发布来源和 SHA-256 核验。如果你已有代码签名证书，先签名，再用签名后的 EXE 制作 ZIP 和重新计算校验值。

## 3. 初始化 Git 并检查公开内容

在 GitHub 新建空仓库 `codex-quota-badges`。本地执行：

```powershell
git init -b main
git config --local user.name "你的公开署名"
git config --local user.email "GitHub 提供的 noreply 邮箱"
git add -- README.md CHANGELOG.md .gitignore build.ps1 src assets docs
# 已选定并添加 LICENSE 时，再执行 git add -- LICENSE
git diff --cached --name-only
git diff --cached --check
git diff --cached --stat
git commit -m "Package the tray and stacked editions"
git remote add origin https://github.com/YOUR-PUBLIC-OWNER/codex-quota-badges.git
git push -u origin main
```

提交前核对暂存清单。仅提交项目文件，排除工作机配置、个人截图、账号文件、日志、绝对路径、压缩包和可执行文件。发布 ZIP 单独上传到 Release。上传后在 GitHub 查看该次提交，确认署名和邮件显示符合预期。

## 4. 建 Release 草稿并发布

1. 在 GitHub 仓库打开 **Releases → Draft a new release**。
2. 分别建 `v1.1.0` 和 `v2.0.0` 两个草稿。若同一次提交已包含两种构建，两枚标签可以选同一个提交。标题分别用 **Codex Quota Badges v1.1.0 · 双徽标** 和 **Codex Quota Badges v2.0.0 · 任务栏竖排**。
3. 从相应版本目录上传 ZIP 和 `SHA256SUMS.txt`。正文用 `CHANGELOG.md` 的对应段落，补充系统要求和 EXE 未签名的说明。
4. 从草稿下载 ZIP，重新算 SHA-256，并与附件值对照。确认 ZIP 只包含 EXE、快速上手说明，以及已添加时的 LICENSE。最后再点 **Publish release**。

[GitHub 官方 Release 指南](https://docs.github.com/en/repositories/releasing-projects-on-github/managing-releases-in-a-repository) · [GitHub 邮箱隐私设置](https://docs.github.com/en/account-and-profile/how-tos/email-preferences/setting-your-commit-email-address)

## 5. 发布后的验证和更新

用退出 GitHub 的窗口打开仓库和 Release，验证封面、下载和校验文件都可访问。在 Issues 接收故障报告时，只需 Windows 版本、应用版本及复现步骤。请用户隐去账号、额度、日志中的个人路径和访问令牌。

继续维护任一版时，同步更新 `build.ps1`、源码中的对应程序集版本、快速上手示例和 `CHANGELOG.md`，再重新构建并使用新标签发布。
