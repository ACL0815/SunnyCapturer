using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32.SafeHandles;
using CheckReturnDeployment;

namespace CheckReturnLive;

internal sealed record Identity(int Pid, string Path, string StartTicks, int Session);
internal sealed record Settings(string Sha256, int Bytes, bool Diagnostics, bool WelcomeShown, string HotkeyKind);
internal sealed record Windows(bool Completed, bool Stable, Native.Window[] Items);
internal sealed record Sample(long ObservedAt, Native.InputSample Input, Identity? Process, int ProcessCount,
    bool IdentityStable, Settings Settings, Windows Windows);
internal sealed record FileProof(string Path, long? Bytes, string? Sha256, string? Kind);

internal static class InstallationProof
{
    internal static void Validate(string exe, FileProof[] expected)
    {
        string root = Path.GetDirectoryName(exe)!;
        var files = new List<FileProof>();
        void Visit(string directory) {
            Guard.Require((File.GetAttributes(directory) & FileAttributes.ReparsePoint) == 0, "reparse installation");
            foreach (string item in Directory.GetFileSystemEntries(directory).OrderBy(p => p, StringComparer.Ordinal)) {
                var attributes = File.GetAttributes(item);
                Guard.Require((attributes & FileAttributes.ReparsePoint) == 0, "reparse installation entry");
                string relative = Path.GetRelativePath(root, item).Replace('\\', '/');
                if ((attributes & FileAttributes.Directory) != 0) { files.Add(new(relative + "/", null, null, "directory")); Visit(item); }
                else { byte[] bytes = File.ReadAllBytes(item); files.Add(new(relative, bytes.Length, Convert.ToHexStringLower(SHA256.HashData(bytes)), null)); }
            }
        }
        Visit(root);
        Guard.Require(expected.Any(f => f.Path == "KairosCapture.exe") &&
            files.OrderBy(f => f.Path, StringComparer.Ordinal).SequenceEqual(expected.OrderBy(f => f.Path, StringComparer.Ordinal)), "complete frozen installation proof mismatch");
    }
}

internal static class Guard
{
    internal static readonly JsonSerializerOptions Json = new() { IncludeFields = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase, PropertyNameCaseInsensitive = true };
    internal static string Encode<T>(T value) => JsonSerializer.Serialize(value, Json);
    internal static bool SamePath(string a, string b) => String.Equals(System.IO.Path.GetFullPath(a), System.IO.Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase);
    internal static bool SameIdentity(Identity a, Identity b) => a.Pid == b.Pid && SamePath(a.Path, b.Path) && a.StartTicks == b.StartTicks && a.Session == b.Session;
    internal static void Require(bool condition, string reason) { if (!condition) throw new InvalidOperationException("Pending " + reason); }
    internal static bool NoOverlay(Windows windows, Identity identity)
    {
        if (!windows.Completed || !windows.Stable) return false;
        var own = windows.Items.Where(w => w.Pid == identity.Pid).Select(w => w.Hwnd).ToHashSet();
        return windows.Items.All(w => w.Exists && w.Hwnd > 0 && w.Thread > 0 && w.Pid > 0 && w.Owner >= 0 && w.Parent >= 0 &&
            (w.Pid != identity.Pid ? !own.Contains(w.Owner) && !own.Contains(w.Parent) :
            w.MetadataKnown && !w.Visible && !w.FullScreen && !String.IsNullOrEmpty(w.Class) &&
            !Regex.IsMatch(w.Title + " " + w.Class, "RegionOverlay|CaptureOverlay|Bearbeit|Edit|Speichern|Save|Output", RegexOptions.IgnoreCase)));
    }
    internal static void Input(Native.InputSample input, uint? token = null)
    {
        Require(input.Known && Double.IsFinite(input.IdleSeconds) && input.IdleSeconds >= 120 &&
            input.Desktop == "WinSta0/Default/Default" && (!token.HasValue || token == input.Token), "input gate");
    }
    internal static void Check(Sample sample, Sample? baseline, string exe, bool stopped)
    {
        Input(sample.Input, baseline?.Input.Token);
        long age = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - sample.ObservedAt;
        Require(age >= 0 && age <= 2000, "stale observation");
        var identity = stopped ? baseline?.Process : sample.Process;
        Require(identity != null && identity.Pid > 0 && System.IO.Path.IsPathFullyQualified(identity.Path) && SamePath(identity.Path, exe) &&
            Regex.IsMatch(identity.StartTicks, "^[1-9][0-9]*$") && identity.Session >= 0 && sample.IdentityStable, "exact process identity");
        Require(stopped ? sample.Process == null && sample.ProcessCount == 0 : sample.ProcessCount == 1, "process count");
        Require(NoOverlay(sample.Windows, identity!) && (!stopped || !sample.Windows.Items.Any(w => w.Pid == identity!.Pid)), "no-overlay inventory");
        Require(sample.Settings.Diagnostics && sample.Settings.WelcomeShown && Regex.IsMatch(sample.Settings.Sha256, "^[a-f0-9]{64}$"), "settings gate");
        if (baseline != null) Require(SameIdentity(identity!, baseline.Process!) && sample.Settings == baseline.Settings, "baseline changed");
    }
    internal static Settings ReadSettings(string file)
    {
        using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var buffer = new MemoryStream(); stream.CopyTo(buffer);
        byte[] bytes = buffer.ToArray();
        using var document = JsonDocument.Parse(bytes);
        var value = document.RootElement;
        bool Flag(string name) => value.TryGetProperty(name, out var property) && property.ValueKind == JsonValueKind.True;
        string kind = !value.TryGetProperty("CheckReturnHotkey", out var hotkey) ? "missing" : hotkey.ValueKind.ToString().ToLowerInvariant();
        return new(Convert.ToHexStringLower(SHA256.HashData(bytes)), bytes.Length, Flag("OverlayDiagnosticsEnabled"), Flag("WelcomeShown"), kind);
    }
    internal static Windows Map(Native.Inventory first, Native.Inventory second, bool stableThreads)
    {
        var a = first.Windows.OrderBy(w => w.Hwnd).ToArray();
        var b = second.Windows.OrderBy(w => w.Hwnd).ToArray();
        return new(first.Completed && second.Completed, stableThreads && Encode(a) == Encode(b), b);
    }
}

internal interface ILease : IDisposable
{
    Identity Read();
    bool Exited { get; }
    void TerminateAndWait();
}

internal sealed class RetainedProcess : ILease
{
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] private static extern bool QueryFullProcessImageNameW(SafeProcessHandle process, uint flags, StringBuilder text, ref uint size);
    [DllImport("kernel32.dll", SetLastError = true)] private static extern bool GetProcessTimes(SafeProcessHandle process, out long creation, out long exit, out long kernel, out long user);
    [DllImport("kernel32.dll", SetLastError = true)] private static extern uint GetProcessId(SafeProcessHandle process);
    [DllImport("kernel32.dll", SetLastError = true)] private static extern bool ProcessIdToSessionId(uint pid, out uint session);
    [DllImport("kernel32.dll", SetLastError = true)] private static extern bool TerminateProcess(SafeProcessHandle process, uint exitCode);
    [DllImport("kernel32.dll", SetLastError = true)] private static extern uint WaitForSingleObject(SafeProcessHandle process, uint milliseconds);
    private readonly Process process;
    private readonly SafeProcessHandle handle;
    internal RetainedProcess(Process process)
    {
        this.process = process;
        handle = process.SafeHandle;
        Guard.Require(!handle.IsInvalid && !handle.IsClosed, "retained handle unavailable");
    }
    public bool Exited => WaitForSingleObject(handle, 0) == 0;
    public Identity Read()
    {
        Guard.Require(!Exited, "retained process exited");
        var text = new StringBuilder(32768); uint length = (uint)text.Capacity;
        uint pid = GetProcessId(handle);
        Guard.Require(pid > 0 && QueryFullProcessImageNameW(handle, 0, text, ref length), "handle path unavailable");
        Guard.Require(GetProcessTimes(handle, out long creation, out _, out _, out _), "handle start time unavailable");
        Guard.Require(ProcessIdToSessionId(pid, out uint session), "handle session unavailable");
        Guard.Require(!Exited, "retained process exited during identity read");
        return new((int)pid, text.ToString(), DateTime.FromFileTimeUtc(creation).Ticks.ToString(), (int)session);
    }
    public void TerminateAndWait()
    {
        Guard.Require(!Exited, "retained process already exited");
        if (!TerminateProcess(handle, 0)) throw new IOException("Exact retained-handle termination failed", Marshal.GetLastWin32Error());
        if (WaitForSingleObject(handle, 5000) != 0) throw new IOException("Exact process exit is unconfirmed");
    }
    public void Dispose() => process.Dispose();
}

internal sealed class BoundSession : IDisposable
{
    private readonly ILease lease;
    private readonly Func<Sample> sample;
    private readonly Func<Native.InputSample> input;
    private readonly Func<Settings> settings;
    private readonly Func<string, Identity> launch;
    private readonly Action<string, FileProof[]> validateFiles;
    private readonly Func<bool> noSuccessor;
    private readonly string exe;
    private Sample? baseline;
    private bool stopped;
    private bool stopAttempted;
    private bool startAttempted;
    internal Identity? StoppedIdentity { get; private set; }
    internal Identity? StartedIdentity { get; private set; }
    internal object Effects {
        get {
            string status = stopAttempted ? "unknown" : "not-attempted";
            if (stopAttempted) {
                try {
                    if (lease.Exited) { stopped = true; StoppedIdentity ??= baseline!.Process; status = "confirmed-stopped"; }
                    else if (Guard.SameIdentity(lease.Read(), baseline!.Process!)) status = "confirmed-running";
                } catch (Exception) { }
            }
            return new { stopAttempted, stopStatus = status, stoppedIdentity = StoppedIdentity, startAttempted, startedIdentity = StartedIdentity };
        }
    }
    internal BoundSession(ILease lease, Func<Sample> sample, Func<Native.InputSample> input, Func<Settings> settings, Func<string, Identity> launch, string exe,
        Action<string, FileProof[]>? validateFiles = null, Func<bool>? noSuccessor = null)
    { this.lease = lease; this.sample = sample; this.input = input; this.settings = settings; this.launch = launch; this.exe = exe;
        this.validateFiles = validateFiles ?? ((_, _) => { }); this.noSuccessor = noSuccessor ?? (() => true); }
    internal Sample Observe()
    {
        Sample value = sample();
        if (baseline == null) {
            try { Guard.Check(value, null, exe, false); baseline = value; }
            catch (InvalidOperationException) { }
        }
        return value;
    }
    private void Immediate(bool expectedStopped)
    {
        Guard.Require(baseline != null, "baseline missing");
        var current = sample();
        Guard.Check(current, baseline, exe, expectedStopped);
        Guard.Require(expectedStopped ? lease.Exited : Guard.SameIdentity(lease.Read(), baseline!.Process!), "retained binding changed");
        Guard.Require(settings() == baseline!.Settings, "settings changed immediately before effect");
        Guard.Require(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - current.ObservedAt <= 2000, "observation became stale before effect");
        Guard.Input(input(), baseline.Input.Token);
    }
    internal Identity Stop(Identity expected)
    {
        Guard.Require(!stopAttempted && !stopped && baseline?.Process != null && Guard.SameIdentity(expected, baseline.Process), "stop identity mismatch");
        Immediate(false);
        stopAttempted = true;
        lease.TerminateAndWait();
        stopped = true;
        StoppedIdentity = expected;
        return expected;
    }
    internal Identity Start(string path, FileProof[] files)
    {
        Guard.Require(stopped && !startAttempted && Guard.SamePath(path, exe), "start identity mismatch");
        startAttempted = true;
        Guard.Require(lease.Exited && noSuccessor(), "retained process not stopped or successor present");
        Guard.Require(settings() == baseline!.Settings && baseline.Settings.Diagnostics && baseline.Settings.WelcomeShown, "settings changed before mandatory restart");
        validateFiles(exe, files);
        Guard.Require(settings() == baseline.Settings, "settings changed immediately before mandatory restart");
        Identity started = launch(exe);
        StartedIdentity = started;
        Guard.Require(Guard.SamePath(started.Path, exe) && started.Session == baseline!.Process!.Session && started.Pid > 0 &&
            Int64.Parse(started.StartTicks) > Int64.Parse(baseline!.Process!.StartTicks), "launched identity mismatch");
        Guard.Require(settings() == baseline!.Settings, "settings changed after launch");
        return started;
    }
    public void Dispose() => lease.Dispose();
}

internal sealed class LiveRuntime : IDisposable
{
    private readonly RetainedProcess retained;
    private readonly Identity bound;
    private readonly string settings;
    internal BoundSession Session { get; }
    private static Process[] Processes() => Process.GetProcessesByName("KairosCapture");
    internal LiveRuntime(string exe, string settings)
    {
        this.settings = settings;
        var candidates = Processes();
        try {
            Guard.Require(candidates.Length == 1, "exactly one product process required");
            retained = new RetainedProcess(candidates[0]);
            bound = retained.Read();
        } catch (Exception error) {
            foreach (var p in candidates) p.Dispose();
            throw new InvalidOperationException(error.Message.StartsWith("Pending") ? error.Message : "Pending retained process observation unavailable " + error.GetType().Name);
        }
        Session = new BoundSession(retained, Sample, Native.ReadInput, () => Guard.ReadSettings(settings), Launch, exe, InstallationProof.Validate, NoSuccessor);
    }
    private static bool NoSuccessor()
    {
        var candidates = Processes();
        try { return candidates.Length == 0; } finally { foreach (var p in candidates) p.Dispose(); }
    }
    private Sample Sample()
    {
        try { return ReadSample(); }
        catch (Exception error) { throw new InvalidOperationException("Pending native observation unavailable " + error.GetType().Name); }
    }
    private Sample ReadSample()
    {
        long observedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var before = Native.ReadInput();
        var processes = Processes();
        try {
            Identity? identity = retained.Exited ? null : retained.Read();
            uint[] threads = identity == null ? Array.Empty<uint>() : processes.Single(p => p.Id == bound.Pid).Threads.Cast<ProcessThread>().Select(t => (uint)t.Id).OrderBy(t => t).ToArray();
            var first = Native.Read((uint)bound.Pid, threads);
            var second = Native.Read((uint)bound.Pid, threads);
            uint[] lastThreads = identity == null ? Array.Empty<uint>() : processes.Single(p => p.Id == bound.Pid).Threads.Cast<ProcessThread>().Select(t => (uint)t.Id).OrderBy(t => t).ToArray();
            var config = Guard.ReadSettings(settings);
            var after = Native.ReadInput();
            var nowProcesses = Processes();
            try {
                bool stable = identity == null ? retained.Exited && processes.Length == 0 && nowProcesses.Length == 0 :
                    processes.Length == 1 && nowProcesses.Length == 1 && processes[0].Id == bound.Pid && nowProcesses[0].Id == bound.Pid &&
                    bound.Session == Process.GetCurrentProcess().SessionId && Guard.SameIdentity(identity, retained.Read());
                if (!before.Known || before.Token != after.Token || before.Desktop != after.Desktop) after.Known = false;
                return new(observedAt, after, identity, nowProcesses.Length, stable, config, Guard.Map(first, second, threads.SequenceEqual(lastThreads)));
            } finally { foreach (var p in nowProcesses) p.Dispose(); }
        } finally { foreach (var p in processes) p.Dispose(); }
    }
    private Identity Launch(string exe)
    {
        using var launched = DetachedLaunch.Start(exe);
        Identity identity = launched.Read();
        var candidates = Processes();
        try { Guard.Require(candidates.Length == 1 && candidates[0].Id == identity.Pid, "launched process is not the sole instance"); }
        finally { foreach (var p in candidates) p.Dispose(); }
        return identity;
    }
    public void Dispose() => Session.Dispose();
}

internal sealed record HostConfig(string Exe, string Settings, string Pipe, string Node, string Worker, string Config, string Dotnet, string Helper);
internal static class Program
{
    internal static async Task<int> Main(string[] args)
    {
        try {
            if (args.Length is 1 or 2 && args[0] == "--self-test") return SelfTest.Run(args.Length == 2 ? args[1] : null);
            if (args.Length == 4 && args[0] == "--owned-launch") {
                using var owned = DetachedLaunch.Start(args[1], args[2], "--owned-fixture", args[3]);
                Console.WriteLine(Guard.Encode(new { state = "OwnedLaunched", identity = owned.Read() })); return 0;
            }
            if (args.Length == 2 && args[0] == "--owned-fixture") return await OwnedFixture(args[1]);
            if (args.Length == 3 && args[0] == "--rpc") return Rpc(args[1], args[2]);
            if (args.Length == 3 && (args[0] == "--observe" || args[0] == "--preflight")) {
                using var runtime = new LiveRuntime(args[1], args[2]);
                var sample = runtime.Session.Observe();
                string? reason = null;
                try { Guard.Check(sample, null, args[1], false); } catch (InvalidOperationException error) { reason = error.Message; }
                Console.WriteLine(Guard.Encode(new { state = reason == null ? "Ready" : "Pending", reason, sample, readOnly = true, processEffects = 0 })); return reason == null ? 0 : 2;
            }
            if (args.Length == 2 && args[0] == "--host") return await Host(args[1]);
            if (args.Length == 2 && args[0] == "--mock-host") return await Host(args[1], true);
            throw new ArgumentException("Use --self-test, --observe EXE SETTINGS, or the Node deployment entry point");
        } catch (Exception error) {
            bool readOnly = args.Length > 0 && (args[0] == "--observe" || args[0] == "--preflight");
            Console.WriteLine(Guard.Encode(new { state = error.Message.StartsWith("Pending") ? "Pending" : "Failed", reason = error.Message, readOnly,
                processEffects = readOnly ? (object)0 : "inspect the host and worker receipts" }));
            return error.Message.StartsWith("Pending") ? 2 : 1;
        }
    }
    private static int Rpc(string pipe, string request)
    {
        using var client = new NamedPipeClientStream(".", pipe, PipeDirection.InOut, PipeOptions.CurrentUserOnly);
        client.Connect(5000);
        using var writer = new StreamWriter(client, new UTF8Encoding(false), 4096, true) { AutoFlush = true };
        using var reader = new StreamReader(client, Encoding.UTF8, false, 4096, true);
        writer.WriteLine(request);
        Console.WriteLine(reader.ReadLine() ?? throw new IOException("Live host disconnected")); return 0;
    }
    private static async Task Serve(HostConfig config, BoundSession session, CancellationToken cancellation)
    {
        while (!cancellation.IsCancellationRequested) {
            using var pipe = new NamedPipeServerStream(config.Pipe, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
            await pipe.WaitForConnectionAsync(cancellation);
            using var reader = new StreamReader(pipe, Encoding.UTF8, false, 4096, true);
            using var writer = new StreamWriter(pipe, new UTF8Encoding(false), 4096, true) { AutoFlush = true };
            object response;
            try {
                using var request = JsonDocument.Parse(await reader.ReadLineAsync(cancellation) ?? throw new IOException("Empty request"));
                var value = request.RootElement;
                object result = value.GetProperty("method").GetString() switch {
                    "observe" => session.Observe(),
                    "stop" => session.Stop(value.GetProperty("identity").Deserialize<Identity>(Guard.Json)!),
                    "start" => session.Start(value.GetProperty("path").GetString()!, value.GetProperty("files").Deserialize<FileProof[]>(Guard.Json)!),
                    "effects" => session.Effects,
                    _ => throw new ArgumentException("Unknown adapter operation")
                };
                response = new { ok = true, result, effects = session.Effects };
            } catch (Exception error) { response = new { ok = false, error = error.Message, effects = session.Effects }; }
            try { await writer.WriteLineAsync(Guard.Encode(response)); }
            catch (IOException) { }
        }
    }
    private static async Task<int> OwnedFixture(string directory)
    {
        var own = Process.GetCurrentProcess();
        var removed = Environment.GetEnvironmentVariables().Keys.Cast<string>().Where(DetachedLaunch.HelperVariable).ToArray();
        File.WriteAllText(Path.Combine(directory, "ready.json"), Guard.Encode(new { pid = own.Id, ticks = own.StartTime.ToUniversalTime().Ticks.ToString(),
            helperVariables = removed, ordinary = Environment.GetEnvironmentVariable("KAIROS_ORDINARY_FIXTURE_TOKEN"),
            stdin = DetachedLaunch.GetStdHandle(-10).ToInt64(), stdout = DetachedLaunch.GetStdHandle(-11).ToInt64(), stderr = DetachedLaunch.GetStdHandle(-12).ToInt64(),
            stdinType = DetachedLaunch.GetFileType(DetachedLaunch.GetStdHandle(-10)), stdoutType = DetachedLaunch.GetFileType(DetachedLaunch.GetStdHandle(-11)), stderrType = DetachedLaunch.GetFileType(DetachedLaunch.GetStdHandle(-12)),
            alive = true, gui = false }));
        var timer = Stopwatch.StartNew();
        while (!File.Exists(Path.Combine(directory, "stop")) && timer.ElapsedMilliseconds < 60000) await Task.Delay(20);
        File.WriteAllText(Path.Combine(directory, "exited.json"), Guard.Encode(new { pid = own.Id, cleanExit = true }));
        return 0;
    }
    private static async Task<int> Host(string file, bool mock = false)
    {
        var config = JsonSerializer.Deserialize<HostConfig>(File.ReadAllText(file), Guard.Json) ?? throw new ArgumentException("Missing host configuration");
        using var runtime = mock ? null : new LiveRuntime(config.Exe, config.Settings);
        using var synthetic = mock ? SelfTest.MockSession(config.Exe) : null;
        using var cancellation = new CancellationTokenSource();
        Task server = Serve(config, mock ? synthetic! : runtime!.Session, cancellation.Token);
        var info = new ProcessStartInfo(config.Node) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
        info.ArgumentList.Add(config.Worker); info.ArgumentList.Add(mock ? "--bridge" : "--worker"); info.ArgumentList.Add(config.Config);
        using var worker = Process.Start(info) ?? throw new IOException("Transaction worker did not start");
        Task output = worker.StandardOutput.BaseStream.CopyToAsync(Console.OpenStandardOutput());
        Task errors = worker.StandardError.BaseStream.CopyToAsync(Console.OpenStandardError());
        await worker.WaitForExitAsync();
        await Task.WhenAll(output, errors);
        cancellation.Cancel();
        try { await server; } catch (OperationCanceledException) { }
        return worker.ExitCode;
    }
}

internal static class SelfTest
{
    private sealed class FakeLease : ILease
    {
        internal Identity Identity = new(41, @"C:\synthetic\KairosCapture.exe", "123456789", 1);
        internal int Stops;
        public bool Exited { get; private set; }
        public Identity Read() => Identity;
        public void TerminateAndWait() { Stops++; Exited = true; }
        public void Dispose() { }
    }
    internal static BoundSession MockSession(string exe)
    {
        var lease = new FakeLease { Identity = new(41, exe, "123456789", 1) };
        Native.InputSample Input() => new() { Known = true, Token = 123, IdleSeconds = 120, Desktop = "WinSta0/Default/Default" };
        var config = new Settings(new string('a', 64), 71, true, true, "missing");
        Sample Sample() => new(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), Input(), lease.Exited ? null : lease.Identity,
            lease.Exited ? 0 : 1, true, config, new(true, true, Array.Empty<Native.Window>()));
        return new(lease, Sample, Input, () => config, path => new(42, path, "123456790", 1), exe);
    }
    internal static int Run(string? output = null)
    {
        var results = new List<string>();
        void Assert(bool value, string name) { if (!value) throw new Exception("Self-test failed " + name); }
        void Test(string name, Action test) { test(); results.Add(name); }
        Native.InputSample Input() => new() { Known = true, Token = 123, IdleSeconds = 120, Desktop = "WinSta0/Default/Default" };
        var config = new Settings(new string('a', 64), 71, true, true, "missing");
        Sample Sample(FakeLease lease) => new(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), Input(), lease.Exited ? null : lease.Identity, lease.Exited ? 0 : 1, true, config, new(true, true, Array.Empty<Native.Window>()));
        void Reject(Action action) { bool rejected = false; try { action(); } catch (InvalidOperationException) { rejected = true; } Assert(rejected, "expected rejection"); }
        Test("retained lease binds the exact stop identity and observes stopped and started identities", () => {
            var lease = new FakeLease(); int starts = 0;
            using var session = new BoundSession(lease, () => Sample(lease), Input, () => config, path => { starts++; return new(42, path, "123456790", 1); }, lease.Identity.Path);
            session.Observe(); Assert(session.Stop(lease.Identity) == lease.Identity && lease.Stops == 1, "retained stop");
            Assert(session.Observe().Process == null, "stopped mapping");
            Assert(session.Start(lease.Identity.Path, Array.Empty<FileProof>()).Pid == 42 && starts == 1, "started mapping");
            Reject(() => session.Stop(lease.Identity)); Reject(() => session.Start(lease.Identity.Path, Array.Empty<FileProof>()));
        });
        foreach (string mutation in new[] { "input", "stale", "path", "start", "session", "settings", "overlay", "visible", "unknown", "successor", "immediate-input", "immediate-settings", "retained-path", "retained-start" }) Test("refuses " + mutation + " before effect", () => {
            var lease = new FakeLease(); bool changed = false; int launches = 0;
            Sample Read() {
                var value = Sample(lease);
                if (!changed) return value;
                return mutation switch {
                    "input" => value with { Input = new() { Known = true, Token = 124, IdleSeconds = 120, Desktop = "WinSta0/Default/Default" } },
                    "stale" => value with { ObservedAt = value.ObservedAt - 2001 },
                    "path" => value with { Process = value.Process! with { Path = @"C:\other\KairosCapture.exe" } },
                    "start" => value with { Process = value.Process! with { StartTicks = "888888888" } },
                    "session" => value with { Process = value.Process! with { Session = 2 } },
                    "successor" => value with { Process = value.Process! with { Pid = 99 } },
                    "settings" => value with { Settings = config with { Sha256 = new string('b', 64) } },
                    "overlay" or "visible" or "unknown" => value with { Windows = new(true, true, new[] { new Native.Window { Hwnd = 1, Pid = 41, Thread = 2, Exists = true, MetadataKnown = mutation != "unknown", Class = "HwndWrapper", Title = mutation == "overlay" ? "RegionOverlay" : "", Visible = mutation == "visible" } }) },
                    _ => value
                };
            }
            Native.InputSample LastInput() { var value = Input(); if (changed && mutation == "immediate-input") value.Token++; return value; }
            using var session = new BoundSession(lease, Read, LastInput, () => changed && mutation == "immediate-settings" ? config with { Bytes = 72 } : config,
                path => { launches++; return new(42, path, "123456790", 1); }, lease.Identity.Path);
            Identity original = lease.Identity;
            session.Observe(); changed = true;
            if (mutation == "retained-path") lease.Identity = lease.Identity with { Path = @"C:\other\KairosCapture.exe" };
            if (mutation == "retained-start") lease.Identity = lease.Identity with { StartTicks = "888888888" };
            Reject(() => session.Stop(original)); Assert(lease.Stops == 0 && launches == 0, "no process effect");
        });
        Test("maps native inventory and rejects instability and associated foreign windows", () => {
            var window = new Native.Window { Hwnd = 1, Pid = 41, Thread = 2, Exists = true, MetadataKnown = true, Class = "HwndWrapper" };
            var a = new Native.Inventory { Completed = true, Windows = new() { window } };
            var b = new Native.Inventory { Completed = true, Windows = new() { window } };
            Assert(Guard.NoOverlay(Guard.Map(a, b, true), new FakeLease().Identity), "mapped hidden window");
            Assert(!Guard.NoOverlay(Guard.Map(a, b, false), new FakeLease().Identity), "thread instability");
            b.Windows = new() { window, new() { Hwnd = 2, Pid = 99, Thread = 3, Exists = true, Owner = 1 } };
            Assert(!Guard.Map(a, b, true).Stable, "changed native inventory");
            Assert(!Guard.NoOverlay(Guard.Map(b, b, true), new FakeLease().Identity), "associated foreign window");
            b.Completed = false; Assert(!Guard.Map(b, b, true).Completed, "native ambiguity");
        });
        Test("mandatory restart ignores input after confirmed stop and starts exactly once", () => {
            var lease = new FakeLease(); bool changed = false; int starts = 0;
            Native.InputSample ReadInput() { var value = Input(); if (changed) value.Token++; return value; }
            using var session = new BoundSession(lease, () => Sample(lease), ReadInput, () => config, path => { starts++; return new(42, path, "123456790", 1); }, lease.Identity.Path);
            session.Observe(); session.Stop(lease.Identity); changed = true;
            Assert(session.Start(lease.Identity.Path, Array.Empty<FileProof>()).Pid == 42 && starts == 1, "mandatory restart");
            Reject(() => session.Start(lease.Identity.Path, Array.Empty<FileProof>())); Assert(starts == 1, "single restart");
        });
        foreach (string mutation in new[] { "settings", "successor", "files", "uncertain-launch" }) Test("mandatory restart preserves " + mutation + " protection without retry", () => {
            var lease = new FakeLease(); bool changed = false; int starts = 0;
            using var session = new BoundSession(lease, () => Sample(lease), Input, () => changed && mutation == "settings" ? config with { WelcomeShown = false } : config,
                path => { starts++; if (mutation == "uncertain-launch") throw new IOException("uncertain launch"); return new(42, path, "123456790", 1); }, lease.Identity.Path,
                (_, _) => { if (changed && mutation == "files") Guard.Require(false, "frozen files"); }, () => !(changed && mutation == "successor"));
            session.Observe(); session.Stop(lease.Identity); changed = true;
            bool rejected = false;
            try { session.Start(lease.Identity.Path, Array.Empty<FileProof>()); } catch (Exception) { rejected = true; }
            Assert(rejected && starts == (mutation == "uncertain-launch" ? 1 : 0), "launch protected");
            Reject(() => session.Start(lease.Identity.Path, Array.Empty<FileProof>()));
        });
        if (output != null) Test("complete installation proof rejects added changed deleted and reparse files", () => {
            string allowed = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../.."));
            string directory = Path.GetFullPath(output);
            Guard.Require(directory.StartsWith(allowed + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase), "synthetic proof output outside preparation root");
            Directory.CreateDirectory(directory);
            string exe = Path.Combine(directory, "KairosCapture.exe"), resource = Path.Combine(directory, "resource.bin");
            File.WriteAllText(exe, "synthetic exe"); File.WriteAllText(resource, "synthetic resource");
            FileProof Proof(string file) { byte[] bytes = File.ReadAllBytes(file); return new(Path.GetFileName(file), bytes.Length, Convert.ToHexStringLower(SHA256.HashData(bytes)), null); }
            var proof = new[] { Proof(exe), Proof(resource) };
            InstallationProof.Validate(exe, proof);
            File.WriteAllText(Path.Combine(directory, "extra"), "added"); Reject(() => InstallationProof.Validate(exe, proof)); File.Delete(Path.Combine(directory, "extra"));
            File.WriteAllText(resource, "changed"); Reject(() => InstallationProof.Validate(exe, proof));
            File.Delete(resource); Reject(() => InstallationProof.Validate(exe, proof)); File.WriteAllText(resource, "synthetic resource");
            string link = Path.Combine(Path.GetDirectoryName(directory)!, "proof-junction", "KairosCapture.exe");
            Reject(() => InstallationProof.Validate(link, proof)); InstallationProof.Validate(exe, proof);
        });
        Console.WriteLine(Guard.Encode(new { status = "pass", assertions = results.Count, nativeCalls = 0, processEffects = 0, results }));
        return 0;
    }
}
