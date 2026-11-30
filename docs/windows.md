# Selective App Proxy Manager 1.2 for Windows

[简体中文](windows.zh-CN.md) · [Project home](../README.md)

Version 1.2 adds an **editable application library and tray shortcuts**. A new library contains ChatGPT and Claude Code, both set to direct. Only configured entries are located; installed applications are not broadly scanned.

## Build and start

Requires Windows 10 1903+ / Windows 11, .NET Framework 4.8+ and Windows PowerShell 5.1. Install target apps separately. Proxy mode needs an existing unauthenticated HTTP/Mixed listener on loopback.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\windows\build.ps1
```

The unsigned `dist/App Proxy.exe` is a standalone native executable. No installer, administrator access, SDK, Node.js, or Python is needed. Version metadata is 1.2.0; the executable name and data directory remain compatible.

Closing the window leaves the manager in the tray. Left-click opens the library; right-click exposes application shortcuts. Opening the EXE again with the same data directory wakes the existing window. Quitting the manager leaves target applications running. Labels are currently Chinese.

![Application library](images/windows/panel.jpg)

The Windows appearance follows the user's Claude Code desktop reference: a light gray sidebar, white content area, gray selection, monochrome line icons, and a rounded proxy entry bar at the bottom. The default content size is 1000 × 620 logical pixels. Add application, Application library, Refresh status, and Diagnostics are in the sidebar, with Settings at the bottom. Application rows retain two lines and a shared policy column; details expand on demand. Settings, the application editor, and diagnostics share typography, spacing, and bottom action bars. System dark mode and high contrast remain supported. See the [Claude Code style implementation and validation](plans/2026-11-30-claude-code-ui.md).

The EXE, title bar, tray, and sidebar brand use the supplied [logo.png](../logo.png), preserving its artwork and background. Each 16 / 20 / 24 / 32 / 48 / 64 / 256 icon entry is generated directly from the source and embedded as a 32-bit-alpha resource. On Windows 11, the caption matches the content surface (white in light mode), with the colored outer border removed. High contrast uses system colors; Windows 10 retains the native system frame. The policy selector and row actions are drawn by this program; option lists remain native system menus.

Images render actual WinForms controls with isolated example data. They are previews, not evidence of real application traffic.

## Library and adapters

Add, edit, or remove entries. Names, adapter types, full EXE paths, working directories, arguments, policy, and automatic launch preferences are editable. Working directory and arguments are collapsed by default; use the blue More link to expand or collapse them. Their values are preserved and saved while hidden. Enter **one argument per line**, without wrapping an argument in extra quotes. Removing an entry does not uninstall or close the app; deleted defaults do not return, and an empty library remains empty.

| Adapter | Scope | Applying policy |
| --- | --- | --- |
| ChatGPT / Microsoft Store | Targeted package lookup or an explicit EXE; launch flags and process environment | Next launch or a normal restart |
| Claude Code desktop app | Targeted desktop package lookup or GUI `Claude.exe`; launch flags and process environment | Next launch or a normal restart |
| Proxy-environment EXE | An EXE you have confirmed honors HTTP_PROXY / HTTPS_PROXY | Next launch; actual traffic still needs verification |
| Launch-only EXE | Executable launch without proxy adaptation | Proxy selection is disabled |

Blank built-in paths trigger targeted desktop app lookup. The default Claude Code entry is a desktop app, with launch, show, and normal restart actions. Its explicit entry must be a GUI executable.

![Application editor content preview](images/windows/app-editor-content.png)

Fields use white surfaces and subtle gray rounded borders. Adapter and policy menus use a light background, white selected items, and gray borders. Expanded options:

![More launch options content preview](images/windows/app-editor-expanded-content.png)

Selecting direct or proxy **saves intent** without closing a running app. Direct mode clears standard proxy variables in the new child environment; ChatGPT also receives a direct-connection flag. App-owned persistent settings and native components can still affect routing.

## Endpoint and evidence

Settings accept `http://127.0.0.1:<port>`, default 7890. The endpoint check records TCP reachability and time, not application routing. Direct launches do not need a listening proxy.

![Manager settings](images/windows/settings.jpg)

Rows distinguish missing entry, stopped, externally running with unconfirmed configuration, launched with matching configuration, and changed configuration awaiting restart. `Stopped` reports only that the app is not running; the policy for its next launch is shown by the selector in the same row. A confirmed launch matches PID, start time, executable path, and a fingerprint of adapter, policy, endpoint when applicable, arguments, and working directory. Both default desktop apps expose pending restart when their launch configuration changes.

The details panel exposes the basis for status. No traffic verification is inferred from a launch or open port. Check login, chat, uploads, voice, and Code operations individually in your proxy client's connections view; its rules determine the final PROXY / DIRECT exit.

Proxy restart checks the endpoint before requesting a normal close. A failed check preserves the old process. Direct restart skips the endpoint check. ChatGPT versions that remain in the background must be quit through their own menu. Custom EXE restart requires a matching manager launch record and closes only that recorded process. Claude Code uses the same desktop lifecycle as ChatGPT.

## Configuration and migration

Data remains in `%LOCALAPPDATA%\AppProxyAssistant\`: schema 2 `settings.json`, per-entry `launches/<id>.json`, and bounded rotating `assistant.log` files. Logs omit user-entered argument contents and use UTC.

Version 1 configuration is migrated in memory, retaining the old port and ChatGPT proxy/automatic-launch intent. Claude Code is added as direct. The original file is preserved as `settings.json.v1-backup-*` before the first save. The old launch record remains on disk but is not evidence for the new fingerprint model. The mistakenly seeded default CLI entry is corrected to the desktop adapter, with the original retained as `settings.json.claude-desktop-backup-*` before the first save. Deleted entries remain deleted.

Unreadable or future-version settings remain intact; automatic launch pauses until explicit backup/recovery. Login startup and per-entry automatic launch are separate preferences, disabled by default. Existing preferences are retained during migration.

The manager does not change the system proxy, TUN, routes, DNS, app files, or global environment. Apps outside the library are untouched. The original ChatGPT script remains proxy-by-default; its new `-Direct` switch is explicit.

![Diagnostics](images/windows/diagnostics.jpg)

## Development

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\windows\tests\Run-Tests.ps1
```

Tests use isolated fixture executables and loopback listeners, never real ChatGPT/Claude Code lifecycle or login startup changes. Reports and native previews are under `.build/windows/tests-*/`. See [source responsibilities](../windows/README.md).
