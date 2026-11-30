# Selective App Proxy Manager 1.2 for Windows

[简体中文](README.zh-CN.md)

A standalone native application library with tray shortcuts. New libraries contain ChatGPT and Claude Code, both direct. Entries are editable; installed software is not broadly scanned.

## Start

1. Extract the ZIP to a stable folder and open `App Proxy.exe`.
2. ChatGPT uses targeted Microsoft Store lookup. Claude Code uses targeted Claude desktop app lookup. Set an explicit EXE path when needed.
3. Select direct or proxy per app. Configure the loopback HTTP/Mixed port in settings, default `http://127.0.0.1:7890`.
4. Both default desktop apps apply changes on the next launch or normal restart.
5. Verify actual requests in your proxy client. Open ports and matching launch records are not proof of full traffic coverage.

The editor supports names, adapters, full EXE paths, working directories, one argument per line, and per-entry automatic launch. The default Claude Code entry is a desktop app with launch, show, and normal restart actions. Generic proxy-environment adaptation requires the target EXE to honor those variables.

Closing the window leaves the manager in the tray; quitting leaves applications running. Login startup and automatic app launch are independent and off by default. Restart uses a normal close. Migration preserves old proxy/startup intent and backs up the original before the first save.

Requires Windows 10 1903+ / Windows 11, .NET Framework 4.8+ and Windows PowerShell 5.1, included with supported Windows. No installer, SDK, Node.js, or Python is required. Install target applications and proxy clients separately. UI labels are Chinese.

## Files and data

The EXE is unsigned. `BUILD-INFO.json` records version, source commit, and dirty-tree status; `APP_SHA256SUMS.txt` hashes the EXE. Settings and bounded logs remain in `%LOCALAPPDATA%\AppProxyAssistant\`.

No proxy server, system proxy/TUN changes, routes, DNS changes, or global environment changes are supplied. Direct policy does not override app-owned persistent configuration. Disable login startup before moving the EXE. The MIT license is included.

[Full guide](https://github.com/bxzymy/chatgpt-app-proxy/blob/main/docs/windows.md) · [Source](https://github.com/bxzymy/chatgpt-app-proxy)
