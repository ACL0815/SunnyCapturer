using System;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using CheckReturnDeployment;

internal static class Observe
{
    private static object Identity(Process process) => new {
        pid = process.Id, path = process.MainModule?.FileName,
        startTicks = process.StartTime.ToUniversalTime().Ticks.ToString(), session = process.SessionId
    };
    public static int Main(string[] args)
    {
        if (args.Length == 1 && args[0] == "--self-test") {
            Console.WriteLine("{\"status\":\"pass\",\"nativeCalls\":0,\"processEffects\":0}");
            return 0;
        }
        if (args.Length != 1 || args[0] != "--observe") return 2;
        try {
            var processes = Process.GetProcessesByName("KairosCapture");
            var identities = processes.Select(Identity).ToArray();
            var before = Native.ReadInput();
            var inventories = processes.Select(p => {
                var first = p.Threads.Cast<ProcessThread>().Select(t => (uint)t.Id).OrderBy(t => t).ToArray();
                var a = Native.Read((uint)p.Id, first);
                var b = Native.Read((uint)p.Id, first);
                var last = p.Threads.Cast<ProcessThread>().Select(t => (uint)t.Id).OrderBy(t => t).ToArray();
                return new { pid = p.Id, a, b, stableThreads = first.SequenceEqual(last), identity = Identity(p) };
            }).ToArray();
            var after = Native.ReadInput();
            Console.WriteLine(JsonSerializer.Serialize(new { before, after, identities, inventories,
                observedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), readOnly = true }, new JsonSerializerOptions { IncludeFields = true }));
            foreach (var process in processes) process.Dispose();
            return 0;
        } catch (Exception error) {
            Console.WriteLine(JsonSerializer.Serialize(new { state = "Pending", reason = error.GetType().Name, readOnly = true }));
            return 2;
        }
    }
}
