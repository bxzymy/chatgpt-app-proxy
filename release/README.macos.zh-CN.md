# macOS 应用代理助手

[English](README.md)

这是为多个已安装的 macOS 应用分别保存代理配置的原生菜单栏助手，使用你已有的 HTTP / Mixed 代理。

## 使用方法

1. 用 Finder / 归档实用工具解压 ZIP。
2. 把 `App Proxy.app` 放进「应用程序」或其他固定目录。
3. 启动已有的代理客户端，打开 `App Proxy.app`。
4. 点击菜单栏网络图标，配置原有 ChatGPT 条目，或通过“添加应用…”选择其他 `.app`，检查启动方式并保存其专用 HTTP / Mixed 地址。
5. 从顶部选择器切换并分别启动应用。例如 ChatGPT 使用端口 7890、Claude 使用端口 7891，前提是代理客户端实际提供这些入口。在客户端连接页面核对真实请求，修改配置后重启所选应用。

助手要求 macOS 13+、已安装的兼容 `.app` 应用，以及 HTTP / Mixed 监听入口。程序包含 Apple Silicon 和 Intel 两种架构，不需要安装 Xcode、Node.js、Python 或安装器。

本构建采用 ad-hoc 签名，没有 Apple Developer ID 签名与 Apple 公证。首次打开如被系统阻止，请确认发布包来自本项目后，在「系统设置 → 隐私与安全性 → 仍要打开」中按系统提示操作，参见 [Apple 官方说明](https://support.apple.com/en-us/102445)。助手不会自动关闭 Gatekeeper 或移除隔离属性。

## 行为与本地数据

助手只在菜单栏驻留，不占用 Dock 图标。可选择 ChatGPT、Claude（实验性）、通用 Electron／Chromium 或仅环境变量方式。目标应用必须接受传入的参数或变量；通用方式不能强制任意应用走代理，Claude 各项功能的兼容性仍需验证。

每个应用有独立的代理入口、HTTPS 测试地址和自动启动选项；“助手设置”管理共用的登录启动和快捷键，默认均关闭。重启仅请求所选应用正常退出；退出助手或移除配置后，目标应用继续运行。端口连通和启动记录不等于所有流量已走代理。原有 ChatGPT 配置继续保留。助手不提供代理服务器，不修改系统代理或 TUN。

设置、备份和轮转日志位于 `~/Library/Application Support/AppProxyAssistant/`。移动或删除应用前请先关闭登录自启动。`BUILD-INFO.json` 记录版本与源码提交，整体发布包校验值见 Release 的 `SHA256SUMS.txt`，MIT 许可证见随附 `LICENSE`。

[完整 macOS 指南](https://github.com/bxzymy/chatgpt-app-proxy/blob/main/docs/macos.zh-CN.md) · [项目源码](https://github.com/bxzymy/chatgpt-app-proxy)
