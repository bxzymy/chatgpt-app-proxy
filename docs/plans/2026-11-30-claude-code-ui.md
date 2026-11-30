# Claude Code 风格 Windows 界面 Implementation Plan

> **For Claude:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task.

**Goal:** 按用户提供的 Claude Code 桌面截图重做 Windows 管理器整体外观。

**Architecture:** 保留 WinForms 与现有应用库、托盘、配置和进程服务。UI 采用浅灰侧栏、白色主区、灰色选中项、单色线条图标和底部圆角代理入口条；共享字体、按钮及表单样式覆盖主窗口、应用编辑器、设置与诊断。用户已明确要求实施，直接在当前工作区完成，不提交已有的混合改动。

**Tech Stack:** C# 5 / .NET Framework 4.8 / WinForms / PowerShell 5.1。

---

### Task 1: 共享视觉与主窗口

**Files:** Modify `windows/ProxyAssistant/UI.cs`, `windows/ProxyAssistant/ManagerContext.cs`。

1. 调整字体、暖中性调色板、按钮与选择器；保持系统深色及高对比度适配。
2. 使用原生绘图绘制导航图标，创建固定宽度侧栏和可调整大小的白色内容区。
3. 将添加、刷新、诊断、设置接回原事件；应用库沿用两行应用行与现有策略语义。
4. 将公共代理入口移至底部圆角操作条，错误和操作通知靠近相关区域。

### Task 2: 对话框与回归验证

**Files:** Modify `windows/ProxyAssistant/UI.cs`, `windows/tests/AssistantTests.cs`。

1. 编辑器、设置、诊断统一留白、单色按钮、细边界和底部操作栏。
2. 复用并扩展原生渲染 fixture：默认、空库、详情、最小窗口、长名称、错误、待重启、忙碌和 DPI 缩放。
3. Run `powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\windows\build.ps1`，预期成功。
4. Run `powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\windows\tests\Run-Tests.ps1 -SkipBuild`，预期全部隔离测试通过。
5. 查看实际渲染图片，并使用 computer-use 对隔离实例检查导航、菜单和键盘焦点；不对真实应用执行生命周期操作。

### Task 3: 文档与交付

**Files:** Modify `docs/windows.zh-CN.md`, `docs/windows.md`, `docs/images/windows/*.png`。

1. 更新 Windows 布局说明与四张示例数据截图。
2. 检查差异、引用和构建产物，交付 `dist/App Proxy.exe` 与可见预览。
3. 记录实际验证结果，区分原生渲染、隔离模拟进程与真实应用网络验证。

## 已完成的实现

- 主窗口默认内容尺寸 1000 × 620 逻辑像素；216 px 浅灰侧栏与白色内容区分隔。添加应用、应用库、刷新状态、诊断与日志位于侧栏，设置固定在底部。
- 应用库保留 72 px 两行应用行、原策略选择和状态语义。底部代理入口使用 16 px 圆角容器与中性实心“检查入口”按钮；普通按钮 8 px、选择器 7 px 圆角。
- 字体来自共享 `UiFonts`，主文字、辅助文字与标题分别使用 10 / 9 / 20 pt。线条图标直接用 GDI+ 绘制；原多尺寸应用图标保持原样。
- 设置、应用编辑器、诊断共享白色表面、留白与固定底部操作栏。诊断默认聚焦“刷新日志”，避免把整段诊断文本选成蓝色。
- 修复实际操作发现的菜单释放问题：策略菜单与“更多”菜单由所属控件持有，到控件销毁时释放，避免在 `Closed` 事件里释放仍在处理选择的菜单。选择器同时支持方向键、Enter、空格、Alt+Down 和 F4。
- `AssistantTests.exe` 增加 `--ui-preview` 工作台，所有操作仅使用内存示例数据，不接入应用后台服务。

## 验证结果（2026-11-30）

| 检查 | 结果 |
| --- | --- |
| 系统 C# 编译器、`/warnaserror+` 构建 | 通过；`dist/App Proxy.exe` 为 159,744 字节 |
| Windows 完整隔离回归 | 23 组通过，0 失败；菜单修复后的记录位于 `.build/windows/tests-c5d53da48fb548279e728fa5cb6f6f6f/` |
| 最终原生渲染回归 | 通过；记录位于 `.build/windows/tests-e2dd31d4ac1344179ed17406cb3276ff/` |
| 布局与状态 | 默认、空库、详情、最小窗口、忙碌、待重启、不支持适配器、18 项滚动列表、长名称与错误均检查 |
| 缩放预览 | 当前桌面 DPI 下额外按 125 / 150 / 200% 缩放控件几何并逐张查看；不是切换系统 DPI 的跨屏实测 |
| 实际原生窗口操作 | computer-use 验证策略菜单展开、方向键与 Enter 提交、Tab 可见焦点、“更多”详情展开、侧栏设置、Esc 取消和添加窗口固定操作栏 |
| 差异检查 | `git diff --check` 通过 |

完整测试需要只读检查登录自启动注册表，因沙箱限制在沙箱外运行；隔离测试确认登录自启动保持原值。系统深色主题与高对比度分支继续使用共享调色板与系统颜色，本轮未切换用户系统主题。文档四张截图来自最终的原生控件离屏渲染，均带示例数据；本轮没有真实应用网络验收，也没有提交或发布。

## 后续调整：白色外框与用户图标

同日，用户要求“去掉外边框颜色，同内部一样保持白色”，并指定根目录 `logo.png` 作为应用图标。

- `AssistantForm` 统一主窗口、编辑器、设置与诊断的窗口配色。Windows 11 通过 `DWMWA_CAPTION_COLOR` 匹配内容表面，`DWMWA_BORDER_COLOR = DWMWA_COLOR_NONE` 去掉彩色边线，并在窗口创建、激活/失焦及主题消息后重新应用。原生标题栏按钮、系统菜单、拖动、缩放与最大化保持系统实现。
- 高对比度恢复系统配色；Windows 10 对不支持的配色属性保留原生窗口。接口支持范围依据 [Microsoft 的 DWMWINDOWATTRIBUTE 文档](https://learn.microsoft.com/en-us/windows/win32/api/dwmapi/ne-dwmapi-dwmwindowattribute)。
- `Create-Icon.cs` 从用户 PNG 分别生成 16 / 20 / 24 / 32 / 48 / 64 / 256 七项图标；图案、颜色与白色背景均保持原样。每个尺寸独立采样原始 PNG，不从中间图标连续缩小。ICO 全部为 32 bpp；小尺寸为 DIB，256 为 PNG。
- 构建嵌入共享 `AppProxy.Icon.ico`。EXE、各窗口、托盘与侧栏左上角使用同一来源；托盘按 `SystemInformation.SmallIconSize` 选择图标资源并在退出时释放。分发仍只需 EXE，`logo.png` 仅在构建时使用。
- 原生渲染测试增加 DWM 属性实读断言；测试程序也嵌入完整 ICO，避免经 Shell 提取丢失多尺寸条目。
- `DrawToBitmap` 会画出经典系统外框，不能代表 DWM 合成后的外观；本次主窗口文档预览改用实际窗口捕获。

本次构建输出为 259,584 字节。第一轮完整隔离回归 23 组通过，0 失败（`.build/windows/tests-ad641b161f834d2184ba6f0f77ffd8b1/`）；托盘尺寸选择调整后的最终回归与实际窗口检查继续记录如下。

- 最终完整回归：23 组通过、0 失败，记录位于 `.build/windows/tests-cf23075d34764eb29145aa3ae198cc97/`。中间一轮暴露测试采集文件晚于窗口创建的时序问题；采集断言现在最多等待 3 秒并核对启动 PID，避免文件尚未写入或重启后读到旧进程数据。此修复只影响测试。
- 实际窗口：computer-use 检查了白色标题栏、新图标、最大化/还原、设置模态窗口的激活/失焦和取消返回，以及添加、诊断窗口的共享外观。
- `docs/images/windows/{panel,settings,app-editor,diagnostics}.jpg` 为原始真实窗口捕获，包含隔离示例数据；指南已改为引用这些图片。旧 PNG 保留为上一轮离屏预览。
- 最终 EXE 内的共享 ICO 实读为 7 个图像条目；逐项尺寸为 16 / 20 / 24 / 32 / 48 / 64 / 256，全部 32 bpp。未修改用户的源 PNG。

## 后续调整：表单浅边框与折叠更多选项

用户提供添加应用、适配器菜单及浅色设置参考图，要求减弱边框，默认隐藏工作目录和启动参数，通过蓝色“更多”展开。

实施步骤：

1. 在原生 TextBox 外使用统一的圆角浅灰边框，保留原生文本编辑、光标、选取与无障碍能力；输入框与选择器保持相同高度，悬停和聚焦使用灰色边界。
2. 策略/适配方式菜单使用浅色背景、灰色细外框和白色选中项，移除系统蓝色勾选块及浓重边框；继续使用原生菜单的键盘和无障碍操作。
3. 将工作目录、启动参数放入默认折叠的区域，蓝色“更多”支持展开/收起；内容保存在控件中，折叠不清空，也不影响保存已有值。窗口随展开内容增加高度，屏幕不足时滚动。
4. 验证默认折叠、展开/收起、隐藏字段保存、菜单实际选中/键盘操作、不同缩放和长文本，再构建单文件 EXE 并更新编辑窗口预览。

实现与验证：

- `InputFrame` 包装原生 TextBox，去掉其深色原生边框，以白底、7 px 圆角和浅灰细线绘制外观；输入框与选择器均为 32 px 逻辑高度。悬停和焦点使用灰色边线，保留原生选字、光标、IME 和无障碍文本编辑。
- `SelectionMenuRenderer` 使用浅灰底、白色选中项、灰色细边线与单色勾选；菜单无重阴影、无蓝色勾选块，并按选择器及文字宽度设置弹出尺寸。高对比度使用系统绘制。
- 工作目录和启动参数默认隐藏；“更多 ▾ / 收起 ▴”使用独立蓝色链接。展开时增加窗口高度，屏幕不足时通过内容宿主滚动；收起恢复原高度，文本始终保留。新增隔离测试验证了隐藏字段保存，不接入应用后台。
- 修正选择器的 F4 处理，保留 Alt+F4 的系统关闭行为。
- 最终完整隔离回归：24 组通过、0 失败，记录位于 `.build/windows/tests-dc5832553a054f49a81fe398782c4e51/`；最终内容预览渲染通过，记录位于 `.build/windows/tests-77e59ed374e24df990ed9c11c8022e89/`。
- 原生渲染检查覆盖默认折叠、展开及 125 / 150% 额外几何缩放；实际窗口已查看默认折叠界面和浅色菜单，并确认 Escape 能关闭菜单。后续实际预览窗口已关闭，最终菜单宽度与 Alt+F4 调整以代码、编译和隔离检查为依据。
- 指南中的 `app-editor-content.png`、`app-editor-expanded-content.png` 是原生控件内容区域预览，不包含系统标题栏，使用隔离示例数据。
- 当前 `dist/App Proxy.exe` 被运行中的旧管理器占用，最终构建交付于 `dist/updated/App Proxy.exe`，264,704 字节；未关闭用户的管理器或受管应用。使用新版前先从托盘退出旧版，以免同一配置目录的单实例机制唤回旧进程。
- `git diff --check` 通过，`logo.png` 与网络、进程服务行为保持原样。
