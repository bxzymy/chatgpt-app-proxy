using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace AppProxyAssistant.Tests
{
    internal static class AssistantTests
    {
        private static string directory;
        private static string fixture;
        private static int passed;
        private static int failed;
        private static readonly List<object> results = new List<object>();

        [DllImport("dwmapi.dll")]
        private static extern int DwmGetWindowAttribute(IntPtr window, int attribute, out int value, int size);

        [STAThread]
        private static int Main(string[] arguments)
        {
            try { return RunTests(arguments); }
            catch (Exception error)
            {
                Console.Error.WriteLine(error.GetType().FullName + ": " + error.Message);
                if (error.InnerException != null) Console.Error.WriteLine(error.InnerException.GetType().FullName + ": " + error.InnerException.Message);
                Console.Error.WriteLine(error.StackTrace);
                return 2;
            }
        }

        private static int RunTests(string[] arguments)
        {
            Console.OutputEncoding = new System.Text.UTF8Encoding(false);
            if (arguments.Length == 2 && arguments[0] == "--second-instance")
            {
                using (var second = new SingleInstance(arguments[1])) return second.IsFirst ? 5 : 0;
            }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            directory = Path.GetFullPath(arguments[0]);
            fixture = Path.GetFullPath(arguments[1]);
            Directory.CreateDirectory(directory);
            if (arguments.Length == 3 && arguments[2] == "--ui-preview") { InteractivePreview(); return 0; }
            object startupBefore = ReadStartup();
            Test("settings defaults and invalid input", SettingsValidation);
            Test("future and corrupt settings preserved; explicit recovery", ConfigurationPreservation);
            Test("atomic settings save and backup", AtomicSettings);
            Test("application library CRUD, defaults, and deletion persistence", LibraryPersistence);
            Test("v1 migration preserves proxy intent and original configuration", SettingsMigration);
            Test("mistaken default CLI entry migrates to the desktop app with backup", ClaudeDefaultMigration);
            Test("application fingerprints distinguish desired policy from observed launch", LibraryStates);
            Test("PID reuse, executable identity, and configuration changes", IdentityStates);
            Test("bounded log rotation", LogRotation);
            Test("single instance wakes the existing process", SingleInstanceWake);
            Test("hidden PowerShell, Unicode, child-only environment, and failure reporting", HiddenPowerShell);
            Test("package inspection does not contact the proxy", InspectWithoutProxy);
            Test("proxy failure leaves the running app untouched", FailedRestart);
            Test("real fixture launch, flags, environment, process record, and graceful restart", FixtureLifecycle);
            Test("package-context fallback records the fixture process", PackageFallback);
            Test("ChatGPT direct mode needs no proxy; structured arguments survive", DirectChatGpt);
            Test("managed EXE proxy/direct isolation and safe argument passing", ManagedLifecycle);
            Test("Claude desktop EXE uses GUI actions, proxy flags, and normal restart", ClaudeDesktopLifecycle);
            Test("Claude desktop package lookup and direct launch", ClaudeDesktopPackage);
            Test("unsupported adapters and invalid restart prerequisites preserve the app", UnsupportedAdapter);
            Test("application editor collapses advanced fields without losing saved values", EditorAdvancedFields);
            Test("native controls render without clipped content", NativeRendering);
            Test("tray message loop initializes and exits without launching ChatGPT", TrayLifecycle);
            Test("tests did not alter login startup", delegate { Assert(object.Equals(startupBefore, ReadStartup()), "Login startup changed."); });
            File.WriteAllText(Path.Combine(directory, "results.json"), Json.Serializer.Serialize(new { passed = passed, failed = failed, tests = results }));
            Console.WriteLine("Passed: " + passed + "; failed: " + failed);
            return failed == 0 ? 0 : 1;
        }

        private static object ReadStartup()
        {
            using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
                return key == null ? null : key.GetValue("AppProxyAssistant");
        }

        private static void Test(string name, Action action)
        {
            string filter = Environment.GetEnvironmentVariable("APP_PROXY_TEST_FILTER");
            if (!string.IsNullOrEmpty(filter) && name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0) return;
            Console.WriteLine("RUN " + name);
            var watch = Stopwatch.StartNew();
            try
            {
                action(); passed++;
                results.Add(new { name = name, passed = true, milliseconds = watch.ElapsedMilliseconds });
                Console.WriteLine("PASS " + name);
            }
            catch (Exception error)
            {
                failed++;
                results.Add(new { name = name, passed = false, error = error.ToString(), milliseconds = watch.ElapsedMilliseconds });
                Console.WriteLine("FAIL " + name + "\r\n" + error);
            }
        }

        private static void Assert(bool value, string message)
        {
            if (!value) throw new Exception(message);
        }

        private static void Throws(Action action)
        {
            bool threw = false;
            try { action(); } catch { threw = true; }
            Assert(threw, "Expected the operation to fail.");
        }

        private static string Area(string name)
        {
            string path = Path.Combine(directory, name);
            Directory.CreateDirectory(path);
            return path;
        }

        private static void SettingsValidation()
        {
            var defaults = new Settings();
            Assert(defaults.port == 7890 && !defaults.autoLaunchChatGpt, "Unexpected defaults.");
            foreach (string invalid in new[] { "{}", "[]", "{\"schemaVersion\":2}",
                "{\"schemaVersion\":1,\"port\":0,\"autoLaunchChatGpt\":false}",
                "{\"schemaVersion\":1,\"port\":65536,\"autoLaunchChatGpt\":false}",
                "{\"schemaVersion\":1,\"port\":7890,\"autoLaunchChatGpt\":\"false\"}" })
                Throws(delegate { Settings.Parse(invalid); });
            Assert(Settings.Parse(Json.Serializer.Serialize(defaults)).Proxy == "http://127.0.0.1:7890", "Round trip failed.");
        }

        private static void ConfigurationPreservation()
        {
            foreach (string contents in new[] { "{\"schemaVersion\":9,\"privateField\":\"preserve me\"}", "broken-json" })
            {
                var store = new SettingsStore(Area("preserve-" + Guid.NewGuid().ToString("N")));
                File.WriteAllText(store.FilePath, contents);
                var loaded = store.Load();
                Assert(!store.CanSave && !loaded.autoLaunchChatGpt, "Unreadable settings were accepted.");
                Throws(delegate { store.Save(new Settings()); });
                Assert(File.ReadAllText(store.FilePath) == contents, "Original settings were overwritten.");
                store.BackupAndSave(new Settings { port = 7897 });
                Assert(Settings.Parse(File.ReadAllText(store.FilePath)).port == 7897, "Explicit recovery failed.");
                string backup = Directory.GetFiles(store.DirectoryPath, "settings.json.preserved-*").Single();
                Assert(File.ReadAllText(backup) == contents, "Recovery did not preserve the original bytes.");
            }
        }

        private static void AtomicSettings()
        {
            var store = new SettingsStore(Area("atomic"));
            store.Save(new Settings());
            store.Save(new Settings { port = 7897, autoLaunchChatGpt = true });
            Assert(Settings.Parse(File.ReadAllText(store.FilePath + ".bak")).port == 7890, "Backup is missing.");
            Assert(store.Load().port == 7897 && store.Load().autoLaunchChatGpt, "Saved preferences did not persist.");
            Assert(Directory.GetFiles(store.DirectoryPath, "*.tmp").Length == 0, "Temporary file was left behind.");
        }

        private static void LibraryPersistence()
        {
            var settings = new Settings();
            Assert(settings.schemaVersion == 2 && settings.apps.Count == 2 && settings.apps.All(app => !app.UsesProxy && !app.autoLaunch), "Default library or direct policy is wrong.");
            Assert(settings.apps[0].adapter == ManagedApp.ChatGpt && settings.apps[1].adapter == ManagedApp.Claude, "Default adapters are wrong.");
            var store = new SettingsStore(Area("library"));
            settings.apps.RemoveAt(0); settings.apps[0].name = "Claude edited";
            settings.apps.Add(new ManagedApp { name = "Custom fixture", executable = fixture, adapter = ManagedApp.EnvironmentAdapter, arguments = new List<string> { "two words" } });
            store.Save(settings); var loaded = store.Load();
            Assert(loaded.apps.Count == 2 && loaded.apps[0].name == "Claude edited" && loaded.apps.All(app => app.id != "chatgpt"), "Library edits did not persist.");
            Assert(loaded.apps[1].arguments[0] == "two words", "Arguments did not persist.");
            loaded.apps.Clear(); store.Save(loaded); Assert(store.Load().apps.Count == 0, "Deleted default entries were recreated.");
            var duplicate = new Settings(); duplicate.apps[1].id = duplicate.apps[0].id;
            Throws(delegate { Settings.Parse(Json.Serializer.Serialize(duplicate)); });
            var invalid = new ManagedApp { executable = @"C:\test.cmd" }; Throws(invalid.Validate);
            invalid = new ManagedApp { id = "../escape" }; Throws(invalid.Validate);
        }

        private static void SettingsMigration()
        {
            const string original = "{\"schemaVersion\":1,\"port\":7897,\"autoLaunchChatGpt\":true}";
            var store = new SettingsStore(Area("migration")); File.WriteAllText(store.FilePath, original);
            var loaded = store.Load();
            Assert(loaded.schemaVersion == 2 && loaded.port == 7897 && loaded.apps[0].UsesProxy && loaded.apps[0].autoLaunch && !loaded.apps[1].UsesProxy, "Migration changed user intent.");
            Assert(File.ReadAllText(store.FilePath) == original && store.MigrationPending, "Read-only loading changed the old configuration.");
            store.Save(loaded);
            Assert(File.ReadAllText(Directory.GetFiles(store.DirectoryPath, "settings.json.v1-backup-*").Single()) == original, "Migration backup differs.");
            Assert(!store.MigrationPending && store.Load().schemaVersion == 2, "Migration did not persist.");
        }

        private static void LibraryStates()
        {
            var settings = new Settings(); var app = settings.apps[0]; var target = new AppTarget { ExecutablePath = fixture };
            var identity = new ProcessIdentity { Id = 1234, StartTimeUtcTicks = DateTime.UtcNow.Ticks, ExecutablePath = fixture };
            var launch = new ManagedLaunch { schemaVersion = 1, appId = app.id, fingerprint = app.Fingerprint(settings, target), launchedAtUtc = DateTime.UtcNow.ToString("o"),
                identity = new LaunchRecord { schemaVersion = 1, processId = identity.Id, executablePath = fixture, startTimeUtcTicks = identity.StartTimeUtcTicks.ToString(), port = settings.port } };
            var runtime = new AppRuntime { App = app, Target = target, Launch = launch, Located = true, Processes = new List<ProcessIdentity> { identity } };
            Assert(runtime.State(settings) == AppState.Launched, "Launch was not matched.");
            settings.port++; Assert(runtime.State(settings) == AppState.Launched, "Direct app depends on the proxy port.");
            app.policy = ManagedApp.ProxyPolicy; Assert(runtime.State(settings) == AppState.RestartRequired, "Policy change is not pending.");
            launch.fingerprint = app.Fingerprint(settings, target); settings.port++; Assert(runtime.State(settings) == AppState.RestartRequired, "Proxy endpoint change is not pending.");
            launch.fingerprint = app.Fingerprint(settings, target); app.arguments.Add("changed"); Assert(runtime.State(settings) == AppState.RestartRequired, "Argument change was missed.");
            identity.StartTimeUtcTicks++; Assert(runtime.State(settings) == AppState.RunningUnconfirmed, "A reused PID was accepted.");
            var launchStore = new LaunchStore(Area("launch-store"), new FileLog(Area("launch-store"))); launchStore.Save(app, launch);
            Assert(launchStore.Load(app).appId == app.id, "Launch persistence failed.");
            Throws(delegate { ManagedLaunch.Parse(Json.Serializer.Serialize(launch), "another-app"); });
        }

        private static void ClaudeDefaultMigration()
        {
            var old = new Settings { port = 7897 }; var app = old.apps[1];
            app.adapter = ManagedApp.LegacyClaude; app.executable = @"C:\Users\Fixture\.local\bin\claude.exe";
            app.arguments.Add("--old-cli-option"); app.policy = ManagedApp.ProxyPolicy; app.autoLaunch = true; app.name = "Claude Work";
            string original = Json.Serializer.Serialize(old); var store = new SettingsStore(Area("claude-default-migration")); File.WriteAllText(store.FilePath, original);
            var corrected = store.Load(); var desktop = corrected.apps[1];
            Assert(desktop.adapter == ManagedApp.Claude && desktop.name == "Claude Work" && desktop.UsesProxy && desktop.autoLaunch, "The correction lost saved preferences.");
            Assert(desktop.executable == "" && desktop.arguments.Count == 0, "The mistaken CLI target or arguments survived.");
            Assert(store.MigrationPending && store.MigrationKind == "claude-desktop" && File.ReadAllText(store.FilePath) == original, "Loading overwrote the original entry.");
            store.Save(corrected);
            Assert(File.ReadAllText(Directory.GetFiles(store.DirectoryPath, "settings.json.claude-desktop-backup-*").Single()) == original, "The correction backup differs.");
            Assert(store.Load().apps[1].adapter == ManagedApp.Claude, "The desktop correction did not persist.");
            corrected.apps.RemoveAt(1); store.Save(corrected); Assert(store.Load().apps.All(value => value.id != "claude-code"), "A removed desktop default was recreated.");
        }

        private static void IdentityStates()
        {
            var identity = new ProcessIdentity { Id = 123, StartTimeUtcTicks = DateTime.UtcNow.Ticks, ExecutablePath = @"C:\Fixture\ChatGPT.exe" };
            var record = new LaunchRecord { schemaVersion = 1, processId = identity.Id,
                startTimeUtcTicks = identity.StartTimeUtcTicks.ToString(CultureInfo.InvariantCulture), executablePath = identity.ExecutablePath, port = 7890 };
            record = LaunchRecord.Parse(Json.Serializer.Serialize(record));
            var running = new List<ProcessIdentity> { identity };
            Assert(State.Evaluate(running, record, new Settings()) == AppState.Launched, "Recorded launch not recognized.");
            Assert(State.Evaluate(running, record, new Settings { port = 7897 }) == AppState.RestartRequired, "Changed port was not recognized.");
            identity.StartTimeUtcTicks++;
            Assert(State.Evaluate(running, record, new Settings()) == AppState.RunningUnconfirmed, "Reused PID was accepted.");
            identity.StartTimeUtcTicks--; identity.ExecutablePath = @"C:\Different\ChatGPT.exe";
            Assert(!record.Matches(identity), "A different executable was accepted.");
            Assert(State.Evaluate(new List<ProcessIdentity>(), record, new Settings()) == AppState.Stopped, "Stale record indicates running.");
        }

        private static void LogRotation()
        {
            var log = new FileLog(Area("logs"));
            for (int index = 0; index < 3; index++)
            {
                File.WriteAllText(log.FilePath, new string('x', 1024 * 1024));
                log.Write("rotation " + index);
            }
            Assert(File.Exists(log.FilePath + ".1") && File.Exists(log.FilePath + ".2"), "Log rotation is missing.");
            Assert(!File.Exists(log.FilePath + ".3"), "Too many log backups.");
            log.Write(new string('y', 50000));
            Assert(new FileInfo(log.FilePath).Length < 14000 && log.ReadTail().Contains("[truncated]"), "Log entry was not bounded.");
        }

        private static void SingleInstanceWake()
        {
            string path = Area("single-instance");
            using (var first = new SingleInstance(path))
            {
                Assert(first.IsFirst, "First instance rejected.");
                using (var child = Process.Start(new ProcessStartInfo(Assembly.GetExecutingAssembly().Location,
                    "--second-instance \"" + path + "\"") { UseShellExecute = false, CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden }))
                {
                    Assert(child.WaitForExit(5000) && child.ExitCode == 0, "Second process did not exit.");
                    Assert(first.Wake.WaitOne(1000), "Existing instance did not receive the wake signal.");
                }
            }
        }

        private static void HiddenPowerShell()
        {
            const string script = "param([string] $Value)\nAdd-Type -TypeDefinition 'using System; using System.Runtime.InteropServices; public static class ConsoleProbe { [DllImport(\"kernel32.dll\")] public static extern IntPtr GetConsoleWindow(); }';\n"
                + "[pscustomobject]@{value=$Value; environment=$env:APP_PROXY_TEST_VALUE; console=[ConsoleProbe]::GetConsoleWindow().ToInt64()} | ConvertTo-Json -Compress";
            var runner = new PowerShellRunner();
            var result = runner.Run(script, "-Value '界面测试'", new Dictionary<string, string> { { "APP_PROXY_TEST_VALUE", "child only" } });
            Assert(result.ExitCode == 0, result.Error + result.Output);
            var data = Json.Read(result.Output.Trim());
            Assert((string)data["value"] == "界面测试" && (string)data["environment"] == "child only", "Unicode or environment was lost.");
            Assert(Convert.ToInt64(data["console"], CultureInfo.InvariantCulture) == 0, "Helper created a console window.");
            Assert(Environment.GetEnvironmentVariable("APP_PROXY_TEST_VALUE") == null, "Parent environment was changed.");
            result = runner.Run("Write-Error 'fixture failure'; exit 7", "", null);
            Assert(result.ExitCode == 7 && result.Error.Contains("fixture failure") && !result.Error.Contains("#< CLIXML"), "Failure output was lost or still contains serialized metadata.");
            string normalized = PowerShellRunner.ReadDiagnosticText("#< CLIXML\r\n<Objs xmlns=\"http://schemas.microsoft.com/powershell/2004/04\">"
                + "<Obj S=\"progress\"><ToString>private progress metadata</ToString></Obj>"
                + "<Obj S=\"information\"><ToString>duplicate output metadata</ToString></Obj>"
                + "<S S=\"warning\">fixture warning_x000D__x000A_second line</S><S S=\"error\">fixture error</S></Objs>");
            Assert(normalized.Contains("fixture warning\r\nsecond line") && normalized.Contains("fixture error") && !normalized.Contains("metadata"),
                "Serialized helper diagnostics were not reduced to useful messages.");
        }

        private static string FixturePrefix(string executablePath = null, string packageName = "OpenAI.Codex")
        {
            executablePath = executablePath ?? fixture;
            string packageDirectory = Path.GetDirectoryName(Path.GetDirectoryName(executablePath)).Replace("'", "''");
            string executable = executablePath.Replace("'", "''");
            return "function Get-AppxPackage { [CmdletBinding()] param([string] $Name) if ($Name -eq '" + packageName + "') { "
                + "[pscustomobject]@{Name='" + packageName + "'; Version=[version]'1.0.0.0'; PackageFullName='fixture'; PackageFamilyName='fixture'; InstallLocation='" + packageDirectory + "'} } };\n"
                + "function Get-AppxPackageManifest { [CmdletBinding()] param([string] $Package) [xml]'<Package><Applications><Application Id=\"Main\" Executable=\"app\\" + Path.GetFileName(executablePath) + "\" /></Applications></Package>' };\n"
                + "function Get-Process { [CmdletBinding()] param([string] $Name, [int] $Id) "
                + "if ($PSBoundParameters.ContainsKey('Id')) { Microsoft.PowerShell.Management\\Get-Process -Id $Id -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq '" + executable + "' } } "
                + "else { Microsoft.PowerShell.Management\\Get-Process -Name $Name -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq '" + executable + "' } } };\n";
        }

        private static LauncherBackend Backend(string prefix, string capture)
        {
            string area = Area("backend-" + Guid.NewGuid().ToString("N"));
            return new LauncherBackend(area, new FileLog(area), prefix,
                new Dictionary<string, string> { { "APP_PROXY_FIXTURE_CAPTURE", capture } });
        }

        private static void InspectWithoutProxy()
        {
            string prefix = FixturePrefix() + "function New-Object { [CmdletBinding()] param([Parameter(Position=0)] [string] $TypeName) throw 'Inspection must not create a TCP client.' };\n";
            var target = Backend(prefix, Path.Combine(directory, "unused.json")).Inspect();
            Assert(target.ExecutablePath == fixture, "Package inspection failed.");
        }

        private sealed class FakeBackend : IBackend
        {
            public int InspectCount;
            public bool ProxyFails;
            public bool QuitCalled;
            public bool LaunchCalled;
            public AppTarget Inspect() { Interlocked.Increment(ref InspectCount); return new AppTarget { ExecutablePath = fixture }; }
            public List<ProcessIdentity> Find(AppTarget target) { return new List<ProcessIdentity>(); }
            public void CheckProxy(int port) { if (ProxyFails) throw new IOException("fixture proxy unavailable"); }
            public LaunchRecord Launch(AppTarget target, int port) { LaunchCalled = true; return null; }
            public void QuitGracefully(AppTarget target) { QuitCalled = true; }
            public void Show(AppTarget target) { }
        }

        private static void FailedRestart()
        {
            var fake = new FakeBackend { ProxyFails = true };
            Throws(delegate { new AssistantActions(fake).Restart(new AppTarget(), 7890); });
            Assert(!fake.QuitCalled && !fake.LaunchCalled, "Failed proxy check touched the running app.");
        }

        private sealed class FakeManagedBackend : IManagedBackend
        {
            public int InspectCount;
            public bool ProxyFails, QuitCalled, LaunchCalled;
            public AppTarget Resolve(ManagedApp app) { Interlocked.Increment(ref InspectCount); return new AppTarget { ExecutablePath = fixture }; }
            public List<ProcessIdentity> Find(AppTarget target) { return new List<ProcessIdentity>(); }
            public void CheckProxy(int port) { if (ProxyFails) throw new IOException("fixture proxy unavailable"); }
            public ManagedLaunch Launch(ManagedApp app, AppTarget target, Settings settings) { LaunchCalled = true; return null; }
            public void Show(AppRuntime runtime) { }
            public void Quit(AppRuntime runtime) { QuitCalled = true; }
        }

        private static void DirectChatGpt()
        {
            string capture = Path.Combine(directory, "direct-chatgpt.json"); var backend = Backend(FixturePrefix(), capture); var target = backend.Inspect();
            var arguments = new List<string> { "two words", "quote\"inside", @"C:\trailing space\", "界面参数" };
            try
            {
                var record = backend.LaunchConfigured(target, UnusedPort(), true, arguments, Path.GetDirectoryName(fixture));
                var data = Json.Read(File.ReadAllText(capture)); var flags = ((object[])data["arguments"]).Cast<string>().ToList();
                Assert(flags[0] == "--no-proxy-server" && flags.Skip(1).SequenceEqual(arguments), "Direct flags or quoted extra arguments changed.");
                var environment = (Dictionary<string, object>)data["environment"];
                Assert(ProxyEnvironment.Keys.All(key => environment[key] == null || (string)environment[key] == ""), "Direct launch inherited proxy overrides.");
                Assert(backend.Find(target).Exists(record.Matches), "Direct launch identity is not live."); backend.QuitGracefully(target);
            }
            finally { CleanupFixture(backend, target); }
        }

        private static void ManagedLifecycle()
        {
            string capture = Path.Combine(directory, "managed-fixture.json"); string area = Area("managed-backend");
            var backend = new ManagedBackend(area, new FileLog(area), null, new Dictionary<string, string> { { "APP_PROXY_FIXTURE_CAPTURE", capture }, { "HTTP_PROXY", "http://127.0.0.1:1" } }, false);
            var app = new ManagedApp { name = "Managed fixture", adapter = ManagedApp.EnvironmentAdapter, executable = fixture, workingDirectory = Path.GetDirectoryName(fixture),
                arguments = new List<string> { "", "two words", "quote\"inside", @"C:\trailing space\", "& echo should_not_run", "$(not_shell_code)", "中文" } };
            var settings = new Settings { port = UnusedPort() }; var target = backend.Resolve(app); string parentProxy = Environment.GetEnvironmentVariable("HTTP_PROXY");
            var runtime = new AppRuntime { App = app, Target = target, Located = true }; var listener = new TcpListener(IPAddress.Loopback, 0); listener.Start(20);
            try
            {
                runtime.Launch = backend.Launch(app, target, settings); runtime.Processes = backend.Find(target);
                var data = ReadFixtureCapture(capture, runtime.Launch.identity.processId); var environment = (Dictionary<string, object>)data["environment"];
                Assert(((object[])data["arguments"]).Cast<string>().SequenceEqual(app.arguments), "Structured arguments were evaluated or altered.");
                Assert(ProxyEnvironment.Keys.All(key => environment[key] == null || (string)environment[key] == ""), "Direct child inherited proxy settings.");
                app.policy = ManagedApp.ProxyPolicy;
                Throws(delegate { new ManagedActions(backend).Restart(runtime, settings); });
                Assert(backend.Find(target).Exists(runtime.Launch.identity.Matches), "Failed proxy check closed the old fixture.");
                settings.port = ((IPEndPoint)listener.LocalEndpoint).Port; runtime.Launch = new ManagedActions(backend).Restart(runtime, settings); runtime.Processes = backend.Find(target);
                data = ReadFixtureCapture(capture, runtime.Launch.identity.processId); environment = (Dictionary<string, object>)data["environment"];
                Assert((string)environment["HTTP_PROXY"] == settings.Proxy && (string)environment["HTTPS_PROXY"] == settings.Proxy, "Proxy overrides did not reach the fixture.");
                Assert(Environment.GetEnvironmentVariable("HTTP_PROXY") == parentProxy, "A child launch changed the manager's environment.");
                app.policy = ManagedApp.DirectPolicy; settings.port = UnusedPort(); runtime.Launch = new ManagedActions(backend).Restart(runtime, settings); runtime.Processes = backend.Find(target);
                data = ReadFixtureCapture(capture, runtime.Launch.identity.processId); environment = (Dictionary<string, object>)data["environment"];
                Assert(ProxyEnvironment.Keys.All(key => environment[key] == null || (string)environment[key] == ""), "Proxy settings leaked into a later direct launch.");
                backend.Quit(runtime);
            }
            finally { listener.Stop(); CleanupManaged(backend, target); }
        }

        private static Dictionary<string, object> ReadFixtureCapture(string path, int processId)
        {
            // A main window can exist before its Shown handler writes this test
            // artifact. Also reject a previous process's capture after restart.
            var timeout = Stopwatch.StartNew();
            while (timeout.ElapsedMilliseconds < 3000)
            {
                try
                {
                    var data = Json.Read(File.ReadAllText(path));
                    object capturedId;
                    if (data.TryGetValue("processId", out capturedId) && Convert.ToInt32(capturedId, CultureInfo.InvariantCulture) == processId) return data;
                }
                catch (IOException) { }
                catch (ArgumentException) { }
                Thread.Sleep(20);
            }
            throw new InvalidOperationException("Fixture capture was not ready for PID " + processId + ": " + path);
        }

        private static void ClaudeDesktopLifecycle()
        {
            string area = Area("claude-desktop-backend"), capture = Path.Combine(area, "capture.json");
            var backend = new ManagedBackend(area, new FileLog(area), null, new Dictionary<string, string> { { "APP_PROXY_FIXTURE_CAPTURE", capture } }, false);
            var app = new ManagedApp { adapter = ManagedApp.Claude, executable = fixture }; var settings = new Settings { port = UnusedPort() }; var target = backend.Resolve(app);
            var runtime = new AppRuntime { App = app, Target = target, Located = true };
            var listener = new TcpListener(IPAddress.Loopback, 0); listener.Start(20);
            try
            {
                runtime.Launch = backend.Launch(app, target, settings); runtime.Processes = backend.Find(target);
                Assert(runtime.PrimaryText(settings) == "显示", "A desktop app still offers a CLI session action.");
                var data = Json.Read(File.ReadAllText(capture)); Assert(((object[])data["arguments"]).Cast<string>().Contains("--no-proxy-server"), "Desktop direct flag is missing.");
                app.policy = ManagedApp.ProxyPolicy;
                Assert(runtime.State(settings) == AppState.RestartRequired && runtime.PrimaryText(settings) == "重启并应用", "Desktop policy change does not offer restart.");
                Throws(delegate { new ManagedActions(backend).Restart(runtime, settings); });
                Assert(backend.Find(target).Exists(runtime.Launch.identity.Matches), "Failed preflight closed the desktop app.");
                settings.port = ((IPEndPoint)listener.LocalEndpoint).Port; runtime.Launch = new ManagedActions(backend).Restart(runtime, settings); runtime.Processes = backend.Find(target);
                data = Json.Read(File.ReadAllText(capture)); Assert(((object[])data["arguments"]).Cast<string>().Contains("--proxy-server=" + settings.Proxy), "Desktop proxy flag is missing.");
                backend.Show(runtime); backend.Quit(runtime); Assert(backend.Find(target).Count == 0, "Desktop fixture did not close normally.");
                string console = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), @"WindowsPowerShell\v1.0\powershell.exe");
                Throws(delegate { backend.Resolve(new ManagedApp { adapter = ManagedApp.Claude, executable = console }); });
            }
            finally { listener.Stop(); CleanupManaged(backend, target); }
        }

        private static void ClaudeDesktopPackage()
        {
            string area = Area("claude-desktop-package"), appFolder = Path.Combine(area, "app"); Directory.CreateDirectory(appFolder);
            string desktop = Path.Combine(appFolder, "Claude.exe"), capture = Path.Combine(area, "capture.json"); File.Copy(fixture, desktop);
            var launcher = new LauncherBackend(area, new FileLog(area), FixturePrefix(desktop, "Claude"), new Dictionary<string, string> { { "APP_PROXY_FIXTURE_CAPTURE", capture } }, "Claude");
            var backend = new ManagedBackend(area, new FileLog(area), null, null, false, launcher);
            var app = ManagedApp.Defaults()[1]; var settings = new Settings { port = UnusedPort() }; var target = backend.Resolve(app);
            Assert(target.PackageName == "Claude" && target.ExecutablePath == desktop, "Claude desktop package was not resolved.");
            var runtime = new AppRuntime { App = app, Target = target, Located = true };
            try
            {
                runtime.Launch = backend.Launch(app, target, settings); runtime.Processes = backend.Find(target);
                Assert(runtime.OwnedProcess != null, "Claude package launch identity was not recorded.");
                var data = Json.Read(File.ReadAllText(capture)); Assert(((object[])data["arguments"]).Cast<string>().Contains("--no-proxy-server"), "Claude package direct policy was not delivered.");
                backend.Quit(runtime);
            }
            finally { CleanupManaged(backend, target); }
        }

        private static void UnsupportedAdapter()
        {
            var fake = new FakeManagedBackend { ProxyFails = true }; var app = new ManagedApp { adapter = ManagedApp.EnvironmentAdapter, policy = ManagedApp.ProxyPolicy };
            var runtime = new AppRuntime { App = app, Target = new AppTarget { ExecutablePath = fixture } };
            Throws(delegate { new ManagedActions(fake).Restart(runtime, new Settings()); }); Assert(!fake.QuitCalled && !fake.LaunchCalled, "Failed preflight touched the app.");
            fake.ProxyFails = false; app.policy = ManagedApp.DirectPolicy; app.workingDirectory = Path.Combine(directory, "missing-work-directory");
            Throws(delegate { new ManagedActions(fake).Restart(runtime, new Settings()); }); Assert(!fake.QuitCalled, "Missing working directory closed the app.");
            app.workingDirectory = ""; app.adapter = ManagedApp.LaunchOnly; app.policy = ManagedApp.ProxyPolicy;
            Throws(delegate { new ManagedActions(fake).Restart(runtime, new Settings()); }); Assert(!fake.QuitCalled, "Unsupported adapter closed the app.");
        }

        private static void CleanupManaged(IManagedBackend backend, AppTarget target)
        {
            foreach (var identity in backend.Find(target))
            {
                Assert(identity.ExecutablePath.StartsWith(directory + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase), "Cleanup escaped the fixture directory.");
                using (var process = Process.GetProcessById(identity.Id))
                {
                    Assert(process.StartTime.ToUniversalTime().Ticks == identity.StartTimeUtcTicks && Native.ExecutablePath(process.Id) == identity.ExecutablePath, "Fixture identity changed.");
                    foreach (IntPtr window in Native.AppWindows(identity.Id)) Native.RequestClose(window, identity.Id);
                    if (!process.WaitForExit(2000)) { process.Kill(); process.WaitForExit(2000); }
                }
            }
        }

        private static int UnusedPort()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            int port = ((IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();
            return port;
        }

        private static void FixtureLifecycle()
        {
            string capture = Path.Combine(directory, "fixture-capture.json");
            var backend = Backend(FixturePrefix(), capture);
            AppTarget target = backend.Inspect();
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start(20);
            int port = ((IPEndPoint)listener.LocalEndpoint).Port;
            string parentProxy = Environment.GetEnvironmentVariable("HTTP_PROXY");
            try
            {
                LaunchRecord first = backend.Launch(target, port);
                Assert(backend.Find(target).Exists(first.Matches), "Launch record is not live.");
                var captured = Json.Read(File.ReadAllText(capture));
                Assert(backend.Find(target).Exists(value => value.Window.ToInt64() == Convert.ToInt64(captured["window"], CultureInfo.InvariantCulture)),
                    "An overlay or an unrelated window was selected instead of the fixture window.");
                var flags = ((object[])captured["arguments"]).Select(value => (string)value).ToArray();
                Assert(flags.Contains("--proxy-server=http://127.0.0.1:" + port)
                    && flags.Contains("--proxy-bypass-list=localhost;127.0.0.1;[::1]") && flags.Contains("--disable-quic"), "Proxy flags were not delivered.");
                var environment = (Dictionary<string, object>)captured["environment"];
                foreach (string key in new[] { "HTTP_PROXY", "HTTPS_PROXY", "ALL_PROXY", "http_proxy", "https_proxy", "all_proxy" })
                    Assert((string)environment[key] == "http://127.0.0.1:" + port, "Proxy environment missing: " + key);
                Assert((string)environment["NO_PROXY"] == "localhost,127.0.0.1,::1", "Bypass environment was not delivered.");
                Assert(Environment.GetEnvironmentVariable("HTTP_PROXY") == parentProxy, "Parent proxy environment changed.");
                Throws(delegate { new AssistantActions(backend).Restart(target, UnusedPort()); });
                Assert(backend.Find(target).Exists(first.Matches), "Proxy failure closed the existing fixture.");
                backend.Show(target);
                LaunchRecord second = new AssistantActions(backend).Restart(target, port);
                Assert(second.processId != first.processId || second.startTimeUtcTicks != first.startTimeUtcTicks, "Restart did not replace the process.");
                string recordPath = Path.Combine(directory, "persisted-launch.json");
                Json.WriteAtomic(recordPath, second);
                Assert(backend.Find(target).Exists(LaunchRecord.Parse(File.ReadAllText(recordPath)).Matches), "Persisted record was not recognized.");
                backend.QuitGracefully(target);
                Assert(backend.Find(target).Count == 0, "Fixture did not quit normally.");
            }
            finally { listener.Stop(); CleanupFixture(backend, target); }
        }

        private static void PackageFallback()
        {
            string prefix = FixturePrefix()
                + "function Start-Process { [CmdletBinding()] param($FilePath, $ArgumentList, [switch] $PassThru) throw 'fixture direct activation rejected' };\n"
                + "function Invoke-CommandInDesktopPackage { [CmdletBinding()] param($PackageFamilyName, $AppId, $Command, $Args) "
                + "Microsoft.PowerShell.Management\\Start-Process -FilePath $Command -ArgumentList $Args -PassThru | Out-Null };\n";
            var backend = Backend(prefix, Path.Combine(directory, "fallback-capture.json"));
            AppTarget target = backend.Inspect();
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start(20);
            try
            {
                LaunchRecord record = backend.Launch(target, ((IPEndPoint)listener.LocalEndpoint).Port);
                Assert(backend.Find(target).Exists(record.Matches), "Fallback process was not recorded.");
                backend.QuitGracefully(target);
            }
            finally { listener.Stop(); CleanupFixture(backend, target); }
        }

        private static void CleanupFixture(LauncherBackend backend, AppTarget target)
        {
            foreach (var identity in backend.Find(target))
            {
                // Only an exact executable inside this test run may be cleaned up.
                Assert(string.Equals(identity.ExecutablePath, fixture, StringComparison.OrdinalIgnoreCase)
                    && fixture.StartsWith(directory + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase), "Fixture cleanup escaped the test directory.");
                using (var process = Process.GetProcessById(identity.Id))
                {
                    process.CloseMainWindow();
                    if (!process.WaitForExit(2000)) { process.Kill(); process.WaitForExit(2000); }
                }
            }
        }

        private static void Render(Form form, string name)
        {
            using (form)
            {
                form.StartPosition = FormStartPosition.Manual; form.Location = new Point(-20000, -20000); form.ShowInTaskbar = false;
                form.Show(); Application.DoEvents();
                if (form is AssistantForm && !SystemInformation.HighContrast)
                {
                    int color;
                    // Windows 11 supports per-window caption colors; earlier
                    // Windows versions retain their standard native frame.
                    if (DwmGetWindowAttribute(form.Handle, 35, out color, sizeof(int)) == 0)
                    {
                        Assert(color == ColorTranslator.ToWin32(View.Surface), "The caption does not match the content surface.");
                        Assert(DwmGetWindowAttribute(form.Handle, 34, out color, sizeof(int)) == 0 && color == unchecked((int)0xFFFFFFFE), "The colored outer border is still enabled.");
                    }
                    Assert(form.FormBorderStyle != FormBorderStyle.None, "Native window behavior was removed.");
                }
                CreateHandles(form);
                form.PerformLayout();
                using (var bitmap = new Bitmap(form.Width, form.Height))
                {
                    form.DrawToBitmap(bitmap, new Rectangle(Point.Empty, bitmap.Size));
                    bitmap.Save(Path.Combine(Area("previews"), name + ".png"), ImageFormat.Png);
                }
                // Content-only previews avoid DrawToBitmap's classic non-client
                // frame, which does not represent the DWM caption colors.
                if (form is AppEditorForm)
                {
                    using (var content = new Bitmap(form.ClientSize.Width, form.ClientSize.Height))
                    {
                        using (var graphics = Graphics.FromImage(content)) graphics.Clear(View.Surface);
                        foreach (Control child in form.Controls) if (child.Visible) child.DrawToBitmap(content, child.Bounds);
                        content.Save(Path.Combine(Area("previews"), name + "-content.png"), ImageFormat.Png);
                    }
                }
                AssertInside(form);
            }
        }

        private static void CreateHandles(Control control)
        {
            foreach (Control child in control.Controls) { var handle = child.Handle; CreateHandles(child); child.PerformLayout(); }
        }

        private static void AssertInside(Control parent)
        {
            foreach (Control child in parent.Controls)
            {
                if (!child.Visible) continue;
                bool scrolls = parent is ScrollableControl && ((ScrollableControl)parent).AutoScroll;
                Assert(scrolls || (child.Right <= parent.ClientSize.Width + 1 && child.Bottom <= parent.ClientSize.Height + 1),
                    "Control clipped in " + parent.FindForm().Text + "/" + parent.GetType().Name + ": " + child.GetType().Name + " " + child.Text + " " + child.Bounds + " parent=" + parent.ClientSize);
                AssertInside(child);
            }
        }

        private static void EditorAdvancedFields()
        {
            var app = new ManagedApp { name = "Editor fixture", adapter = ManagedApp.EnvironmentAdapter, executable = fixture,
                workingDirectory = Path.GetDirectoryName(fixture), arguments = new List<string> { "two words", "中文参数" } };
            using (var editor = new AppEditorForm(app, false))
            {
                editor.StartPosition = FormStartPosition.Manual; editor.Location = new Point(-20000, -20000); editor.ShowInTaskbar = false; editor.Show(); Application.DoEvents();
                int collapsed = editor.ClientSize.Height;
                Assert(!editor.AdvancedVisible && !editor.DirectoryPath.Visible && !editor.Arguments.Visible, "Advanced fields were not collapsed by default.");
                Assert(editor.DirectoryPath.Text == app.workingDirectory && editor.Arguments.Lines.SequenceEqual(app.arguments), "Collapsing lost existing advanced values.");
                editor.SetAdvancedVisible(true); Application.DoEvents();
                Assert(editor.DirectoryPath.Visible && editor.Arguments.Visible && editor.ClientSize.Height > collapsed, "Expanding did not reveal the advanced fields.");
                editor.Arguments.Text = "edited value\r\n中文参数";
                editor.SetAdvancedVisible(false); Application.DoEvents();
                Assert(!editor.DirectoryPath.Visible && !editor.Arguments.Visible && editor.ClientSize.Height == collapsed, "Collapsing did not restore the compact editor.");
                editor.Save.PerformClick();
                Assert(editor.DialogResult == DialogResult.OK && editor.Selected != null, "Saving the compact editor failed.");
                Assert(editor.Selected.workingDirectory == app.workingDirectory && editor.Selected.arguments.SequenceEqual(new[] { "edited value", "中文参数" }), "Saving hidden fields lost their values.");
            }
        }

        private static void NativeRendering()
        {
            var panel = new MainForm();
            var settings = new Settings();
            var examples = settings.apps.Select(app => new AppRuntime { App = app, Target = new AppTarget { ExecutablePath = fixture }, Located = true }).ToList();
            int policyRequests = 0; panel.PolicyRequested += delegate { policyRequests++; };
            panel.Render(settings, examples, false, true, "界面预览 · 示例数据", "尚未检查", false);
            panel.Render(settings, examples, false, true, "界面预览 · 示例数据", "尚未检查", false);
            Assert(policyRequests == 0, "Rendering changed a saved application policy.");
            Render(panel, "panel");
            var selector = new PolicySelector("键盘契约"); selector.Items.AddRange(new object[] { "直连", "使用代理" }); selector.SelectedIndex = 0;
            int commits = 0; selector.SelectionChangeCommitted += delegate { commits++; };
            selector.SelectedIndex = 1;
            Assert(selector.TabStop, "The policy selector cannot be reached with Tab.");
            Assert(commits == 0, "Setting the policy selector in code fired a user commit.");
            Assert(selector.SelectedText == "使用代理", "The policy selector lost the selected value.");
            Render(new SettingsForm(new Settings(), false, false), "settings");
            Render(new AppEditorForm(settings.apps[1], false), "app-editor");
            var expandedEditor = new AppEditorForm(settings.apps[1], false); expandedEditor.SetAdvancedVisible(true); Render(expandedEditor, "app-editor-expanded");
            foreach (float scale in new[] { 1.25F, 1.5F })
            {
                var scaledEditor = new AppEditorForm(settings.apps[1], false); scaledEditor.SetAdvancedVisible(true); scaledEditor.Scale(new SizeF(scale, scale)); Render(scaledEditor, "app-editor-dpi-" + (int)(scale * 100));
            }
            var empty = new MainForm(); empty.Render(settings, new List<AppRuntime>(), false, true, "隔离示例预览", "端口未检查", false); Render(empty, "empty-library");
            var detail = new MainForm(); detail.Render(settings, examples, false, true, "界面预览 · 示例数据", "本地端口不可连接", true);
            int collapsedHeight = detail.ClientSize.Height; detail.SetDetails(examples[0], settings); Assert(detail.ClientSize.Height > collapsedHeight, "Details collapsed the application list."); Render(detail, "details");
            var minimum = new MainForm(); minimum.Render(settings, examples, false, true, "界面预览 · 示例数据", "尚未检查", false); minimum.Size = minimum.MinimumSize; Render(minimum, "minimum-window");
            var busy = new MainForm(); busy.Render(settings, examples, true, true, "界面预览 · 正在刷新应用库…", "正在检查本地端口…", false);
            Assert(!busy.Add.Enabled && !busy.Configure.Enabled && !busy.Check.Enabled && !busy.RefreshLink.Enabled, "Busy navigation allowed concurrent operations."); Render(busy, "busy");
            var states = settings.Copy(); var stateExamples = states.apps.Select(app => new AppRuntime { App = app, Located = true, Target = new AppTarget { ExecutablePath = fixture } }).ToList();
            var identity = new ProcessIdentity { Id = 42, StartTimeUtcTicks = 123, ExecutablePath = fixture };
            stateExamples[0].Processes.Add(identity); stateExamples[0].Launch = new ManagedLaunch { fingerprint = "previous-configuration", identity = new LaunchRecord { schemaVersion = 1, processId = identity.Id, startTimeUtcTicks = "123", executablePath = fixture, port = settings.port } };
            stateExamples[1].App.adapter = "unsupported-preview";
            var pending = new MainForm(); pending.Render(states, stateExamples, false, true, "界面预览 · 示例数据", "本地端口不可连接 · 示例", true); pending.Size = pending.MinimumSize; Render(pending, "pending-and-unsupported");
            var many = new MainForm(); var manyExamples = new List<AppRuntime>();
            for (int index = 0; index < 18; index++) { var app = new ManagedApp { name = "示例应用 " + (index + 1), adapter = ManagedApp.LaunchOnly }; manyExamples.Add(new AppRuntime { App = app, Located = true }); }
            many.Render(settings, manyExamples, false, true, "界面预览 · 示例数据", "端口未检查", false); many.Size = many.MinimumSize; Render(many, "scrolling-library");
            foreach (float scale in new[] { 1.25F, 1.5F, 2F })
            {
                var scaled = new MainForm(); var longSettings = settings.Copy(); longSettings.apps[0].name = new string('长', 100);
                var longExamples = longSettings.apps.Select(app => new AppRuntime { App = app, Located = true, Target = new AppTarget { ExecutablePath = fixture }, Problem = "入口不可连接 · 请检查本地代理端口（示例）" }).ToList();
                scaled.Render(longSettings, longExamples, false, true, "缩放预览", "端口未检查", false); scaled.Scale(new SizeF(scale, scale)); Render(scaled, "panel-dpi-" + (int)(scale * 100));
            }
            Render(new DiagnosticsForm(delegate { return "界面预览 · 示例数据\r\n代理入口：http://127.0.0.1:7890\r\n本地端口可连接 · 14:32:10\r\nChatGPT · 已按配置启动\r\n网络验证：待验证\r\n日志时间：UTC"; }, delegate { }), "diagnostics");
        }

        // A UI-only workbench: every action uses in-memory sample data. No backend,
        // real application launch, startup registration, or network operation is available.
        private static void InteractivePreview()
        {
            var settings = new Settings();
            using (var panel = new MainForm { AllowClose = true })
            {
                panel.Text += " · 隔离界面预览";
                var examples = settings.apps.Select(app => new AppRuntime { App = app, Located = true, Target = new AppTarget { ExecutablePath = fixture } }).ToList();
                Action render = delegate { panel.Render(settings, examples, false, true, "隔离界面预览 · 示例数据", "端口未检查", false); };
                Action<string> edit = delegate(string id)
                {
                    var current = id == null ? new ManagedApp() : settings.apps.Find(app => app.id == id);
                    using (var dialog = new AppEditorForm(current, id == null))
                    {
                        if (dialog.ShowDialog(panel) != DialogResult.OK) return;
                        if (id == null) { settings.apps.Add(dialog.Selected); examples.Add(new AppRuntime { App = dialog.Selected }); }
                        else { int index = settings.apps.FindIndex(app => app.id == id); settings.apps[index] = dialog.Selected; examples[index].App = dialog.Selected; }
                    }
                    render();
                };
                panel.Add.Click += delegate { edit(null); }; panel.EditRequested += edit;
                panel.Configure.Click += delegate { using (var dialog = new SettingsForm(settings, false, false)) if (dialog.ShowDialog(panel) == DialogResult.OK) settings.port = dialog.Selected.port; render(); };
                panel.Diagnostics.Click += delegate { using (var dialog = new DiagnosticsForm(delegate { return "隔离界面预览 · 示例数据\r\n没有执行真实应用或网络操作。"; }, delegate { })) dialog.ShowDialog(panel); };
                panel.RefreshLink.Click += delegate { render(); };
                panel.Check.Click += delegate { panel.Render(settings, examples, false, true, "隔离界面预览 · 示例数据", "本地端口可连接 · 示例", false); };
                panel.PolicyRequested += delegate(string id, string policy) { settings.apps.Find(app => app.id == id).policy = policy; render(); };
                panel.DetailRequested += delegate(string id) { panel.SetDetails(examples.Find(app => app.App.id == id), settings); };
                panel.PrimaryRequested += delegate { panel.Notice.Text = "隔离界面预览 · 未执行应用启动"; };
                render(); Application.Run(panel);
            }
        }

        private static void TrayLifecycle()
        {
            foreach (bool correctingDefault in new[] { false, true })
            {
            string path = Area(correctingDefault ? "tray-corrected-profile" : "tray-profile");
            if (correctingDefault)
            {
                var previous = new Settings(); previous.apps[1].adapter = ManagedApp.LegacyClaude; previous.apps[1].autoLaunch = true;
                File.WriteAllText(Path.Combine(path, "settings.json"), Json.Serializer.Serialize(previous));
            }
            var fake = new FakeManagedBackend();
            using (var instance = new SingleInstance(path))
            using (var timer = new System.Windows.Forms.Timer { Interval = 1800 })
            {
                var context = new TrayContext(new SettingsStore(path), new FileLog(path), fake, instance, true);
                timer.Tick += delegate { timer.Stop(); context.ExitThread(); };
                timer.Start();
                Application.Run(context);
                context.Dispose();
            }
            Assert(fake.InspectCount == 2 && !fake.LaunchCalled && !fake.QuitCalled, "Default tray startup controlled an app.");
            }
        }
    }
}
