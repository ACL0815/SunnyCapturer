using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using KairosCapture;
using KairosCapture.Capture;
using static KairosCapture.Capture.RegionOverlay;

internal static class Program
{
    private static readonly List<object> Checks = new();
    private static readonly List<object> Observations = new();
    private static string Output = "";
    private static BitmapSource Frozen = null!;
    private const string Secret = "PRIVATE-FINAL-VERIFIER-title-text-exception";
    private static void Require(bool passed, string name)
    {
        Checks.Add(new { name, passed });
        if (!passed) throw new InvalidOperationException(name);
    }
    [STAThread]
    public static int Main(string[] args)
    {
        Output = Path.GetFullPath(args[0]); Directory.CreateDirectory(Output);
        int exit = 1; string? error = null;
        try
        {
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            foreach (string name in new[] { "Theme.xaml", "Icons.xaml", "Glass.xaml" })
                app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("pack://application:,,,/KairosCapture;component/" + name) });
            byte[] bytes = Enumerable.Range(0, 900 * 700).SelectMany(_ => new byte[] { 21, 43, 65, 255 }).ToArray();
            Frozen = BitmapSource.Create(900, 700, 96, 96, PixelFormats.Bgra32, null, bytes, 3600); Frozen.Freeze();
            SessionFiles(); CopyButtons(); Queue(); Rotation();
            exit = 0;
        }
        catch (Exception exception) { error = exception.ToString(); }
        finally { App.DrainOverlaySessions(TimeSpan.FromSeconds(2)); }
        File.WriteAllText(Path.Combine(Output, "result.json"), JsonSerializer.Serialize(new {
            exitCode = exit, error, checks = Checks, observations = Observations,
            productSha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(typeof(App).Assembly.Location))),
            mvid = typeof(App).Assembly.ManifestModule.ModuleVersionId,
            limits = "Unshown components, injected native facts and output sinks. No real clipboard, activation, global input, or product HWND."
        }, new JsonSerializerOptions { WriteIndented = true }));
        return exit;
    }
    private static void Layout(RegionOverlay overlay)
    {
        overlay.PreviewRoot.Measure(new(900,700)); overlay.PreviewRoot.Arrange(new Rect(0,0,900,700)); overlay.PreviewRoot.UpdateLayout();
        Require(new WindowInteropHelper(overlay).Handle == IntPtr.Zero && !overlay.IsVisible, "Component remains unshown with no HWND");
    }
    private static void SessionFiles()
    {
        foreach (bool enabled in new[] { false,true })
        {
            string directory = Path.Combine(Output, enabled ? "session-on" : "session-off");
            var traces = new List<string>(); int summaries = 0;
            var settings = new AppSettings { OverlayDiagnosticsEnabled = enabled, SaveOnCopy = false };
            var overlay = new RegionOverlay(Frozen,new(-1600,-900,900,700),settings:settings,hasCapture:()=>false,logState:_=>{},
                readNativeSnapshot:_=>ToolbarProbeSelfChecks.Facts().Geometry,
                appendTraceSnapshot:rows=>{ traces.AddRange(rows); return new(LogWriteStatus.Written); },
                appendSessionSummary:row=>{ Interlocked.Increment(ref summaries); return App.AppendOverlaySession(directory,row); },
                copyImage:_=>throw new IOException(Secret));
            overlay.Title = Secret; settings.OverlayDiagnosticsEnabled = !enabled;
            overlay.SetRegion(new(100,420,400,240)); Layout(overlay);
            Require(overlay.ToolbarBounds.Bottom < 420, "Toolbar above low selection");
            Require(DiagnosticSnapshotCommand.CanExecute(null,overlay) == enabled,"Session retains constructor diagnostic setting");
            overlay.Editor.Tool = KairosCapture.Editor.EditorTool.Text; overlay.Editor.BeginGesture(new(180,480));
            overlay.Editor.Children.OfType<TextBox>().Single().Text = Secret; overlay.Editor.CommitText();
            Require(!overlay.CompleteAsync(CaptureCompletion.Copied).Result && !overlay.IsClosed,"Injected copy exception preserves overlay");
            double width = overlay.Toolbar.ActualWidth, height = overlay.Toolbar.ActualHeight;
            overlay.ExpireToolbarProbe(); overlay.Cancel(); overlay.Cancel(); overlay.SummaryWrite?.Wait(3000);
            if (!enabled)
            {
                Require(summaries == 0 && traces.Count == 0 && overlay.SummaryWrite == null && !Directory.Exists(directory),"OFF creates no file, summary task, or trace");
                continue;
            }
            Require(overlay.SummaryWrite!.IsCompletedSuccessfully && overlay.SummaryWrite.Result.Status == LogWriteStatus.Written,"Actual terminal file sink succeeds");
            string[] lines = File.ReadAllLines(Path.Combine(directory,"overlay-sessions.log"));
            Require(lines.Length == 1 && summaries == 1,"Exactly one physical terminal row after duplicate close");
            using var json = JsonDocument.Parse(lines.Single()); var root = json.RootElement;
            Require(root.GetProperty("terminalChrome").GetString() == "Closed" && root.GetProperty("schema").GetInt32() == 1 &&
                root.GetProperty("lastProbe").GetProperty("reason").GetString() == "NoFrames", "Terminal schema and NoFrames preserved");
            Require(root.GetProperty("lastReady").GetProperty("ActualWidth").GetDouble() == width &&
                root.GetProperty("lastReady").GetProperty("ActualHeight").GetDouble() == height &&
                root.GetProperty("process").GetInt32() == Environment.ProcessId &&
                root.GetProperty("build").GetGuid() == typeof(App).Assembly.ManifestModule.ModuleVersionId,"Actual geometry and process/build identity persisted");
            Require(!lines[0].Contains(Secret) && traces.All(row=>!row.Contains(Secret)),"Title, annotation and exception sentinel absent from persisted summary and trace");
            var forbidden = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Bgra","Pixels","WindowTitle","Title","HWND","Screenshot","AccessToken","Buffer","Path" };
            void Inspect(JsonElement value)
            {
                if (value.ValueKind == JsonValueKind.Object) foreach (var p in value.EnumerateObject()) { Require(!forbidden.Contains(p.Name),"Private property absent " + p.Name); Inspect(p.Value); }
                else if (value.ValueKind == JsonValueKind.Array) foreach (var item in value.EnumerateArray()) Inspect(item);
            }
            Inspect(root); Observations.Add(new { sessionLines=lines.Length, summaries, width, height });
        }
    }
    private static IEnumerable<ButtonBase> Buttons(DependencyObject node)
    {
        if (node is ButtonBase button) yield return button;
        for (int i=0;i<VisualTreeHelper.GetChildrenCount(node);i++) foreach (var child in Buttons(VisualTreeHelper.GetChild(node,i))) yield return child;
    }
    private static void CopyButtons()
    {
        foreach (bool enabled in new[] { false,true }) foreach (string action in new[] { "Copy","Check" })
        {
            int attempts=0, summaries=0; bool fail=true; BitmapSource? copied=null;
            var overlay = new RegionOverlay(Frozen,new(-1600,-900,900,700),settings:new(){OverlayDiagnosticsEnabled=enabled,SaveOnCopy=false},
                copyImage:image=>{ attempts++; if(fail)throw new IOException("injected"); copied=image; },
                saveImage:(_,_,_)=>throw new Exception("Unexpected save"),hasCapture:()=>false,logState:_=>{},
                readNativeSnapshot:_=>ToolbarProbeSelfChecks.Facts().Geometry,appendTraceSnapshot:_=>new(LogWriteStatus.Suppressed),
                appendSessionSummary:_=>{summaries++;return new(LogWriteStatus.Written);});
            var crop=new Int32Rect(120,140,320,200); overlay.SetRegion(crop); Layout(overlay);
            var button=Buttons(overlay.Toolbar).Single(b=>Equals(b.Tag,action));
            button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
            Require(attempts==1 && !overlay.IsClosed && overlay.Selection==crop && !overlay.Result.ReturnToPreviousForeground,"Failed " + action + " retains crop without return intent, enabled="+enabled);
            fail=false; button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)); overlay.SummaryWrite?.Wait(3000);
            Require(attempts==2 && overlay.IsClosed && overlay.Result.Completion==CaptureCompletion.Copied && overlay.Result.ReturnToPreviousForeground==(action=="Check"),"Successful " + action + " publishes its own intent, enabled="+enabled);
            byte[] pixel=new byte[4]; copied!.CopyPixels(new(10,10,1,1),pixel,4,0);
            Require(copied.PixelWidth==320 && copied.PixelHeight==200 && pixel.SequenceEqual(new byte[]{21,43,65,255}),"Copy exports independently known physical crop pixels");
            button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
            Require(attempts==2 && summaries==(enabled?1:0),"Closed button produces no duplicate copy or summary");
            Observations.Add(new{enabled,action,attempts,summaries,overlay.Result.ReturnToPreviousForeground});
        }
    }
    private static void Queue()
    {
        using var entered=new ManualResetEventSlim(); using var release=new ManualResetEventSlim();
        var order=new List<int>(); var tasks=new List<Task<LogWriteResult>>(); int overflowCalls=0;
        tasks.Add(App.QueueOverlaySession("0",row=>{entered.Set(); if(!release.Wait(5000))throw new Exception("release watchdog"); order.Add(int.Parse(row));return new(LogWriteStatus.Written);}));
        Require(entered.Wait(2000),"Queue sink entered");
        try
        {
            for(int i=1;i<64;i++) tasks.Add(App.QueueOverlaySession(i.ToString(),row=>{order.Add(int.Parse(row));return new(LogWriteStatus.Written);}));
            var overflow=App.QueueOverlaySession("overflow",_=>{overflowCalls++;return new(LogWriteStatus.Written);});
            Require(overflow.IsCompletedSuccessfully && overflow.Result.Status==LogWriteStatus.Failed && overflow.Result.Code==8 && overflowCalls==0,"65th queued write rejects before sink");
            Require(!App.DrainOverlaySessions(TimeSpan.Zero),"Zero bounded drain returns while sink blocked");
        }
        finally {release.Set();}
        Require(Task.WaitAll(tasks.ToArray(),5000) && tasks.All(t=>t.Result.Status==LogWriteStatus.Written) && order.SequenceEqual(Enumerable.Range(0,64)),"All 64 accepted writes complete in order");
        long failures=App.SessionWriteFailures,suppressions=App.SessionWriteSuppressions;
        Require(App.QueueOverlaySession("failure",_=>throw new IOException("synthetic")).Result.Status==LogWriteStatus.Failed && App.SessionWriteFailures==failures+1,"Sink exception is observable");
        Require(App.QueueOverlaySession("suppressed",_=>new(LogWriteStatus.Suppressed)).Result.Status==LogWriteStatus.Suppressed && App.SessionWriteSuppressions==suppressions+1,"Suppression is observable");
        Require(App.QueueOverlaySession("recovered",_=>new(LogWriteStatus.Written)).Result.Status==LogWriteStatus.Written && App.DrainOverlaySessions(TimeSpan.FromSeconds(1)),"Queue recovers after failure and suppression");
        Observations.Add(new{accepted=tasks.Count,rejected=1,overflowCalls,order});
    }
    private static void Rotation()
    {
        string dir=Path.Combine(Output,"rotation"),session=Path.Combine(dir,"overlay-sessions.log");
        Require(App.AppendOverlaySession(dir,"{\"seed\":1}").Status==LogWriteStatus.Written,"Retention seed writes"); string seed=File.ReadAllText(session);
        Require(App.AppendOverlaySession(dir,"{}\n{}").Status==LogWriteStatus.Failed && App.AppendOverlaySession(dir,new string('x',1048576)).Status==LogWriteStatus.Failed && File.ReadAllText(session)==seed,"Multiline and oversized rows leave existing segment intact");
        for(int i=0;i<18;i++) Require(App.AppendOverlayTraceSnapshot(dir,ImmutableArray.Create("{\"padding\":\""+new string('v',1048000)+"\"}")).Status==LogWriteStatus.Written,"Verbose rotation write "+i);
        Require(File.ReadAllText(session)==seed && File.Exists(Path.Combine(dir,"overlay-diagnostics.log.previous")),"Verbose rotation preserves session seed");
        for(int i=0;i<110;i++) Require(App.AppendOverlaySession(dir,"{\"padding\":\""+new string('s',10000)+"\"}").Status==LogWriteStatus.Written,"Session rotation write "+i);
        var files=Directory.GetFiles(dir); Require(files.Length==4 && File.Exists(session+".previous"),"Independent two-segment rotations exist");
        foreach(string path in files)
        {
            int limit=Path.GetFileName(path).StartsWith("overlay-sessions")?1048576:8388608;
            Require(new FileInfo(path).Length<=limit,"Segment within byte bound "+Path.GetFileName(path));
            int count=0;foreach(string line in File.ReadLines(path)){using var json=JsonDocument.Parse(line);count++;}
            Require(count>0,"Every retained segment has parseable rows"); Observations.Add(new{file=path,rows=count,bytes=new FileInfo(path).Length});
        }
    }
}
