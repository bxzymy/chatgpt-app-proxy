# Selective App Proxy Manager 1.2 · Windows

[English](README.md)

原生单文件应用库管理器，默认含 ChatGPT、Claude Code，均直连。用户可编辑、添加和移除条目，不扫描全部软件。

## 使用

1. 解压并将 `App Proxy.exe` 放在固定位置，双击打开应用库。
2. ChatGPT 定向查找 Microsoft Store 版，Claude Code 定向查找 Claude 桌面 App。未定位时设置 EXE 入口。
3. 在应用行选择“直连 / 使用代理”。代理入口在“设置”中填写，默认 `http://127.0.0.1:7890`。
4. ChatGPT 与 Claude Code 均在下次启动或“重启并应用”时采用策略。
5. 在代理客户端中验证真实请求。端口可连接、启动记录匹配都不代表全部流量已验证。

“添加应用 / 编辑应用”支持名称、适配方式、完整 EXE 路径、工作目录、每行一个参数和独立自动启动偏好。默认 Claude Code 按桌面 App 管理，提供启动、显示和正常重启。通用 EXE 只有在自身支持代理环境变量时才适用该适配器。

关闭窗口继续驻留托盘，退出管理器保留应用运行。登录自启动与逐应用自动启动独立，默认关闭。重启只请求正常关闭，不强制终止；旧配置迁移保留原意图，首次保存前备份。

要求 Windows 10 1903+ / Windows 11、系统自带 .NET Framework 4.8+ 和 Windows PowerShell 5.1。无安装器、SDK、Node.js 或 Python 依赖。目标应用和代理客户端由用户自行安装。

## 文件与数据

EXE 未签名。`BUILD-INFO.json` 记录版本、源码提交和工作区状态；`APP_SHA256SUMS.txt` 记录 EXE 哈希。配置与有限日志仍在 `%LOCALAPPDATA%\AppProxyAssistant\`。

本工具不提供代理服务器，不修改系统代理、TUN、路由、DNS 或系统环境变量。直连策略不覆盖应用自身持久代理配置。移动 EXE 前，请在设置中关闭登录自启动并退出管理器。许可证见 `LICENSE`。

[完整指南](https://github.com/bxzymy/chatgpt-app-proxy/blob/main/docs/windows.zh-CN.md) · [项目源码](https://github.com/bxzymy/chatgpt-app-proxy)
