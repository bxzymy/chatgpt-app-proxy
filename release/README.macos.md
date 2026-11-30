# App Proxy for macOS

[简体中文](README.zh-CN.md)

This package contains a native menu bar assistant with independent proxy settings for multiple installed macOS applications. It uses your existing HTTP/Mixed proxy; it does not provide a proxy server or change the system proxy/TUN.

## Start

1. Extract the ZIP using Finder / Archive Utility.
2. Move `App Proxy.app` into `/Applications` or another stable folder.
3. Start your existing proxy client and open `App Proxy.app`.
4. Click the network menu bar icon. Configure the existing ChatGPT entry, or use **Add application** to select another `.app`, review its launch mode, and save its HTTP/Mixed address.
5. Switch applications using the selector and launch each one separately. For example, use port 7890 for ChatGPT and 7891 for Claude if your proxy client provides both listeners. Verify actual requests in the proxy client; restart the selected app to apply changed settings.

Requirements: macOS 13+ for the assistant, compatible installed `.app` applications, and an HTTP/Mixed listener. The app includes Apple Silicon and Intel executable slices. No Xcode, Node.js, Python, or installer is required. The interface currently uses Chinese labels.

This build is ad-hoc signed, without an Apple Developer ID or Apple notarization. If the first launch is blocked, verify that the package came from this project, then follow **System Settings → Privacy & Security → Open Anyway**. See [Apple's instructions](https://support.apple.com/en-us/102445). The assistant does not disable Gatekeeper or remove quarantine automatically.

## Behavior and data

The assistant uses a menu bar icon instead of a Dock icon. ChatGPT, experimental Claude, generic Electron/Chromium, and environment-only modes are available. Targets must honor the supplied flags or variables; generic modes do not force every application to use a proxy. Claude features require individual verification.

Each app has its own endpoint, HTTPS test URL, and automatic launch setting. **Assistant settings** manages shared login startup and the optional shortcut. All automatic startup and shortcut options are off by default. Restart requests a normal quit of the selected app. Quitting the assistant or removing a configuration leaves target apps running. Port checks and launch records do not verify all traffic. Existing ChatGPT settings are retained.

Settings, backups, and rotating logs live in `~/Library/Application Support/AppProxyAssistant/`. Disable login startup before moving/deleting the app. `BUILD-INFO.json` identifies the version and source commit. Archive hashes are in the release's `SHA256SUMS.txt`; the MIT license is in `LICENSE`.

[Full macOS guide](https://github.com/bxzymy/chatgpt-app-proxy/blob/main/docs/macos.md) · [Project source](https://github.com/bxzymy/chatgpt-app-proxy)
