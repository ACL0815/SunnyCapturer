using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using KairosCapture;

internal static class Program
{
    private static int Main(string[] args)
    {
        if (args.Length == 3 && args[0] == "--hold")
        {
            File.WriteAllText(args[1], "ready");
            var watch = Stopwatch.StartNew();
            while (!File.Exists(args[2]) && watch.ElapsedMilliseconds < 10000) Thread.Sleep(10);
            return File.Exists(args[2]) ? 0 : 3;
        }
        if (args.Any(a => a.StartsWith("--restart", StringComparison.Ordinal)))
        {
            int timeout = int.Parse(Environment.GetEnvironmentVariable("FIXTURE_TIMEOUT")!, CultureInfo.InvariantCulture);
            AppRestart.Gate gate = AppRestart.PrepareStartup(args, out _, timeout);
            File.WriteAllText(Environment.GetEnvironmentVariable("FIXTURE_RESULT")!,
                JsonSerializer.Serialize(new { gate = gate.ToString(), initialized = gate == AppRestart.Gate.Ready, path = Environment.ProcessPath }));
            return gate == AppRestart.Gate.Ready ? 0 : 2;
        }
        string root = Path.Combine(Path.GetFullPath(args.Single()), "run-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(root);
        Console.WriteLine(root);
        var results = new List<object>();
        try
        {
            foreach (string scenario in new[] { "wait-for-exit", "already-exited", "creation-changed", "timeout" })
            {
                string directory = Path.Combine(root, scenario); Directory.CreateDirectory(directory);
                string ready = Path.Combine(directory, "ready"), release = Path.Combine(directory, "release"), result = Path.Combine(directory, "result.json");
                var holdInfo = new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = false, CreateNoWindow = true };
                foreach (string arg in new[] { "--hold", ready, release }) holdInfo.ArgumentList.Add(arg);
                using Process parent = Process.Start(holdInfo)!;
                Process? child = null;
                try
                {
                    Require(SpinWait.SpinUntil(() => File.Exists(ready), 3000), "Synthetic parent did not become ready.");
                    long creation = parent.StartTime.ToUniversalTime().Ticks;
                    if (scenario == "already-exited") { File.WriteAllText(release, "exit"); Require(parent.WaitForExit(3000), "Early parent exit failed."); }
                    var info = AppRestart.StartInfo(Environment.ProcessPath, new(parent.Id, creation + (scenario == "creation-changed" ? 1 : 0)));
                    info.CreateNoWindow = true;
                    info.Environment["FIXTURE_RESULT"] = result;
                    info.Environment["FIXTURE_TIMEOUT"] = scenario == "timeout" ? "120" : "3000";
                    Require(info.FileName == Environment.ProcessPath && info.ArgumentList.Count == 3 && info.Arguments == "" &&
                        info.ArgumentList[2] == (creation + (scenario == "creation-changed" ? 1 : 0)).ToString(CultureInfo.InvariantCulture),
                        "Launch must use the exact same apphost path and exact creation ticks in ArgumentList.");
                    child = Process.Start(info)!;
                    if (scenario == "wait-for-exit")
                    {
                        Require(!child.WaitForExit(200) && !File.Exists(result), "Child initialized while the parent was still alive.");
                        File.WriteAllText(release, "exit");
                    }
                    Require(child.WaitForExit(5000), "Child gate exceeded its deadline.");
                    using JsonDocument json = JsonDocument.Parse(File.ReadAllText(result));
                    bool expected = scenario != "timeout";
                    Require(child.ExitCode == (expected ? 0 : 2) && json.RootElement.GetProperty("initialized").GetBoolean() == expected &&
                        json.RootElement.GetProperty("path").GetString() == Environment.ProcessPath,
                        "Child initialization or same-path launch result was wrong.");
                    if (scenario is "timeout" or "creation-changed") Require(!parent.HasExited, "Gate test must retain the other process alive.");
                    File.WriteAllText(release, "exit"); Require(parent.WaitForExit(3000), "Synthetic parent did not exit.");
                    string frozen = File.ReadAllText(result); Thread.Sleep(100);
                    Require(File.ReadAllText(result) == frozen, "Timed-out child initialized late after parent exit.");
                    results.Add(new { scenario, passed = true, childPid = child.Id, exitCode = child.ExitCode, path = info.FileName });
                }
                finally
                {
                    File.WriteAllText(release, "exit");
                    if (child != null) { if (!child.HasExited) child.Kill(); child.Dispose(); }
                    if (!parent.WaitForExit(3000)) parent.Kill();
                }
            }
            File.WriteAllText(Path.Combine(root, "checks.json"), JsonSerializer.Serialize(new { passed = true, results }, new JsonSerializerOptions { WriteIndented = true }));
            return 0;
        }
        catch (Exception ex)
        {
            File.WriteAllText(Path.Combine(root, "checks.json"), JsonSerializer.Serialize(new { passed = false, error = ex.ToString(), results }));
            return 1;
        }
    }
    private static void Require(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
}

namespace KairosCapture
{
    internal static class App
    {
        internal static void LogException(string action, Exception error) => Console.Error.WriteLine(action + " " + error.GetType().Name);
        internal static void LogRestartGate(string diagnostic) => Console.Error.WriteLine("Restart startup " + diagnostic);
    }
}
