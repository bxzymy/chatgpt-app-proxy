# Selective App Proxy Manager

[简体中文](README.zh-CN.md)

Windows 1.2 offers a lightweight editable application library and tray shortcuts. New libraries contain ChatGPT and Claude Code, both direct; configure explicit proxy policy per app without broadly scanning installed software. macOS retains its existing menu bar implementation and the per-application settings introduced in version 1.1.

Principles: **explicit proxy first, direct by default, no TUN dependency, verifiable status**. ChatGPT and Claude Code are default desktop apps with launch, show, and normal restart actions; generic EXEs use the appropriate adapter.

On macOS, version 1.1 adds independent proxy settings for multiple applications: ChatGPT, experimental Claude, compatible Electron/Chromium apps, and environment-only launches. Use **Add application** in the menu bar panel; see the [macOS guide](docs/macos.md) for compatibility limits.

## Download

Download [v1.2.0 from GitHub Releases](https://github.com/bxzymy/chatgpt-app-proxy/releases/tag/v1.2.0), choosing the package for your platform.

| Platform | Release package | Daily entry point | Guide |
| --- | --- | --- | --- |
| Windows | [AppProxy-1.2.0-Windows.zip](https://github.com/bxzymy/chatgpt-app-proxy/releases/download/v1.2.0/AppProxy-1.2.0-Windows.zip) | Native tray assistant `App Proxy.exe` | [Windows guide](docs/windows.md) |
| macOS | [AppProxy-1.2.0-macOS-universal.zip](https://github.com/bxzymy/chatgpt-app-proxy/releases/download/v1.2.0/AppProxy-1.2.0-macOS-universal.zip) | Native menu bar assistant `App Proxy.app` | [macOS guide](docs/macos.md) |

Each package includes the application, English and Chinese instructions, the MIT license, and source/version metadata. `SHA256SUMS.txt` accompanies the two ZIPs. Download a platform ZIP from release assets; GitHub's automatic **Source code** archives contain source rather than a built app.

Windows builds are unsigned. macOS builds use ad-hoc signing without Apple notarization; the package instructions cover first-open handling. See [release notes](docs/releases/v1.2.0.md), [SHA-256 checksums](https://github.com/bxzymy/chatgpt-app-proxy/releases/download/v1.2.0/SHA256SUMS.txt), and [release preparation](docs/RELEASING.md).

## TUN mode, Proxifier, or this application?

TUN is a networking mode rather than one product; its column below uses Mihomo as the example. Proxifier refers to its documented Windows v4 behavior. This application's Windows 1.2 library and existing macOS settings are described separately in the platform guides.

| Aspect | TUN mode (Mihomo example) | Proxifier (Windows v4) | Selective App Proxy Manager |
| --- | --- | --- | --- |
| How traffic enters a proxy | Virtual network interface and routing into the proxy core | Transparently redirects application TCP connections | Starts the selected app with its supported proxy arguments or process environment |
| App must support explicit proxy settings | No, for traffic routed into TUN | No, for supported TCP connections | Yes; support depends on the app and adapter |
| Selection and rules | Routed interfaces/addresses plus the client's routing rules; can cover broad system traffic | Rules by application, destination host/IP, and port; proxy, chain, direct, or block | User-maintained app library; Windows offers direct/proxy startup policy, with new entries direct by default |
| TCP / UDP / QUIC | TCP and UDP handling depends on the stack and outbound proxy | TCP proxification; not a general UDP/QUIC tunnel | Follows the app's proxy implementation; no transparent UDP/QUIC capture |
| System integration | Virtual interface; automatic routing and DNS interception are configurable | Own connection interception engine; installation/permissions depend on edition | No TUN, network driver, system proxy, route, or system DNS changes; no administrator access required to run |
| DNS | Configurable DNS handling/interception in the core | Local or proxy-side hostname resolution, with exclusions | DNS behavior follows the app and upstream proxy; this app does not manage system DNS |
| Proxy selection | Client/core chooses outbound nodes and routing | Proxies and proxy chains selected by rules | Reuses an existing HTTP/Mixed endpoint; node selection and destination routing stay upstream |
| Cost / distribution | Depends on the chosen client/core | Commercial license after its trial; Standard and Portable editions | MIT-licensed source; single-file Windows EXE and native macOS app |
| Useful when | You need traffic coverage beyond apps that honor explicit proxies | You need application/destination rules for TCP apps without proxy support | You want a small app list, launch/restart actions, and explicit proxy configuration for compatible apps |

References: [Mihomo TUN options](https://wiki.metacubex.one/config/inbound/tun/), [Proxifier connections and installation](https://www.proxifier.com/features.html), [rules](https://www.proxifier.com/docs/win-v4/rules.html), [DNS](https://www.proxifier.com/docs/win-v4/dns.html), and [licensing](https://www.proxifier.com/docs/win-v4/trial.html). Choosing proxy in this app connects a compatible app to the configured endpoint; that endpoint's rules still choose the final proxy/direct exit.

## Quick start

1. On Windows, extract the ZIP to a stable folder, open `App Proxy.exe`, and install the target applications you want to use.
2. Default entries use direct policy. ChatGPT uses targeted Microsoft Store lookup; Claude Code uses targeted Claude desktop app lookup. Set an explicit EXE path when needed.
3. For proxy use, configure your existing HTTP/Mixed loopback listener in settings, default `127.0.0.1:7890`, then select proxy for that app. System proxy and TUN are not required.
4. Both default desktop apps apply policy on the next launch or normal restart.
5. Verify actual requests and rule matches in your proxy client's **Connections** view. An open port or launch record is not a traffic verification result.

Closing the window leaves the manager in the tray; quitting leaves applications running. Login startup and per-entry automatic launch are separate and off for new profiles. Migration preserves existing intent and backs up the original on first save. For macOS, follow the [macOS guide](docs/macos.md).

## Requirements

| Platform | Assistant requirements |
| --- | --- |
| Windows | Windows 10 1903+ / Windows 11, .NET Framework 4.8+ and Windows PowerShell 5.1 (included); install target applications separately. |
| macOS | macOS 13+ for the assistant and a compatible installed `.app`. The assistant bundle includes Apple Silicon and Intel executable slices; each target application's own hardware/OS requirements still apply. |

Daily use does not require an installer, administrator access, a .NET SDK, Xcode, Node.js, or Python. Labels are Chinese. Proxy mode needs an existing unauthenticated HTTP/Mixed listener; Windows direct launches do not. This project does not supply proxy servers.

## Interface previews

| Windows tray panel | macOS menu bar panel |
| --- | --- |
| ![Native Windows panel](docs/images/windows/panel.jpg) | ![Native macOS panel](docs/images/macos/panel.png) |

Previews use isolated example data. Settings and diagnostics previews are in the platform guides.

## Build from source

Windows, from the repository root:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\windows\build.ps1
```

Open `dist/App Proxy.exe`. The build uses the Windows built-in C# compiler; the PowerShell launch script is embedded, so the EXE can be copied on its own.

macOS, from the repository root:

```bash
bash macos/build.sh
```

Open `dist/App Proxy.app`. The build uses macOS built-in `osacompile`, AppKit/JXA, and ad-hoc signing. Native sources live in [`windows/`](windows/) and [`macos/`](macos/); both read the root [`VERSION`](VERSION).

## Original Windows script entry point

The original [`Launch-ChatGPT.cmd`](Launch-ChatGPT.cmd) / [`Launch-ChatGPT.ps1`](Launch-ChatGPT.ps1) remains available. Completely quit ChatGPT, then double-click the `.cmd`, or specify a port:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Launch-ChatGPT.ps1 -Port 7897
```

The script's optional `-ForceRestart` forcibly closes existing processes and can discard unsaved work. The native assistant's ordinary restart does not use this option.

## Proxy behavior and troubleshooting

```text
ChatGPT startup arguments / process-scoped proxy environment
    -> existing HTTP/Mixed listener
    -> Clash / Mihomo rules
    -> PROXY or DIRECT
```

Rules apply to traffic that actually enters the proxy. Startup parameters and environment variables cannot enforce routing for native components that ignore them. A reachable port or matching process record does not establish that all app traffic uses the proxy. Verify login, chat, uploads, voice, and other features separately.

- **Port unavailable:** start the proxy client and check its actual HTTP/Mixed port.
- **App not found:** install the official app; this project does not install ChatGPT.
- **Configuration changed:** restart ChatGPT through the assistant to attempt applying it.
- **App starts but does not connect:** inspect the proxy client's connection view. Windows MSIX activation can change between app releases; the package-context fallback is version dependent.

See [Clash rule examples](docs/clash-rules.md) and the [Windows](docs/windows.md) / [macOS](docs/macos.md) guides for details.

## Development checks

```powershell
# On Windows: build plus isolated fixture/native-control tests
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\windows\tests\Run-Tests.ps1
```

```bash
# Model tests also run outside macOS; full native tests require macOS
node --test macos/tests/core.test.js
node --test macos/tests/*.test.js
```

GitHub Actions prepares both release ZIPs on their native systems. See [release preparation](docs/RELEASING.md). Tests use isolated fixture apps and loopback listeners; they do not close/restart real ChatGPT or register login startup.

## Security and privacy

The assistants do not modify the system proxy, enable TUN, install drivers, inject DLLs, modify ChatGPT, or collect telemetry. Windows proxy variables apply only to the helper and its children; `ExecutionPolicy Bypass` applies only to the child PowerShell process. Login startup is registered only when explicitly selected in settings.

Settings and rotating logs remain local: `%LOCALAPPDATA%\AppProxyAssistant\` on Windows and `~/Library/Application Support/AppProxyAssistant/` on macOS. Never publish proxy subscriptions, node credentials, account tokens, or private logs.

## License

[MIT](LICENSE).
