# Selective App Proxy Manager

[English](README.md)

Windows 1.2 提供轻量应用库与托盘入口：默认包含 ChatGPT、Claude Code，均直连；用户可添加、编辑、移除应用，并为各应用选择显式代理。列表由用户维护，不扫描全部软件。macOS 保留已有菜单栏实现，以及 1.1 版本引入的逐应用设置。

核心原则：**显式代理优先、默认直连、无 TUN 依赖、可验证**。ChatGPT 和 Claude Code 均为默认桌面 App，支持启动、显示和正常重启；其他 EXE 可选择对应适配方式。

macOS 1.1 版支持为多个应用分别配置代理：ChatGPT、实验性 Claude、兼容的 Electron／Chromium 应用和仅环境变量启动方式。点击菜单栏面板的“添加应用…”开始配置，兼容性边界见 [macOS 指南](docs/macos.zh-CN.md)。

## 下载

打开 [GitHub Releases](https://github.com/bxzymy/chatgpt-app-proxy/releases)，选择与你的平台对应的发布包。如果尚无已公开版本，可使用下方的源码构建方法。

| 平台 | 发布包 | 日常启动入口 | 指南 |
| --- | --- | --- | --- |
| Windows | `AppProxy-<版本>-Windows.zip` | 原生托盘助手 `App Proxy.exe` | [Windows 指南](docs/windows.zh-CN.md) |
| macOS | `AppProxy-<版本>-macOS-universal.zip` | 原生菜单栏助手 `App Proxy.app` | [macOS 指南](docs/macos.zh-CN.md) |

每个包包含程序、中英文说明、MIT 许可证和版本／源码提交信息。两个 ZIP 的校验值见同一 Release 的 `SHA256SUMS.txt`。请下载发布附件中的平台 ZIP；GitHub 自动附带的 **Source code** 是源码归档，不包含构建好的程序。

Windows EXE 未签名；macOS 应用采用 ad-hoc 签名，未进行 Apple 公证。首次打开的处理方法见包内说明。当前源码版本为 1.2.0，见 [1.2 发布说明](docs/releases/v1.2.0.md) 与 [发布准备流程](docs/RELEASING.md)；这不表示远端 Release 已发布。

## 第一次使用

1. Windows 解压后将 `App Proxy.exe` 放在固定目录，打开应用库。安装你要使用的目标应用。
2. 默认条目为直连；ChatGPT 定向定位 Microsoft Store 版，Claude Code 定向定位 Claude 桌面 App。未定位时可设置完整 EXE 路径。
3. 需要代理时，在「设置」中填写已有 HTTP / Mixed 入口的本地端口，默认 `127.0.0.1:7890`，再选择该应用的「使用代理」。系统代理和 TUN 无需开启。
4. 两款默认桌面 App 均在下次启动或正常重启时应用策略。
5. 在代理客户端的「连接」页面验证真实请求与规则命中。端口检查和启动记录不代表流量验证成功。

关闭窗口后继续在托盘驻留，退出管理器保留应用运行。登录自启动和逐应用自动启动独立，首次使用默认关闭；旧配置迁移保留已有偏好并在首次保存前备份。macOS 的安装与使用见 [macOS 指南](docs/macos.zh-CN.md)。

## 运行要求

| 平台 | 助手要求 |
| --- | --- |
| Windows | Windows 10 1903+ / Windows 11，系统自带的 .NET Framework 4.8+ 与 Windows PowerShell 5.1；目标应用另行安装。 |
| macOS | 助手要求 macOS 13+，并已安装兼容的 `.app`。助手本身包含 Apple Silicon 与 Intel 架构；各目标应用仍需满足其自身的硬件与系统要求。 |

日常无需安装器、管理员权限、.NET SDK、Xcode、Node.js 或 Python。界面目前为中文。使用代理时需要已有的无认证 HTTP / Mixed 入口，本项目不提供代理服务器；Windows 直连启动不依赖此入口。

## 界面预览

| Windows 托盘面板 | macOS 菜单栏面板 |
| --- | --- |
| ![Windows 原生面板](docs/images/windows/panel.jpg) | ![macOS 原生面板](docs/images/macos/panel.png) |

图片使用隔离示例数据。设置与诊断窗口见各平台指南。

## 从源码构建

Windows 在仓库根目录执行：

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\windows\build.ps1
```

生成 `dist/App Proxy.exe`。构建使用系统内置 C# 编译器；PowerShell 启动脚本已嵌入，日常可单独复制这一个 EXE。

macOS 在仓库根目录执行：

```bash
bash macos/build.sh
```

生成 `dist/App Proxy.app`。构建使用 macOS 自带的 `osacompile`、AppKit/JXA 和 ad-hoc 签名。源码分别位于 [`windows/`](windows/) 和 [`macos/`](macos/)，版本统一读取根目录 [`VERSION`](VERSION)。

## 原有 Windows 脚本入口

仍可使用 [`Launch-ChatGPT.cmd`](Launch-ChatGPT.cmd) / [`Launch-ChatGPT.ps1`](Launch-ChatGPT.ps1)。完全退出 ChatGPT 后双击 `.cmd`，或在命令行指定端口：

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Launch-ChatGPT.ps1 -Port 7897
```

脚本的可选参数 `-ForceRestart` 会强制关闭已有进程，可能丢失未保存的工作。原生助手的普通重启不使用此参数。

## 代理原理与排查

```text
ChatGPT 启动参数 / 进程级代理环境变量
    -> 已有 HTTP / Mixed 监听入口
    -> Clash / Mihomo 规则匹配
    -> PROXY 或 DIRECT
```

规则处理已经进入代理的流量。启动参数与环境变量无法强制不支持这些设置的原生组件走代理。端口可连接、启动记录与进程匹配，都不等于全部流量已走代理；登录、聊天、上传、语音等功能应分别验证。

- **端口不可用**：启动代理客户端，并核对实际 HTTP / Mixed 端口。
- **找不到应用**：先安装官方应用，本项目不安装 ChatGPT。
- **配置已更改**：从助手请求重启，以尝试应用新配置。
- **应用能启动但无法联网**：检查代理客户端的连接页面。Windows MSIX 更新可能改变激活方式，包上下文启动回退取决于具体版本。

详见 [Clash 规则示例](docs/clash-rules.md)、[Windows 指南](docs/windows.zh-CN.md) 与 [macOS 指南](docs/macos.zh-CN.md)。

## 开发验证

```powershell
# Windows：构建与隔离模拟应用／原生控件测试
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\windows\tests\Run-Tests.ps1
```

```bash
# 模型测试可跨平台执行；完整原生测试需要 macOS
node --test macos/tests/core.test.js
node --test macos/tests/*.test.js
```

GitHub Actions 在两端原生系统上准备发布包，操作见 [发布准备流程](docs/RELEASING.md)。测试只使用隔离模拟应用和回环监听，不关闭或重启真实 ChatGPT，也不注册登录自启动。

## 安全与隐私

助手不修改系统代理、开启 TUN、安装驱动、注入 DLL、修改 ChatGPT 或收集遥测。Windows 代理变量只作用于后台助手进程及其子进程，`ExecutionPolicy Bypass` 仅影响 PowerShell 子进程。登录自启动仅在设置中明确勾选并保存后注册。

设置与轮转日志保存在本机：Windows 为 `%LOCALAPPDATA%\AppProxyAssistant\`，macOS 为 `~/Library/Application Support/AppProxyAssistant/`。不要公开代理订阅、节点凭据、账户令牌或私人日志。

## 许可证

[MIT](LICENSE)。
