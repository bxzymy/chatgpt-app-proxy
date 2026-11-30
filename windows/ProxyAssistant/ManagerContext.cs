using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AppProxyAssistant
{
    internal sealed class TrayContext : ApplicationContext
    {
        private readonly SettingsStore store;
        private readonly FileLog log;
        private readonly IManagedBackend backend;
        private readonly LaunchStore launches;
        private readonly LoginStartup login = new LoginStartup();
        private readonly SingleInstance instance;
        private readonly MainForm panel = new MainForm();
        private readonly NotifyIcon tray;
        private readonly System.Drawing.Icon trayIcon;
        private readonly ContextMenuStrip menu = new ContextMenuStrip();
        private readonly System.Windows.Forms.Timer timer;
        private readonly Control dispatcher = new Control();
        private readonly List<AppRuntime> runtimes = new List<AppRuntime>();
        private Settings settings;
        private bool busy, refreshing, exiting;
        private string operation, notice;
        private string portStatus = "尚未检查";
        private bool portError;

        public TrayContext(SettingsStore store, FileLog log, IManagedBackend backend, SingleInstance instance, bool background)
        {
            this.store = store; this.log = log; this.backend = backend; this.instance = instance; launches = new LaunchStore(store.DirectoryPath, log);
            settings = store.Load(); Reconcile();
            trayIcon = View.ApplicationIcon(Math.Max(16, SystemInformation.SmallIconSize.Width));
            tray = new NotifyIcon { Text = "应用代理管理器", Icon = trayIcon, ContextMenuStrip = menu, Visible = true };
            tray.MouseClick += delegate(object sender, MouseEventArgs args) { if (args.Button == MouseButtons.Left) ShowPanel(); }; tray.BalloonTipClicked += delegate { ShowPanel(); };
            menu.Opening += delegate { BuildMenu(); };
            panel.Add.Click += delegate { Edit(null); }; panel.Configure.Click += delegate { Configure(); }; panel.Check.Click += delegate { CheckProxy(); };
            panel.RefreshLink.Click += delegate { LocateAll(); }; panel.Diagnostics.Click += delegate { Diagnostics(); };
            panel.PrimaryRequested += Primary; panel.EditRequested += Edit; panel.RemoveRequested += Remove; panel.PolicyRequested += SetPolicy;
            panel.LocateRequested += Locate; panel.RestartRequested += Restart; panel.DetailRequested += delegate { Render(); };
            var handle = dispatcher.Handle;
            timer = new System.Windows.Forms.Timer { Interval = 3000 }; timer.Tick += delegate { if (instance.Wake.WaitOne(0)) ShowPanel(); RefreshProcesses(); }; timer.Start();
            Render(); if (!background) ShowPanel(); dispatcher.BeginInvoke(new Action(Initialize));
        }
        private void Reconcile()
        {
            var previous = new Dictionary<string, AppRuntime>(); foreach (var runtime in runtimes) previous.Add(runtime.App.id, runtime);
            runtimes.Clear();
            foreach (var app in settings.apps)
            {
                AppRuntime runtime;
                if (!previous.TryGetValue(app.id, out runtime)) runtime = new AppRuntime { App = app, Launch = launches.Load(app) };
                else { if (runtime.App.executable != app.executable || runtime.App.adapter != app.adapter) { runtime.Target = null; runtime.Located = false; runtime.Processes.Clear(); } runtime.App = app; }
                runtimes.Add(runtime);
            }
        }
        private AppRuntime Runtime(string id) { return runtimes.Find(value => value.App.id == id); }
        private void ShowPanel() { panel.Show(); if (panel.WindowState == FormWindowState.Minimized) panel.WindowState = FormWindowState.Normal; panel.Activate(); }
        private void Notify(string text) { tray.BalloonTipTitle = "应用代理管理器"; tray.BalloonTipText = text.Length > 240 ? text.Substring(0, 240) : text; tray.ShowBalloonTip(5000); }

        private async void Initialize()
        {
            await Run("正在定位应用库入口…", null, delegate { foreach (var runtime in runtimes) Resolve(runtime); });
            if (!store.CanSave || exiting) return;
            foreach (var runtime in runtimes.ToArray())
                if (runtime.App.autoLaunch && runtime.Target != null && runtime.Problem == null && runtime.Processes.Count == 0
                    && !(store.MigrationKind == "claude-desktop" && store.MigrationPending && runtime.App.id == "claude-code")) await LaunchOrShow(runtime, false);
        }
        private void Resolve(AppRuntime runtime)
        {
            runtime.Locating = true;
            try { runtime.Target = backend.Resolve(runtime.App); runtime.Processes = backend.Find(runtime.Target); runtime.Problem = null; }
            catch (Exception error) { runtime.Target = null; runtime.Processes.Clear(); runtime.Problem = CleanError(error); }
            finally { runtime.Locating = false; runtime.Located = true; }
        }
        private void Render()
        {
            if (exiting) return;
            string message = !store.CanSave ? "配置待恢复 · 打开设置" : busy ? operation : notice ?? (store.MigrationPending ? "旧版配置已读取" : "");
            panel.Render(settings, runtimes, busy || refreshing, store.CanSave, message, portStatus, portError);
        }
        private static string CleanError(Exception error)
        {
            string message = error.Message.Replace("\r\n", " ").Replace('\n', ' '); return message.Length > 400 ? message.Substring(0, 400) + "…" : message;
        }
        private async Task<bool> Run(string description, AppRuntime runtime, Action action)
        {
            if (busy || exiting) return false;
            while (refreshing && !exiting) await Task.Delay(25);
            if (busy || exiting) return false;
            busy = true; operation = description; notice = null; if (runtime != null) runtime.Problem = null; Render();
            bool completed = false;
            try
            {
                try { await Task.Run(action); completed = true; }
                catch (Exception error)
                {
                    string message = CleanError(error); if (runtime != null) runtime.Problem = message; else notice = message;
                    log.Write("Operation failed: " + message); if (!panel.Visible) Notify("操作未完成。点击通知查看应用库中的状态。");
                }
                if (runtime != null && runtime.Target != null)
                {
                    try { runtime.Processes = await Task.Run(delegate { return backend.Find(runtime.Target); }); }
                    catch (Exception error) { runtime.Problem = CleanError(error); completed = false; }
                }
            }
            finally { busy = false; Render(); }
            return completed;
        }
        private async void RefreshProcesses()
        {
            if (busy || refreshing || exiting) return;
            refreshing = true;
            try
            {
                await Task.Run(delegate
                {
                    foreach (var runtime in runtimes) if (runtime.Target != null)
                        try { runtime.Processes = backend.Find(runtime.Target); } catch (Exception error) { runtime.Problem = CleanError(error); }
                });
            }
            finally { refreshing = false; Render(); }
        }
        private async Task LaunchOrShow(AppRuntime runtime, bool allowShow)
        {
            await Run("正在处理 " + runtime.App.name + "…", runtime, delegate
            {
                Resolve(runtime); if (runtime.Target == null) throw new InvalidOperationException(runtime.Problem);
                if (allowShow && runtime.Processes.Count > 0) backend.Show(runtime);
                else { var launch = backend.Launch(runtime.App, runtime.Target, settings); runtime.Launch = launch; launches.Save(runtime.App, launch); log.Write("Application launched: " + runtime.App.id + "; policy=" + runtime.App.policy + "; traffic unverified."); }
            });
        }
        private async void Primary(string id)
        {
            if (busy || refreshing || !store.CanSave) return;
            var runtime = Runtime(id); if (runtime == null) return;
            if (runtime.Target == null) { Edit(id); return; }
            if (runtime.State(settings) == AppState.RestartRequired) { Restart(id); return; }
            await LaunchOrShow(runtime, true);
        }
        private async void Restart(string id)
        {
            if (busy || refreshing || !store.CanSave) return;
            var runtime = Runtime(id); if (runtime == null) return;
            await Run("正在正常重启 " + runtime.App.name + "…", runtime, delegate
            {
                Resolve(runtime); if (runtime.Target == null) throw new InvalidOperationException(runtime.Problem);
                var launch = new ManagedActions(backend).Restart(runtime, settings); runtime.Launch = launch; launches.Save(runtime.App, launch);
            });
        }
        private async void Locate(string id) { var runtime = Runtime(id); if (runtime != null) await Run("正在定位 " + runtime.App.name + "…", runtime, delegate { Resolve(runtime); }); }
        private async void LocateAll() { await Run("正在刷新应用库…", null, delegate { foreach (var runtime in runtimes) Resolve(runtime); }); }
        private async void CheckProxy()
        {
            if (busy || refreshing || exiting) return;
            int port = settings.port; portStatus = "正在检查本地端口…"; portError = false;
            bool success = await Run("正在检查代理入口…", null, delegate { backend.CheckProxy(port); }); if (exiting) return;
            portError = !success; portStatus = (success ? "本地端口可连接" : "本地端口不可连接") + " · " + DateTime.Now.ToString("HH:mm:ss"); Render();
        }
        private bool Save(Settings candidate)
        {
            try { store.Save(candidate); settings = candidate; Reconcile(); notice = "已保存 · 运行中应用在下次启动或重启时应用"; Render(); return true; }
            catch (Exception error) { notice = "保存失败：" + CleanError(error); Render(); return false; }
        }
        private void SetPolicy(string id, string policy)
        {
            if (busy || refreshing || !store.CanSave) { Render(); return; }
            var candidate = settings.Copy(); var app = candidate.apps.Find(value => value.id == id);
            if (app == null || app.policy == policy || (policy == ManagedApp.ProxyPolicy && !app.SupportsProxy)) { Render(); return; } app.policy = policy; Save(candidate);
        }
        private void Edit(string id)
        {
            if (busy || refreshing || !store.CanSave) return;
            var app = id == null ? new ManagedApp() : settings.apps.Find(value => value.id == id); if (app == null) return;
            using (var dialog = new AppEditorForm(app, id == null))
            {
                if (dialog.ShowDialog(panel.Visible ? panel : null) != DialogResult.OK) return;
                var candidate = settings.Copy(); int index = candidate.apps.FindIndex(value => value.id == id);
                if (index < 0) candidate.apps.Add(dialog.Selected); else candidate.apps[index] = dialog.Selected;
                if (Save(candidate)) Locate(dialog.Selected.id);
            }
        }
        private void Remove(string id)
        {
            if (busy || refreshing || !store.CanSave) return;
            var candidate = settings.Copy(); if (candidate.apps.RemoveAll(value => value.id == id) == 0) return;
            if (Save(candidate)) { notice = "已从应用库移除 · 应用及其运行进程保持不变"; Render(); }
        }
        private void Configure()
        {
            if (busy || refreshing) return;
            try
            {
                bool previousLogin = login.Enabled;
                using (var dialog = new SettingsForm(settings, previousLogin, !store.CanSave))
                {
                    if (dialog.ShowDialog(panel.Visible ? panel : null) != DialogResult.OK) return;
                    if (!store.CanSave && MessageBox.Show(panel, "原配置无法读取或版本较新。是否保留原文件副本，再保存当前设置？", "保留原配置", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                    var candidate = dialog.Selected; bool loginChanged = previousLogin != dialog.AtLogin.Checked;
                    try { if (loginChanged) login.Set(dialog.AtLogin.Checked); if (store.CanSave) store.Save(candidate); else store.BackupAndSave(candidate); }
                    catch { if (loginChanged) login.Set(previousLogin); throw; }
                    if (candidate.port != settings.port) { portStatus = "端口已变更 · 尚未检查"; portError = false; }
                    settings = candidate; Reconcile(); notice = "设置已保存"; Render();
                }
            }
            catch (Exception error) { notice = "设置保存失败：" + CleanError(error); Render(); }
        }
        private void BuildMenu()
        {
            while (menu.Items.Count != 0) { var item = menu.Items[0]; menu.Items.RemoveAt(0); item.Dispose(); }
            menu.Items.Add("打开应用库", null, delegate { ShowPanel(); });
            foreach (var runtime in runtimes)
            {
                string id = runtime.App.id; var item = new ToolStripMenuItem(runtime.App.name + " · " + runtime.App.PolicyText);
                item.DropDownItems.Add(runtime.PrimaryText(settings), null, delegate { Primary(id); }); item.DropDownItems.Add("编辑应用…", null, delegate { Edit(id); });
                item.Enabled = !busy && !refreshing && store.CanSave; menu.Items.Add(item);
            }
            menu.Items.Add(new ToolStripSeparator()); menu.Items.Add("检查代理入口", null, delegate { CheckProxy(); }).Enabled = !busy; menu.Items.Add("管理器设置…", null, delegate { Configure(); }).Enabled = !busy;
            menu.Items.Add("诊断与日志…", null, delegate { Diagnostics(); }); menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("退出管理器", null, delegate { if (!busy && !refreshing) ExitThread(); else Notify("正在处理操作，请稍候再退出。"); });
        }
        private string ReadDiagnostics()
        {
            var text = new StringBuilder("Selective App Proxy Manager 1.2\r\n"); text.AppendLine("代理入口：" + settings.Proxy); text.AppendLine("端口检查：" + portStatus); text.AppendLine("数据目录：" + store.DirectoryPath);
            if (!store.CanSave) text.AppendLine("配置已保留：" + store.Problem);
            foreach (var runtime in runtimes) { text.AppendLine(); text.AppendLine(runtime.App.name + " [" + runtime.App.id + "] · " + runtime.App.PolicyText); text.AppendLine(runtime.Summary(settings)); text.AppendLine("入口：" + (runtime.Target == null ? "未定位" : runtime.Target.ExecutablePath)); text.AppendLine("启动参数：" + runtime.App.arguments.Count + " 项"); }
            text.AppendLine("\r\n网络验证：待验证 · 日志时间：UTC"); text.Append(log.ReadTail()); return text.ToString();
        }
        private void Diagnostics()
        {
            using (var dialog = new DiagnosticsForm(ReadDiagnostics, delegate
            {
                try { Directory.CreateDirectory(store.DirectoryPath); System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(store.DirectoryPath) { UseShellExecute = true }); }
                catch (Exception error) { notice = CleanError(error); Render(); }
            })) dialog.ShowDialog(panel.Visible ? panel : null);
        }
        protected override void ExitThreadCore()
        {
            exiting = true; timer.Stop(); timer.Dispose(); tray.Visible = false; tray.Dispose(); if (trayIcon != null) trayIcon.Dispose(); menu.Dispose(); panel.AllowClose = true; panel.Dispose(); dispatcher.Dispose(); base.ExitThreadCore();
        }
    }
}
