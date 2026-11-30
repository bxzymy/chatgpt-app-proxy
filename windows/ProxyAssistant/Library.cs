using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace AppProxyAssistant
{
    internal sealed class ManagedApp
    {
        public const string DirectPolicy = "direct";
        public const string ProxyPolicy = "proxy";
        public const string ChatGpt = "chatgpt-store";
        public const string Claude = "claude-desktop";
        public const string LegacyClaude = "claude-code";
        public const string EnvironmentAdapter = "environment";
        public const string LaunchOnly = "launch-only";

        public string id { get; set; }
        public string name { get; set; }
        public string adapter { get; set; }
        public string executable { get; set; }
        public List<string> arguments { get; set; }
        public string workingDirectory { get; set; }
        public string policy { get; set; }
        public bool autoLaunch { get; set; }

        public ManagedApp()
        {
            id = Guid.NewGuid().ToString("N"); name = "新应用"; adapter = LaunchOnly;
            executable = ""; workingDirectory = ""; arguments = new List<string>(); policy = DirectPolicy;
        }

        public static List<ManagedApp> Defaults()
        {
            return new List<ManagedApp> {
                new ManagedApp { id = "chatgpt", name = "ChatGPT", adapter = ChatGpt },
                new ManagedApp { id = "claude-code", name = "Claude Code", adapter = Claude }
            };
        }

        [ScriptIgnore] public bool UsesProxy { get { return policy == ProxyPolicy; } }
        [ScriptIgnore] public bool UsesElectronProxy { get { return adapter == ChatGpt || adapter == Claude; } }
        [ScriptIgnore] public bool KnownAdapter { get { return adapter == ChatGpt || adapter == Claude || adapter == EnvironmentAdapter || adapter == LaunchOnly; } }
        [ScriptIgnore] public bool SupportsProxy { get { return adapter == ChatGpt || adapter == Claude || adapter == EnvironmentAdapter; } }
        [ScriptIgnore] public string PolicyText { get { return UsesProxy ? "使用代理" : "直连"; } }
        [ScriptIgnore] public string AdapterText
        {
            get
            {
                switch (adapter)
                {
                    case ChatGpt: return "ChatGPT 桌面应用";
                    case Claude: return "Claude Code · 桌面应用";
                    case EnvironmentAdapter: return "代理环境变量 · EXE";
                    case LaunchOnly: return "仅启动 · EXE";
                    default: return "尚未支持的适配器";
                }
            }
        }

        public ManagedApp Copy() { return Parse(Json.Read(Json.Serializer.Serialize(this))); }

        private static string StringValue(Dictionary<string, object> data, string key)
        {
            object value;
            if (!data.TryGetValue(key, out value) || !(value is string)) throw new InvalidDataException("Invalid application field: " + key);
            return (string)value;
        }

        public static ManagedApp Parse(Dictionary<string, object> data)
        {
            if (data == null) throw new InvalidDataException("Invalid application entry.");
            object args, automatic;
            if (!data.TryGetValue("arguments", out args) || !(args is object[])
                || !data.TryGetValue("autoLaunch", out automatic) || !(automatic is bool))
                throw new InvalidDataException("Invalid application arguments or startup preference.");
            var app = new ManagedApp { id = StringValue(data, "id"), name = StringValue(data, "name"),
                adapter = StringValue(data, "adapter"), executable = StringValue(data, "executable"),
                workingDirectory = StringValue(data, "workingDirectory"), policy = StringValue(data, "policy"), autoLaunch = (bool)automatic };
            foreach (object argument in (object[])args)
            {
                if (!(argument is string)) throw new InvalidDataException("An argument must be a string.");
                app.arguments.Add((string)argument);
            }
            app.Validate();
            return app;
        }

        public void Validate()
        {
            if (id == null || !Regex.IsMatch(id, @"\A[a-zA-Z0-9_-]{1,64}\z")) throw new InvalidDataException("应用 ID 无效。");
            if (string.IsNullOrWhiteSpace(name) || name.Length > 128 || name.IndexOfAny(new[] { '\r', '\n', '\0' }) >= 0)
                throw new InvalidDataException("应用名称应为 1–128 个字符，不能包含换行。");
            if (adapter == null || !Regex.IsMatch(adapter, @"\A[a-zA-Z0-9_-]{1,64}\z")) throw new InvalidDataException("适配方式无效。");
            if (policy != DirectPolicy && policy != ProxyPolicy) throw new InvalidDataException("应用策略无效。");
            ValidatePath(executable, "启动入口"); ValidatePath(workingDirectory, "工作目录");
            if (!string.IsNullOrEmpty(executable) && !string.Equals(Path.GetExtension(executable), ".exe", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("请选择桌面应用的完整 .exe 路径。");
            if (arguments == null || arguments.Count > 64) throw new InvalidDataException("启动参数过多。");
            int size = 0;
            foreach (string argument in arguments)
            {
                if (argument == null || argument.IndexOf('\0') >= 0 || argument.Length > 4096) throw new InvalidDataException("启动参数无效或过长。");
                size += argument.Length;
                if (UsesElectronProxy && Regex.IsMatch(argument, @"\A--(?:proxy-server|proxy-bypass-list|no-proxy-server)(?:=|\z)", RegexOptions.IgnoreCase))
                    throw new InvalidDataException("代理参数由策略选择管理，请移除附加参数中的代理开关。");
            }
            if (size > 16384) throw new InvalidDataException("启动参数总长度过大。");
        }

        private static void ValidatePath(string path, string label)
        {
            if (path == null || path.Length > 4096 || path.IndexOfAny(new[] { '\r', '\n', '\0', '"' }) >= 0)
                throw new InvalidDataException(label + "无效。");
            if (path.Length != 0 && !Path.IsPathRooted(path)) throw new InvalidDataException(label + "必须为完整路径。");
        }

        public string Fingerprint(Settings settings, AppTarget target)
        {
            string data = Json.Serializer.Serialize(new { id = id, adapter = adapter,
                path = target == null ? executable : target.ExecutablePath.ToUpperInvariant(),
                args = arguments, directory = workingDirectory, policy = policy, endpoint = UsesProxy ? settings.Proxy : "" });
            using (var hash = SHA256.Create()) return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(data))).Replace("-", "").ToLowerInvariant();
        }
    }

    internal sealed class ManagedLaunch
    {
        public int schemaVersion { get; set; }
        public string appId { get; set; }
        public string fingerprint { get; set; }
        public string launchedAtUtc { get; set; }
        public LaunchRecord identity { get; set; }

        public static ManagedLaunch Parse(string text, string appId)
        {
            var data = Json.Read(text);
            if (Json.Integer(data, "schemaVersion") != 1) throw new InvalidDataException("Unsupported application launch record.");
            var launch = Json.Serializer.Deserialize<ManagedLaunch>(text);
            DateTime time;
            if (launch.appId != appId || launch.fingerprint == null || !Regex.IsMatch(launch.fingerprint, @"\A[0-9a-f]{64}\z")
                || !DateTime.TryParse(launch.launchedAtUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out time) || launch.identity == null)
                throw new InvalidDataException("Invalid application launch record.");
            launch.identity = LaunchRecord.Parse(Json.Serializer.Serialize(launch.identity));
            return launch;
        }
    }

    internal sealed class AppRuntime
    {
        public ManagedApp App;
        public AppTarget Target;
        public ManagedLaunch Launch;
        public List<ProcessIdentity> Processes = new List<ProcessIdentity>();
        public string Problem;
        public bool Locating;
        public bool Located;

        public ProcessIdentity OwnedProcess
        {
            get { return Launch == null ? null : Processes.Find(Launch.identity.Matches); }
        }

        public AppState State(Settings settings)
        {
            if (Processes.Count == 0) return AppState.Stopped;
            if (OwnedProcess == null) return AppState.RunningUnconfirmed;
            return Launch.fingerprint == App.Fingerprint(settings, Target) ? AppState.Launched : AppState.RestartRequired;
        }

        public string Summary(Settings settings)
        {
            if (Locating) return "正在定位启动入口…";
            if (Problem != null) return Problem;
            if (!App.KnownAdapter || (App.UsesProxy && !App.SupportsProxy)) return "当前适配方式不支持此操作 · 请编辑应用";
            if (!Located) return "等待定位启动入口";
            if (Target == null) return "未定位 · 请设置启动入口";
            switch (State(settings))
            {
                case AppState.RunningUnconfirmed: return "运行中 · 启动配置未确认";
                case AppState.RestartRequired: return "配置已更改 · 待重启应用";
                case AppState.Launched: return "已按配置启动 · 网络路径待验证";
                default: return "未启动";
            }
        }

        public string PrimaryText(Settings settings)
        {
            if (Target == null) return "设置入口";
            if (Processes.Count == 0) return "启动";
            if (State(settings) == AppState.RestartRequired) return "重启并应用";
            return "显示";
        }
    }

    internal static class WindowsArguments
    {
        // CommandLineToArgvW / CRT quoting. Never send editable arguments to cmd.exe.
        public static string Quote(string value)
        {
            var result = new StringBuilder("\"");
            int slashes = 0;
            foreach (char character in value)
            {
                if (character == '\\') { slashes++; continue; }
                if (character == '"') result.Append('\\', slashes * 2 + 1).Append('"');
                else result.Append('\\', slashes).Append(character);
                slashes = 0;
            }
            return result.Append('\\', slashes * 2).Append('"').ToString();
        }

        public static string Join(IEnumerable<string> arguments)
        {
            var values = new List<string>();
            foreach (string value in arguments) values.Add(Quote(value));
            return string.Join(" ", values.ToArray());
        }
    }
}
