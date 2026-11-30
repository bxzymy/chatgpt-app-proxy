using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Threading;

namespace AppProxyAssistant
{
    internal static class ProxyEnvironment
    {
        internal static readonly string[] Keys = { "HTTP_PROXY", "HTTPS_PROXY", "ALL_PROXY", "http_proxy", "https_proxy", "all_proxy", "NO_PROXY", "no_proxy" };

        public static void Apply(ProcessStartInfo start, ManagedApp app, int port)
        {
            foreach (string key in Keys) start.EnvironmentVariables.Remove(key);
            if (!app.UsesProxy) return;
            string proxy = "http://127.0.0.1:" + port.ToString(CultureInfo.InvariantCulture);
            foreach (string key in Keys) start.EnvironmentVariables[key] = key.Equals("NO_PROXY", StringComparison.OrdinalIgnoreCase)
                ? "localhost,127.0.0.1,::1" : proxy;
        }
    }

    internal interface IManagedBackend
    {
        AppTarget Resolve(ManagedApp app);
        List<ProcessIdentity> Find(AppTarget target);
        void CheckProxy(int port);
        ManagedLaunch Launch(ManagedApp app, AppTarget target, Settings settings);
        void Show(AppRuntime runtime);
        void Quit(AppRuntime runtime);
    }

    internal sealed class ManagedBackend : IManagedBackend
    {
        private readonly LauncherBackend chatGpt;
        private readonly LauncherBackend claude;
        private readonly IDictionary<string, string> childEnvironment;
        private readonly bool interactive;

        public ManagedBackend(string directory, FileLog log, LauncherBackend chatGpt = null,
            IDictionary<string, string> childEnvironment = null, bool interactive = true, LauncherBackend claude = null)
        {
            this.chatGpt = chatGpt ?? new LauncherBackend(directory, log, null, null);
            this.claude = claude ?? new LauncherBackend(directory, log, null, null, "Claude");
            this.childEnvironment = childEnvironment;
            this.interactive = interactive;
        }

        public AppTarget Resolve(ManagedApp app)
        {
            app.Validate();
            if (!app.KnownAdapter) throw new InvalidOperationException("尚未支持此适配方式，请编辑应用。");
            string path = app.executable;
            if (string.IsNullOrEmpty(path) && app.UsesElectronProxy)
            {
                var target = (app.adapter == ManagedApp.Claude ? claude : chatGpt).Inspect();
                if (app.adapter == ManagedApp.Claude && !Native.IsGuiExecutable(target.ExecutablePath)) throw new InvalidOperationException("请选择 Claude 桌面 App 的 Claude.exe。");
                return target;
            }
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                throw new FileNotFoundException(app.adapter == ManagedApp.Claude
                    ? "未找到 Claude 桌面 App · 请设置入口" : "未找到启动入口 · 请编辑应用路径");
            if (app.adapter == ManagedApp.Claude && !Native.IsGuiExecutable(path)) throw new InvalidOperationException("请选择 Claude 桌面 App 的 Claude.exe。");
            return new AppTarget { ExecutablePath = Native.ResolveFilePath(path), ProcessNameHint = Path.GetFileNameWithoutExtension(path) };
        }

        public List<ProcessIdentity> Find(AppTarget target) { return chatGpt.Find(target); }
        public void CheckProxy(int port) { chatGpt.CheckProxy(port); }

        public ManagedLaunch Launch(ManagedApp app, AppTarget target, Settings settings)
        {
            app.Validate();
            if (!app.KnownAdapter || (app.UsesProxy && !app.SupportsProxy))
                throw new InvalidOperationException("此适配方式尚未支持代理，请编辑应用或选择直连。");
            if (target == null || !File.Exists(target.ExecutablePath)) throw new FileNotFoundException("启动入口已改变，请重新定位。");
            if (app.adapter == ManagedApp.Claude && !Native.IsGuiExecutable(target.ExecutablePath)) throw new InvalidOperationException("请选择 Claude 桌面 App 的 Claude.exe。");
            if (app.workingDirectory.Length != 0 && !Directory.Exists(app.workingDirectory)) throw new DirectoryNotFoundException("工作目录不存在，请编辑应用。");
            if (app.UsesProxy) CheckProxy(settings.port);
            LaunchRecord identity;
            if (app.UsesElectronProxy && app.executable.Length == 0)
                identity = (app.adapter == ManagedApp.Claude ? claude : chatGpt).LaunchConfigured(target, settings.port, !app.UsesProxy, app.arguments, app.workingDirectory);
            else
            {
                var arguments = new List<string>();
                if (app.UsesElectronProxy)
                {
                    if (app.UsesProxy)
                    {
                        arguments.Add("--proxy-server=" + settings.Proxy);
                        arguments.Add("--proxy-bypass-list=localhost;127.0.0.1;[::1]");
                        arguments.Add("--disable-quic");
                    }
                    else arguments.Add("--no-proxy-server");
                }
                arguments.AddRange(app.arguments);
                var start = new ProcessStartInfo { FileName = target.ExecutablePath, Arguments = WindowsArguments.Join(arguments),
                    WorkingDirectory = app.workingDirectory.Length != 0 ? app.workingDirectory : Path.GetDirectoryName(target.ExecutablePath),
                    UseShellExecute = false, CreateNoWindow = true,
                    WindowStyle = interactive ? ProcessWindowStyle.Normal : ProcessWindowStyle.Hidden };
                if (childEnvironment != null) foreach (var pair in childEnvironment) start.EnvironmentVariables[pair.Key] = pair.Value;
                ProxyEnvironment.Apply(start, app, settings.port);
                using (var process = Process.Start(start))
                {
                    if (process == null) throw new InvalidOperationException("Windows 未返回启动进程。");
                    long ticks = process.StartTime.ToUniversalTime().Ticks;
                    Thread.Sleep(350);
                    if (process.HasExited) throw new InvalidOperationException("应用启动后已退出。请检查入口与参数；运行配置未确认。");
                    string observed = Native.ExecutablePath(process.Id);
                    if (!string.Equals(observed, target.ExecutablePath, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("启动后的进程路径已改变，配置未确认。");
                    identity = new LaunchRecord { schemaVersion = 1, processId = process.Id, executablePath = observed,
                        startTimeUtcTicks = ticks.ToString(CultureInfo.InvariantCulture), port = settings.port };
                }
            }
            return new ManagedLaunch { schemaVersion = 1, appId = app.id, fingerprint = app.Fingerprint(settings, target),
                launchedAtUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture), identity = identity };
        }

        public void Show(AppRuntime runtime)
        {
            var processes = Find(runtime.Target);
            ProcessIdentity owned = runtime.Launch == null ? null : processes.Find(runtime.Launch.identity.Matches);
            if (owned != null && owned.Window != IntPtr.Zero) { Native.ShowWindow(owned.Window, owned.Id); return; }
            foreach (var process in processes)
                if (process.Window != IntPtr.Zero) { Native.ShowWindow(process.Window, process.Id); return; }
            throw new InvalidOperationException("应用仍在后台，但没有可显示的窗口。请从应用自身的托盘入口打开。");
        }

        public void Quit(AppRuntime runtime)
        {
            if (runtime.App.UsesElectronProxy) { (runtime.App.adapter == ManagedApp.Claude ? claude : chatGpt).QuitGracefully(runtime.Target); return; }
            var processes = Find(runtime.Target);
            var owned = runtime.Launch == null ? null : processes.Find(runtime.Launch.identity.Matches);
            if (owned == null) throw new InvalidOperationException("没有匹配的管理器启动记录，请从应用自身正常退出后再启动。");
            bool requested = false;
            using (var process = Process.GetProcessById(owned.Id))
            {
                if (process.StartTime.ToUniversalTime().Ticks != owned.StartTimeUtcTicks
                    || !string.Equals(Native.ExecutablePath(owned.Id), owned.ExecutablePath, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("进程身份已改变，请刷新后重试。");
                foreach (IntPtr window in Native.AppWindows(owned.Id)) requested = Native.RequestClose(window, owned.Id) || requested;
            }
            if (!requested) throw new InvalidOperationException("无法请求正常关闭，请从应用自身退出后再启动。");
            var watch = Stopwatch.StartNew();
            while (watch.ElapsedMilliseconds < 12000)
            {
                if (!Find(runtime.Target).Exists(value => runtime.Launch.identity.Matches(value))) return;
                Thread.Sleep(150);
            }
            throw new InvalidOperationException("应用尚未退出，请检查未保存内容或应用自身的退出菜单。");
        }
    }

    internal sealed class ManagedActions
    {
        private readonly IManagedBackend backend;
        public ManagedActions(IManagedBackend backend) { this.backend = backend; }

        public ManagedLaunch Restart(AppRuntime runtime, Settings settings)
        {
            runtime.App.Validate();
            if (!runtime.App.KnownAdapter || (runtime.App.UsesProxy && !runtime.App.SupportsProxy))
                throw new InvalidOperationException("此适配方式不支持当前策略。");
            if (runtime.Target == null || !File.Exists(runtime.Target.ExecutablePath)) throw new FileNotFoundException("启动入口已改变，请重新定位。");
            if (runtime.App.workingDirectory.Length != 0 && !Directory.Exists(runtime.App.workingDirectory)) throw new DirectoryNotFoundException("工作目录不存在，请编辑应用。");
            if (runtime.App.UsesProxy) backend.CheckProxy(settings.port);
            backend.Quit(runtime);
            return backend.Launch(runtime.App, runtime.Target, settings);
        }
    }

    internal sealed class LaunchStore
    {
        private readonly string directory;
        private readonly FileLog log;
        public LaunchStore(string directory, FileLog log) { this.directory = Path.Combine(directory, "launches"); this.log = log; }
        public ManagedLaunch Load(ManagedApp app)
        {
            app.Validate();
            string path = Path.Combine(directory, app.id + ".json");
            if (!File.Exists(path)) return null;
            try { return ManagedLaunch.Parse(File.ReadAllText(path), app.id); }
            catch (Exception error) { log.Write("Launch record ignored for " + app.id + ": " + error.GetType().Name); return null; }
        }
        public void Save(ManagedApp app, ManagedLaunch launch)
        {
            app.Validate();
            ManagedLaunch.Parse(Json.Serializer.Serialize(launch), app.id);
            Json.WriteAtomic(Path.Combine(directory, app.id + ".json"), launch);
        }
    }
}
