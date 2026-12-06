using System;
using System.Collections.Generic;
using System.IO;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using Expression = System.Linq.Expressions.Expression;

public static class Program
{
    private static readonly ManualResetEventSlim SinkEntered = new(false);
    private static readonly ManualResetEventSlim ReleaseSink = new(false);
    private static object WrittenResult = null!;
    private static bool SinkWatchdogExpired;

    [STAThread]
    public static int Main(string[] args)
    {
        var result = new Dictionary<string, object?>();
        try
        {
            string artifact = Path.GetFullPath(args[0]);
            string scenario = args[1];
            result["artifact"] = artifact;
            result["artifactSha256"] = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(artifact)));
            result["scenario"] = scenario;
            result["pid"] = Environment.ProcessId;
            result["apartment"] = Thread.CurrentThread.GetApartmentState().ToString();
            AssemblyLoadContext.Default.Resolving += (_, name) =>
            {
                string candidate = Path.Combine(Path.GetDirectoryName(artifact)!, name.Name + ".dll");
                return File.Exists(candidate) ? AssemblyLoadContext.Default.LoadFromAssemblyPath(candidate) : null;
            };
            Assembly assembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(artifact);
            Type appType = assembly.GetType("KairosCapture.App", true)!;
            var app = (Application)Activator.CreateInstance(appType)!;
            FieldInfo Field(string name) => appType.GetField(name, BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance)!;
            Task QueueTask() => (Task)Field("_sessionWrites").GetValue(null)!;
            MethodInfo onExit = appType.GetMethod("OnExit", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;
            using var exitReturned = new ManualResetEventSlim(false);
            bool NoStartupState() => app.Windows.Count == 0 && app.MainWindow is null &&
                Field("_tray").GetValue(app) is null && Field("_trayMenu").GetValue(app) is null &&
                !(bool)Field("_diagnostics").GetValue(app)!;
            result["startupStateAbsentBefore"] = NoStartupState();
            Require(NoStartupState(), "App must remain unstarted with no windows or tray.");
            Task initialTask = QueueTask();
            Require(initialTask.IsCompleted && (int)Field("_pendingSessionWrites").GetValue(null)! == 0,
                "Fresh process must start with a completed, unused session queue.");
            result["initialTaskIsCompletedTask"] = ReferenceEquals(initialTask, Task.CompletedTask);
            Require(ReferenceEquals(initialTask, Task.CompletedTask), "The fresh queue must retain Task.CompletedTask.");

            void Exit()
            {
                var exitArgs = (ExitEventArgs)Activator.CreateInstance(typeof(ExitEventArgs),
                    BindingFlags.Instance | BindingFlags.NonPublic, null, new object[] { 0 }, null)!;
                try { onExit.Invoke(app, new object[] { exitArgs }); }
                finally { exitReturned.Set(); }
            }

            if (scenario is "completed-never-used" or "completed-used")
            {
                if (scenario == "completed-used") Field("_sessionWrites").SetValue(null, Task.FromResult(17));
                Task completedTask = QueueTask();
                object gate = Field("SessionQueueGate").GetValue(null)!;
                using var gateHeld = new ManualResetEventSlim(false);
                bool returnedWhileGateHeld = false;
                var holder = new Thread(() =>
                {
                    lock (gate)
                    {
                        gateHeld.Set();
                        returnedWhileGateHeld = exitReturned.Wait(TimeSpan.FromSeconds(3));
                    }
                }) { IsBackground = true };
                holder.Start();
                Require(gateHeld.Wait(TimeSpan.FromSeconds(5)), "Gate holder did not start.");
                Exit();
                Require(holder.Join(TimeSpan.FromSeconds(5)), "Gate holder did not exit.");
                result["exitReturnedWhileGateHeld"] = returnedWhileGateHeld;
                result["gateHolderWatchdogExpired"] = !returnedWhileGateHeld;
                result["queueReferenceUnchanged"] = ReferenceEquals(completedTask, QueueTask());
                Require(ReferenceEquals(completedTask, QueueTask()), "Exit must leave the completed queue unchanged.");
                Require(returnedWhileGateHeld, "OnExit blocked on SessionQueueGate for a completed queue.");
            }
            else if (scenario is "pending-completes" or "pending-bounded")
            {
                MethodInfo enqueue = appType.GetMethod("QueueOverlaySession", BindingFlags.NonPublic | BindingFlags.Static)!;
                Type sinkType = enqueue.GetParameters()[1].ParameterType;
                Type writeResultType = sinkType.GenericTypeArguments[1];
                Type statusType = writeResultType.GetProperty("Status")!.PropertyType;
                WrittenResult = Activator.CreateInstance(writeResultType, Enum.Parse(statusType, "Written"), 0)!;
                ParameterExpression row = Expression.Parameter(typeof(string));
                Delegate sink = Expression.Lambda(sinkType,
                    Expression.Convert(Expression.Call(typeof(Program).GetMethod(nameof(AcceptWrite))!, row), writeResultType), row).Compile();
                Task pending = (Task)enqueue.Invoke(null, new object[] { "synthetic-exit-check", sink })!;
                Require(SinkEntered.Wait(TimeSpan.FromSeconds(5)), "Accepted write did not reach the synthetic sink.");
                result["acceptedWritePendingBeforeExit"] = !pending.IsCompleted;
                Require(!pending.IsCompleted && (int)Field("_pendingSessionWrites").GetValue(null)! == 1,
                    "The accepted write must be pending at exit.");
                bool observedExitWait = false;
                Thread? observer = null;
                using var exitInvoked = new ManualResetEventSlim(false);
                if (scenario == "pending-completes")
                {
                    Thread uiThread = Thread.CurrentThread;
                    observer = new Thread(() =>
                    {
                        if (exitInvoked.Wait(TimeSpan.FromSeconds(5)))
                        {
                            bool observed = SpinWait.SpinUntil(() => exitReturned.IsSet ||
                                (uiThread.ThreadState & ThreadState.WaitSleepJoin) != 0, TimeSpan.FromSeconds(3));
                            observedExitWait = observed && !exitReturned.IsSet;
                        }
                        ReleaseSink.Set();
                    }) { IsBackground = true };
                    observer.Start();
                }
                exitInvoked.Set();
                Exit();
                bool incompleteOnReturn = !pending.IsCompleted;
                result["pendingOnExitReturn"] = incompleteOnReturn;
                result["observedExitWaitBeforeCompletingWrite"] = observedExitWait;
                result["sinkWatchdogExpired"] = SinkWatchdogExpired;
                ReleaseSink.Set();
                if (observer is not null) Require(observer.Join(TimeSpan.FromSeconds(5)), "Write observer did not exit.");
                Require(pending.Wait(TimeSpan.FromSeconds(5)), "Accepted write did not complete after release.");
                result["acceptedWriteCompleted"] = pending.IsCompletedSuccessfully;
                result["pendingWritesAfterCompletion"] = Field("_pendingSessionWrites").GetValue(null);
                object lastWrite = appType.GetProperty("LastSessionWrite", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
                result["lastWriteStatus"] = writeResultType.GetProperty("Status")!.GetValue(lastWrite)!.ToString();
                Require(!SinkWatchdogExpired, "Exit did not return until the synthetic sink watchdog released it.");
                Require(pending.IsCompletedSuccessfully && (int)Field("_pendingSessionWrites").GetValue(null)! == 0,
                    "The accepted write must finish and leave no pending writes.");
                Require((string)result["lastWriteStatus"]! == "Written", "The accepted write result must remain Written.");
                if (scenario == "pending-completes")
                    Require(observedExitWait && !incompleteOnReturn, "OnExit must drain the accepted write before returning.");
                else
                    Require(incompleteOnReturn, "The bounded drain must return while a sink remains blocked.");
            }
            else throw new ArgumentException("Unknown scenario.");

            result["startupStateAbsentAfter"] = NoStartupState();
            result["isExiting"] = appType.GetProperty("IsExiting")!.GetValue(app);
            Require(NoStartupState() && (bool)result["isExiting"]!, "OnExit must complete without showing or starting the app.");
            result["passed"] = true;
            Console.WriteLine(JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
            return 0;
        }
        catch (Exception error)
        {
            result["passed"] = false;
            result["error"] = error.ToString();
            Console.WriteLine(JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
            return 1;
        }
        finally { ReleaseSink.Set(); }
    }

    public static object AcceptWrite(string row)
    {
        Require(row == "synthetic-exit-check", "Unexpected synthetic row.");
        SinkEntered.Set();
        SinkWatchdogExpired = !ReleaseSink.Wait(TimeSpan.FromSeconds(5));
        return WrittenResult;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
