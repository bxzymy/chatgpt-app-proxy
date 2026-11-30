# Windows manager development · 1.2

User guides: [简体中文](../docs/windows.zh-CN.md) · [English](../docs/windows.md).

The Windows manager targets C# 5 / .NET Framework 4.8 / WinForms, built with the Windows compiler. It remains a single EXE with no NuGet, SDK, browser engine, service, installer, Node.js, or Python runtime dependency.

| File | Responsibility |
| --- | --- |
| `ProxyAssistant/Core.cs` | Schema 2 settings, schema 1 migration with first-save backup, atomic persistence, legacy process identity, bounded logs. |
| `ProxyAssistant/Library.cs` | Editable entries, adapter capabilities, defaults, launch fingerprints, per-entry state, native argument quoting. |
| `ProxyAssistant/Services.cs` | Hidden PowerShell helper, targeted ChatGPT package discovery, canonical executable paths, exact process identity, normal lifecycle, single instance, opt-in login startup. |
| `ProxyAssistant/AppServices.cs` | Managed adapter interface, desktop app/EXE launch, child-only proxy environment, restart preflight and owned-process closure, per-entry launch storage. |
| `ProxyAssistant/UI.cs` | DPI-aware native library rows, editor, settings, details, diagnostics; Windows theme/high-contrast colors. |
| `ProxyAssistant/ManagerContext.cs` | Async operations, persistence, targeted refresh, tray menu, independent startup preferences. |
| `ProxyAssistant/Program.cs` | GUI entry; `--background` and `--data-dir <directory>`. |
| `Create-Icon.cs` / `../logo.png` | Generate all seven icon sizes directly from the supplied PNG; embed the same ICO for the EXE, caption, tray, and sidebar. |
| `../Launch-ChatGPT.ps1` | Embedded launcher; original proxy defaults, read-only `-InspectOnly`, explicit `-Direct`, structured additional arguments and launch reports. |
| `tests/` | Configuration/library/state checks, hidden helper, loopback/fixture lifecycle, native rendering and tray event loop. |

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\windows\build.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\windows\tests\Run-Tests.ps1
```

Use `-BuildOutputDirectory <folder>` if the normal executable is open. `-Filter <test name fragment>` runs a focused test group while iterating; run the unfiltered suite before delivery. Tests require ordinary desktop access and read-only access to the current-user Run key to confirm it was not changed.

The application library is explicit. Default ChatGPT/Claude Code entries can be deleted without returning. Claude Code is a default desktop app, resolved from its MSIX package or known legacy desktop installation. No editable command goes through cmd.exe, and .cmd/.ps1/WSL launch entries are not executed. Both default desktop apps support launch, show, and normal restart. Generic EXE restart requires a matching launch record.

Tests create fixture EXEs inside a new `.build/windows/tests-*/` directory. Only those exact executable paths and identities may be cleaned up. Real ChatGPT/Claude Code lifecycle and login startup are never changed. Native previews use isolated example data and layout magnification; real traffic and mixed-monitor DPI behavior need separate validation.

Windows 11 caption/border colors are set per window using `DwmSetWindowAttribute`; Windows 10 keeps its standard frame, and high contrast keeps system colors. Rendering tests query the applied DWM attributes when supported. `DrawToBitmap` does not capture the DWM-composited frame: inspect an actual window when checking caption color. The isolated test workbench accepts `<test-directory> <fixture-exe> --ui-preview` and never connects UI actions to the real application backend.

Local packages preserve the binary filename `App Proxy.exe`, data folder `AppProxyAssistant`, and source-dirty metadata. macOS retains its existing ChatGPT-only implementation.
