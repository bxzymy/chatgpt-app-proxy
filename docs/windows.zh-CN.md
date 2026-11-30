# Selective App Proxy Manager 1.2 · Windows

[English](windows.md) · [项目主页](../README.zh-CN.md)

1.2 将原 ChatGPT 启动助手升级为**可编辑应用库 + 托盘入口**。首次使用预置 ChatGPT、Claude Code，均默认直连；只定位应用库里的入口，不扫描全部已安装软件。

## 构建与启动

要求 Windows 10 1903+ / Windows 11、系统自带的 .NET Framework 4.8+ 和 Windows PowerShell 5.1。目标应用需自行安装；使用代理时另需已有的本地无认证 HTTP / Mixed 入口。

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\windows\build.ps1
```

输出 `dist/App Proxy.exe`，可单独复制到固定位置。无需安装器、管理员权限、SDK、Node.js 或 Python。EXE 未签名。版本与包名为 1.2.0，保留旧 EXE 名称和配置目录。

关闭窗口后继续驻留托盘；左键托盘图标打开应用库，右键提供各应用快捷操作。重复打开同一数据目录的 EXE 会唤回现有窗口。退出管理器不退出目标应用。

![应用库主窗口](images/windows/panel.jpg)

当前 Windows 外观按用户提供的 Claude Code 桌面截图调整：浅灰侧栏、白色内容区、灰色选中项、单色线条图标和底部圆角代理入口条，默认内容尺寸为 1000 × 620 逻辑像素。左侧提供添加应用、应用库、刷新状态、诊断与日志，设置固定在左下角。应用行保留两行信息和共享策略列；更多菜单可展开配置与验证详情。设置、应用编辑器和诊断窗口共享字体、间距与底部操作栏。系统深色主题与高对比度模式仍受支持。实现与验证见 [Claude Code 风格界面](plans/2026-11-30-claude-code-ui.md)。

策略选择器与行内动作由本程序绘制，展开的选项列表仍是系统菜单。EXE、标题栏、托盘与侧栏左上角统一使用用户提供的 [logo.png](../logo.png)，图案与背景保持原样；构建时分别从原图生成 16 / 20 / 24 / 32 / 48 / 64 / 256 多尺寸、32 位 Alpha 图标并嵌入 EXE。Windows 11 标题栏跟随内容表面配色，浅色模式为白色，并去掉彩色外边线；高对比度使用系统配色，Windows 10 保留系统原生外框。

文中的图片来自隔离示例数据的真实 WinForms 窗口，不是实际应用流量证据。

## 应用库与策略

1. 在应用行选择“直连”或“使用代理”。选择会保存策略，不会关闭现有应用。选择器可用 Tab 聚焦、方向键直接切换、Enter 或空格展开列表。
2. ChatGPT 留空入口时定向定位 Microsoft Store 安装包；Claude Code 留空时定向查找 Claude 桌面安装包或旧桌面安装目录。
3. 点击“添加应用”或更多菜单中的“编辑应用”，修改名称、适配方式、完整 EXE 路径和自动启动偏好。工作目录、启动参数默认收起，点击蓝色“更多”展开，再点“收起”折叠；已有值会保留并随应用一起保存。**每行一个参数，含空格无需外层引号**。
4. “从应用库移除”只删除管理关系，不卸载应用或终止进程。删除预置项后不会自动补回；允许空应用库。
5. 查看更多菜单中的“配置与验证详情”，了解入口、运行状态和启动记录。

![应用编辑器内容预览](images/windows/app-editor-content.png)

编辑窗口使用白底、浅灰圆角细边框；适配方式与策略菜单采用浅色底、白色选中项和灰色边线。展开后的选项：

![更多启动选项内容预览](images/windows/app-editor-expanded-content.png)

| 适配方式 | 支持范围 | 策略如何生效 |
| --- | --- | --- |
| ChatGPT · Microsoft Store | 定向包定位，或用户指定 EXE；代理参数与进程级变量 | 下次启动或“重启并应用” |
| Claude Code · 桌面 App | Claude 桌面安装包或 GUI `Claude.exe`；启动参数与进程级变量 | 下次启动或“重启并应用” |
| 支持代理变量的 EXE | 用户已确认支持 HTTP_PROXY / HTTPS_PROXY 的应用 | 下次启动；实际采用情况需验证 |
| 仅启动 EXE | 普通 EXE 启动入口 | 不提供代理适配，策略选择禁用 |

默认 Claude Code 按桌面 App 管理，提供“启动 / 显示 / 重启并应用”。默认定位不使用命令行 `claude`，显式入口需为 GUI 程序。

直连会从新建子进程环境中移除标准代理变量；ChatGPT 还会收到直接连接启动参数。这不覆盖应用自身持久配置，也不保证所有网络组件的最终路径。库外应用不受本工具配置影响。

## 代理入口、状态与重启

“设置”接受 `http://127.0.0.1:<端口>` 的无认证 HTTP / Mixed 入口，默认端口 7890。“检查入口”只检查 TCP 可连接性，并显示时间；不会将其标记为应用代理验证成功。直连启动不依赖这个端口。

![管理器设置](images/windows/settings.jpg)

| 界面状态 | 依据 / 下一步 |
| --- | --- |
| 未定位 | 设置或重新定位启动入口 |
| 未启动 | 运行状态；下次启动采用左侧策略列中的选择 |
| 运行中 · 启动配置未确认 | 检测到精确路径对应的进程，但没有匹配的管理器启动记录 |
| 已按配置启动 · 网络路径待验证 | PID、启动时间、路径、应用配置指纹相符；不证明实际流量 |
| 配置已更改 · 待重启应用 | 与启动记录相比，策略、代理端口、入口、参数或工作目录改变 |
| 两款默认 App 的操作 | 未运行时启动，运行时显示，配置变化后正常重启 |

代理模式重启先检查入口，再正常关闭应用；入口失败时保留旧进程。直连模式跳过端口检查。ChatGPT 若关闭窗口后仍驻留后台，管理器提示从应用自身菜单完全退出；不会强制结束进程。

ChatGPT 和 Claude Code 均支持正常重启。自定义 EXE 的重启针对匹配启动记录的进程。登录、聊天、上传及 Code 功能可在代理客户端中按操作检查。

## 本地配置与迁移

数据目录保持为 `%LOCALAPPDATA%\AppProxyAssistant\`：

- `settings.json`：schema 2 应用库与公共端口。
- `launches/<应用 ID>.json`：各条目的启动配置与进程身份。
- `assistant.log`：有限日志，约 1 MiB 轮转，保留两份旧日志，时间为 UTC。

1.0 配置在内存中迁移：保留旧端口、ChatGPT 原代理意图及自动启动偏好，新增 Claude Code 默认直连。加载不改原文件；首次保存前写入 `settings.json.v1-backup-*`。旧 `launch.json` 保留，但不作为新指纹模型的确认记录。

此前错误生成的默认 CLI 条目会改为 Claude 桌面适配器；首次保存前保留 `settings.json.claude-desktop-backup-*`，已删除的条目保持删除。

损坏或未来版本配置保留原文件并暂停自动启动；在设置中保存时可明确选择先备份再恢复。登录自启动和逐应用自动启动独立，默认关闭，迁移时保留已有选择。

管理器不修改系统代理、TUN、路由、DNS、应用文件或系统环境变量。诊断不输出用户填写的参数内容。旧版 `Launch-ChatGPT.cmd` / `.ps1` 仍默认使用代理；新 `-Direct` 参数显式选择直连。

![诊断与日志](images/windows/diagnostics.jpg)

## 开发验证

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\windows\tests\Run-Tests.ps1
```

测试使用项目构建目录中的模拟 EXE、独立配置和回环监听，不启动或关闭真实 ChatGPT / Claude Code，不注册登录自启动。报告与控件预览位于 `.build/windows/tests-*/`。更详细的源码职责见 [Windows 开发说明](../windows/README.md)。
