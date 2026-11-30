# Native macOS menu bar assistant

[简体中文](macos.zh-CN.md) · [Project home](../README.md)

`App Proxy.app` saves independent proxy settings for multiple macOS applications, with native menu bar controls to launch, show, or gracefully restart each one. It uses existing HTTP/Mixed proxy listeners without changing the system proxy, enabling TUN, or modifying target applications.

Version 1.1 retains existing ChatGPT settings and adds an experimental Claude mode, generic Electron/Chromium mode, and environment-only mode. Manage up to 32 apps, each with its own endpoint, HTTPS test URL, and automatic launch preference. Routing depends on each application accepting the supplied flags or variables.

## Build and start

Requirements: macOS 13 or later, installed `.app` applications, and an existing HTTP/Mixed proxy listener such as `http://127.0.0.1:7890`.

From the repository root:

```bash
bash macos/build.sh
```

Double-click `dist/App Proxy.app`, then use its network icon in the menu bar. The built app includes Apple Silicon and Intel architectures. Building and running use macOS built-in tools; Xcode, Node.js, and Python are not required. Node.js is needed only for development tests.

Local builds are ad-hoc signed, not Apple-notarized. Move the app to a stable location before enabling launch at login.

## Configure and launch ChatGPT

1. Start your existing proxy client. Leave system proxy and TUN disabled.
2. Open the assistant's proxy settings and select ChatGPT.app.
3. Enter the actual HTTP/Mixed address and save.
4. Click the launch button. If ChatGPT is already running, the primary button shows its window; use More → Restart and apply proxy to apply the saved configuration.

Restart checks the proxy first, then requests a normal quit. It never force-kills the app. Changing the endpoint or launch mode requires a restart. Restarting one app leaves the others unchanged. Quitting an app does not trigger automatic relaunch; quitting the assistant leaves target apps running.

## Add another application

1. Click **Add application** at the top of the panel and choose an installed `.app`.
2. Review its name and suggested launch mode.
3. Enter its own HTTP/Mixed endpoint, for example port 7890 for ChatGPT and port 7891 for Claude. Your proxy client must actually provide those listeners or corresponding routing rules.
4. Review the HTTPS test URL and save. Switch between apps using the panel's selector.
5. Launch each app and verify its real traffic in your proxy client.

| Launch mode | Scope |
| --- | --- |
| ChatGPT | Existing Chromium flags plus scoped proxy environment variables. |
| Claude (experimental) | Chromium flags plus environment variables; real Claude features require individual verification. |
| Electron / Chromium (generic) | Available when framework metadata is detected. App-specific network components may ignore the flags. |
| Environment only | Supplies upper/lowercase proxy variables and loopback bypass entries without Chromium flags. Requires an application that honors those variables. |

Suggestions use executable names and framework metadata, which do not prove network compatibility. Apps that ignore these settings may connect directly. **More → Remove application configuration** removes only the assistant's entry and unused proxy profile, leaving the installed application and any running process intact. Duplicate paths, copies sharing a bundle identifier, and the helper itself cannot be added.

## Interface previews

These images render the version's real AppKit controls offscreen with isolated example data. They are interface previews, not desktop captures, and the displayed state is not evidence of your app's proxy routing.

![Native menu bar panel](images/macos/panel.png)

The selector switches the active application. The panel distinguishes stopped, launched with checked proxy arguments, external instances, and pending restarts. Environment-only launches have a separate “proxy launch requested” state: adoption of those variables remains unverified. Process records include the PID, launch time, path, and configuration identity to reject PID reuse.

![Proxy configuration and preferences](images/macos/settings.png)

Unauthenticated HTTP/Mixed endpoints are supported; SOCKS-only listeners, authenticated proxies, and proxy-node switching are not. Editing one application's endpoint preserves every other application's settings, including old shared profiles. Automatic target launch is configured per app. The panel's **Assistant settings** button manages login startup and the `⌃⌥⌘P` shortcut, including when no apps are configured. All are disabled by default. The shortcut needs Accessibility access and recognizes only that combination.

![Diagnostics and launcher logs](images/macos/diagnostics.png)

A TCP check only verifies that a port accepts connections. The manual HTTPS test sends an unauthenticated HEAD request through the active app's proxy to its saved test URL. Defaults are `https://chatgpt.com`, `https://claude.ai`, and `https://example.com` for generic modes. Custom HTTPS addresses cannot include credentials, query strings, or fragments. Results remain associated with their app when switching. A website response such as 403 can be an access policy response rather than a failed proxy connection.

Verify real chat, upload, voice, and other traffic in the proxy client's connection view. Startup flags and environment variables cannot enforce routing for components that ignore them.

## Data and development

Settings, backups, process records, and rotating assistant logs live in `~/Library/Application Support/AppProxyAssistant/`. Existing schema 1 configurations and ChatGPT launch records are retained without migration. The assistant does not store conversation content or complete app console output. Logs rotate at 1 MiB, retaining two older files. Unreadable or unsupported configurations are preserved rather than silently overwritten.

Source and tests live in [`macos/`](../macos/). See the [developer guide](../macos/README.zh-CN.md).

```bash
node --test macos/tests/core.test.js
# On macOS with loopback networking and WindowServer access:
node --test macos/tests/*.test.js
```

Integration tests use temporary fixture apps and loopback listeners to check concurrent independent endpoints, restart isolation, environment-only launches, app management, per-app diagnostics, and packaging. They do not control real ChatGPT or Claude, register login startup, or enable the shortcut. Fixture tests verify the helper's behavior, not third-party network compatibility. The root Windows launchers retain their existing behavior.

References: [Electron proxy switches](https://www.electronjs.org/docs/latest/api/command-line-switches#--proxy-serveraddressport), [libcurl proxy environment variables](https://curl.se/libcurl/c/libcurl-env.html).
