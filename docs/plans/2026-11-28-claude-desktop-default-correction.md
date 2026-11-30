# Windows 1.2 默认 Claude Code 桌面 App 修正

用户明确：默认 Claude Code 与 ChatGPT 一样是桌面 App。此前将默认条目实现为 CLI 的假设作废。

## 已实现的修正

- 默认条目名称保留 Claude Code，适配器改为 `claude-desktop`，支持启动、显示、正常重启与逐应用直连/代理。
- 定向查找 Claude / Anthropic.Claude MSIX 包与 Claude 旧桌面安装目录；不读取 PATH 或 `.local/bin` 来定位默认应用。
- 显式 EXE 入口检查 PE GUI 子系统，避免把命令行程序误当成默认桌面 App。
- 共享启动脚本新增 `-Application Claude`；原有 ChatGPT 脚本参数保持兼容。两款桌面 App 使用显式启动参数与进程级环境，复用 MSIX 包上下文回退。
- 同名进程按完整可执行路径筛选。后台命令行进程不会被当成 Claude 桌面 App，也不会被桌面重启流程关闭。
- 旧版错误默认条目在内存中修正；保留名称、策略、工作目录及自动启动偏好，清除已知 CLI 路径与旧 CLI 参数，原件在首次保存前备份为 `settings.json.claude-desktop-backup-*`。迁移待保存时暂停该条目的自动启动。
- UI 和托盘移除会话操作；编辑器改为桌面 App。继续保持紧凑列表与简洁文案。

## 验证

- 完整隔离套件 **23 组通过**：`.build/windows/tests-47c0a79ee3794a4a85d2ca0404c9ae0d/results.json`。
- 补充托盘回归通过：`.build/windows/tests-2ca430f8012844f3b0236fee34c40709/results.json`，覆盖旧默认项修正尚未保存时不自动启动目标 App。
- 最终构建的两组 Claude 桌面回归通过：`.build/windows/tests-8b512446aad74545bcf3ab6a49a73016/results.json`。错误消息按目标应用显示，不再把 Claude 的状态写成 ChatGPT。
- 新增覆盖错误默认条目修正/原件备份、桌面 GUI 入口、直连/代理参数、显示与正常重启、Claude 安装包定向定位和包启动；原 ChatGPT 生命周期与回退测试仍通过。
- 本机只读确认已安装 `Claude` MSIX 桌面包，默认定位结果为安装包内 `app/Claude.exe`。测试控制的进程均为项目内 fixture。
- 当前 UI、指南与包内文档以本记录为准，早期计划中的 CLI 说法为已修正的历史假设。

## 本地交付

- 单文件 EXE：`dist/desktop-apps/App Proxy.exe`，版本 `1.2.0.0`；同步更新 `dist/App Proxy.exe` 与 `dist/ui-polish/App Proxy.exe`。
- 修正版压缩包：`dist/releases/v1.2.0-desktop-apps/AppProxy-1.2.0-Windows.zip`。保留此前的本地包，使用此修正版交付。
- `AGENTS.md`、中英文指南和包内说明均已同步；文档预览使用当前隔离测试产生的原生控件图像。

## 参考

- [Claude Desktop Windows 部署](https://support.claude.com/en/articles/12622703-deploy-claude-desktop-for-windows)
- [Claude Desktop 网络配置](https://claude.com/docs/third-party/claude-desktop/network-proxy)

安装包定位与生命周期已经实现；启动参数记录与各网络组件的实际路径分别验证。
