using System.IO;
using System.Text.Json;
using KairosCapture;
using KairosCapture.Capture;

string output = Path.GetFullPath(args.Single());
Directory.CreateDirectory(output);
try
{
List<Case> cases =
[
    new(null, false), new("", true), new("  ", true),
    new("Alt+Tab", true), new("leftAlt+Tab", true), new("LAlt+Shift+Tab", true),
    new("Ctrl+Tab", true), new("RightCtrl+RightShift+Tab", true), new("Control+Escape", true),
    new("LeftAlt+Escape", true), new("Win+Tab", true), new("Win+Right", true),
    new("RightWin+Shift+Left", true), new("Strg+Umschalt+F8", true), new("Ctrl+A", true),
    new("Ctrl+Delete", true), new("LeftAlt+A", true), new("Ctrl+Alt+Q", true),
    new("Ctrl+AltGr+Q", true), new("Win+AltGr+Q", true),
    new("RWin+RShift+RAlt+RCtrl+7", true),
    new("Shift+A", false), new("Shift+7", false), new("Shift+Enter", false), new("Shift+Delete", false),
    new("Shift+Backspace", false), new("Shift+Space", false), new("Shift+Tab", false),
    new("Shift+F8", false), new("RightShift+A", false), new("Umschalt+Enter", false),
    new("RightAlt+Q", false), new("RAlt+Q", false), new("AltGr+Q", false),
    new("sHiFt + a", false), new(" aLtGr + q ", false), new("RightAlt+Shift+Q", false),
    new("AltGr+RightShift+7", false), new("RightAlt+Tab", false),
    new("Delete", false), new("Enter", false), new("Backspace", false), new("A", false),
    new("7", false), new("F8", false), new("Left", false), new("+Tab", false),
    new("Alt+", false), new("Ctrl++A", false), new("Ctrl+Ctrl+A", false),
    new("LCtrl+RCtrl+A", false), new("Alt+RightAlt+Tab", false), new("Ctrl+AltGr+RightAlt+Q", false),
    new("Alt+Shift", false), new("Ctrl+F0", false), new("Ctrl+F25", false), new("Ctrl+F01", false),
    new("Ctrl+0x41", false), new("Ctrl+12345", false), new("Alt+Tab+X", false)
];
var explicitRows = cases.Select(Observe).ToArray();
Require(explicitRows.All(row => row.CandidateAccepted == row.ExpectedCandidateAccepted), "Candidate classification must match every named regression case.");
Require(new[] { "Shift+A", "Shift+7", "Shift+Enter", "Shift+Delete", "RightAlt+Q", "AltGr+Q" }
    .All(text => explicitRows.Single(row => row.Text == text).CurrentAccepted), "Current source must reproduce all named R2 false acceptances.");

var generatedRows = new List<ParseRow>();
foreach (string ctrl in new[] { "", "LeftCtrl", "RightCtrl" })
foreach (string alt in new[] { "", "LeftAlt", "RightAlt" })
foreach (string shift in new[] { "", "LeftShift", "RightShift" })
foreach (string win in new[] { "", "LeftWin", "RightWin" })
foreach (string key in new[] { "A", "7", "Enter", "Delete", "Tab", "F8" })
{
    string text = string.Join('+', new[] { ctrl, alt, shift, win, key }.Where(item => item.Length != 0));
    bool expected = ctrl.Length != 0 || alt == "LeftAlt" || win.Length != 0;
    generatedRows.Add(Observe(new(text, expected)));
}
Require(generatedRows.All(row => row.CandidateAccepted == row.ExpectedCandidateAccepted), "Candidate rule must classify every generated case.");
Require(generatedRows.Count(row => row.CurrentAccepted && !row.CandidateAccepted) == 30, "Only the five Shift or RightAlt-only modifier sets must differ across six terminal keys.");

var defaultEvents = ReturnChord.Default.CreateBatch();
Require(ReturnChord.Default.ToString() == "LeftAlt+Tab" && defaultEvents.SequenceEqual(new ReturnKeyEvent[]
    { new(new(0xA4), false), new(new(9), false), new(new(9), true), new(new(0xA4), true) }), "Default must remain explicit left Alt with balanced Tab.");
Require(ReturnChord.TryParse("AltGr+Q", out var altGr) && ReturnChord.TryParse("RightAlt+Q", out var rightAlt)
    && altGr.CreateBatch().SequenceEqual(rightAlt.CreateBatch()) && altGr.ToString() == "RightAlt+Q", "AltGr must be the same 0xA5 extended sequence as RightAlt.");

var flows = new List<object>();
foreach (string text in new[] { "Shift+A", "Shift+7", "Shift+Enter", "Shift+Delete", "RightAlt+Q", "AltGr+Q", "LeftAlt+Tab", "Ctrl+Tab", "Win+Tab" })
{
    Require(ReturnChord.TryParse(text, out var chord), "Flow needs a currently accepted chord.");
    var desktop = new MemoryDesktop();
    var session = new CheckReturnSession(chord, desktop);
    session.FreezeSource();
    desktop.Current = MemoryDesktop.Other;
    var outcome = await session.CompleteAsync(new(CaptureCompletion.Copied) { ReturnToPreviousForeground = true });
    Require(desktop.Batches.Count == 1 && desktop.Batches[0].SequenceEqual(chord.CreateBatch())
        && outcome.Status == "SubmittedConfirmed", "Actual session must submit the unchanged batch to the memory sink.");
    flows.Add(new { Text = text, outcome.Status, RecipientBeforeSend = new { Handle = desktop.RecipientBeforeSend?.Window.Handle.ToInt64(), Kind = desktop.RecipientBeforeSend?.Kind.ToString() },
        BatchCount = desktop.Batches.Count, Batch = Describe(desktop.Batches.Single()), outcome.Delivery,
        ConfirmationMeaning = "The fake changes its own foreground field after recording. This is not a Windows destination measurement." });
}

var persisted = new List<object>();
string[] rawTokens = ["null", "\"FutureModifier+FutureKey\"", "\"Delete\"", "\"Ctrl++A\"", "false", "42", "{\"future\":true}", "[\"Alt\",\"Tab\"]", "\"\"", "\"  \"", "\"Strg+F8\""];
foreach (string raw in rawTokens)
{
    string path = Path.Combine(output, "settings-sandbox", $"case-{persisted.Count}.json");
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    File.WriteAllText(path, "{\"Hotkey\":\"Strg+Alt+F8\",\"Model\":\"retained-model\",\"AccountKey\":\"synthetic-key\",\"SaveOnCopy\":true,\"AutoCopyOcr\":false,\"RecentFiles\":[\"synthetic.png\"],\"CheckReturnHotkey\":" + raw + "}");
    AppSettings settings = AppSettings.Load(path);
    string displayBefore = settings.CheckReturnDisplayText;
    bool invalid = settings.CheckReturnDiagnostic != null;
    settings.WelcomeShown = true;
    settings.Save(path);
    var reload = AppSettings.Load(path);
    using var saved = JsonDocument.Parse(File.ReadAllText(path));
    using var original = JsonDocument.Parse(raw);
    string savedRaw = JsonSerializer.Serialize(saved.RootElement.GetProperty("CheckReturnHotkey"));
    if (invalid)
        Require(reload.CheckReturnChord.IsDisabled && reload.CheckReturnDiagnostic != null &&
            savedRaw == JsonSerializer.Serialize(original.RootElement) &&
            (original.RootElement.ValueKind is not (JsonValueKind.String or JsonValueKind.Null) || reload.CheckReturnDisplayText == displayBefore),
            "Invalid JSON tokens must retain their value and diagnostic across an unrelated save.");
    Require(reload.Model == "retained-model" && reload.AccountKey == "synthetic-key" && reload.SaveOnCopy && !reload.AutoCopyOcr &&
        reload.Hotkey == "Strg+Alt+F8" && reload.RecentFiles.SequenceEqual(new[] { "synthetic.png" }) && reload.WelcomeShown,
        "Known unrelated preferences must survive.");
    persisted.Add(new { Raw = raw, SavedRaw = savedRaw, Invalid = invalid, Display = reload.CheckReturnDisplayText,
        Disabled = reload.CheckReturnChord.IsDisabled, UnrelatedPreferencesPreserved = true });
}
string missingPath = Path.Combine(output, "settings-sandbox", "missing.json");
File.WriteAllText(missingPath, "{}");
var defaults = AppSettings.Load(missingPath);
Require(defaults.CheckReturnHotkey == "LeftAlt+Tab", "Missing RETURN preference must keep the default.");
defaults.Save(missingPath);
Require(AppSettings.Load(missingPath).CheckReturnHotkey == "LeftAlt+Tab", "Missing RETURN preference must persist its default.");

var reclassifiedPersisted = new List<object>();
foreach (string text in new[] { "sHiFt + a", " aLtGr + q " })
{
    var settings = new AppSettings { CheckReturnHotkey = text, Model = "retained-model", SaveOnCopy = true };
    reclassifiedPersisted.Add(new { Raw = text, CurrentDisplay = settings.CheckReturnDisplayText, CurrentDisabled = settings.CheckReturnChord.IsDisabled,
        CurrentHasDiagnostic = settings.CheckReturnDiagnostic != null,
        RequiredAfterSourceFix = "Preserve the original string exactly, disable RETURN, show diagnostic, retain known unrelated preferences through save and reload." });
}

var result = new
{
    Kind = "Source-linked pure diagnosis. No production patch and no native input or windows.",
    SourceLinked = new[] { "ReturnChord.cs", "HotkeyGesture.cs", "CheckReturnSession.cs", "AppSettings.cs" },
    ReplacedBoundaries = new[] { "App.LogCheckReturn is an in-memory list.", "CaptureSessionResult is a minimal completion data stub.", "ICheckReturnDesktop is an in-memory fake with no native functions." },
    CandidateRule = "Current parse succeeds and chord is disabled or has an explicit LeftCtrl, RightCtrl, LeftAlt, LeftWin or RightWin modifier. Computed from CreateBatch, not a patched parser.",
    ExplicitCount = explicitRows.Length,
    ExplicitCurrentFalseAcceptances = explicitRows.Count(row => row.CurrentAccepted && !row.ExpectedCandidateAccepted),
    GeneratedCount = generatedRows.Count,
    GeneratedCurrentAccepted = generatedRows.Count(row => row.CurrentAccepted),
    GeneratedCandidateAccepted = generatedRows.Count(row => row.CandidateAccepted),
    GeneratedCurrentFalseAcceptances = generatedRows.Count(row => row.CurrentAccepted && !row.CandidateAccepted),
    Default = new { Text = ReturnChord.Default.ToString(), Batch = Describe(defaultEvents) },
    ExplicitCases = explicitRows,
    GeneratedCases = generatedRows,
    SessionFlows = flows,
    PersistedCases = persisted,
    MissingPreferenceDefaultPreserved = true,
    ReclassifiedPersistedCasesNotYetFixed = reclassifiedPersisted,
    Safety = new { NativeReturnAdapterCompiled = false, WindowsCreated = 0, RealInputEvents = 0, UserSettingsAccessed = false, ProductionAppStarted = false }
};
File.WriteAllText(Path.Combine(output, "results.json"), JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
Console.WriteLine(JsonSerializer.Serialize(new { Explicit = explicitRows.Length, ReproducedFalseAcceptances = result.ExplicitCurrentFalseAcceptances,
    Generated = generatedRows.Count, GeneratedFalseAcceptances = result.GeneratedCurrentFalseAcceptances, PureSessionFlows = flows.Count,
    PersistedCases = persisted.Count, MissingPreferenceDefault = "pass", NativeInput = "none", Result = "diagnosis assertions pass" }));
}
catch (Exception ex)
{
    File.WriteAllText(Path.Combine(output, "harness-failure.txt"), ex.ToString());
    Console.Error.WriteLine(ex.ToString());
    Environment.ExitCode = 1;
}

static ParseRow Observe(Case item)
{
    bool accepted = ReturnChord.TryParse(item.Text, out var chord);
    var batch = chord.CreateBatch();
    var modifiers = batch.Take(Math.Max(0, batch.Length / 2 - 1)).Select(entry => entry.Key.VirtualKey).ToArray();
    bool candidate = accepted && (chord.IsDisabled || modifiers.Any(vk => vk is 0xA2 or 0xA3 or 0xA4 or 0x5B or 0x5C));
    bool global = HotkeyGesture.TryParse(item.Text, out var globalGesture);
    if (accepted)
        Require(ReturnChord.TryParse(chord.ToString(), out var again) && batch.SequenceEqual(again.CreateBatch()), "Accepted chords must roundtrip with their side and extended flags.");
    else Require(chord.IsDisabled && batch.Length == 0, "Invalid source parse must fail closed.");
    return new(item.Text, accepted, chord.ToString(), Describe(batch), candidate, item.ExpectedCandidateAccepted,
        global, global ? globalGesture.ToString() : null);
}

static object[] Describe(ReturnKeyEvent[] batch) => batch.Select(item => (object)new
    { Vk = $"0x{item.Key.VirtualKey:X2}", item.Key.Extended, item.Up }).ToArray();
static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
internal sealed record Case(string? Text, bool ExpectedCandidateAccepted);
internal sealed record ParseRow(string? Text, bool CurrentAccepted, string Canonical, object[] Events,
    bool CandidateAccepted, bool ExpectedCandidateAccepted, bool GlobalAccepted, string? GlobalCanonical);

internal sealed class MemoryDesktop : ICheckReturnDesktop
{
    internal static readonly ReturnForeground Source = new(new(new IntPtr(101), 11, 12), ReturnWindowKind.External);
    internal static readonly ReturnForeground Other = new(new(new IntPtr(102), 21, 22), ReturnWindowKind.External);
    internal ReturnForeground Current = Source;
    internal ReturnForeground? RecipientBeforeSend;
    internal List<ReturnKeyEvent[]> Batches = [];
    public ReturnForeground ObserveForeground() => Current;
    public bool IsSourceValid(ReturnWindow window) => window == Source.Window;
    public ReturnInput? ReadInput() => new(1, false);
    public Task SettleAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    public Task DelayAsync(TimeSpan delay, CancellationToken cancellationToken) => Task.CompletedTask;
    public uint Send(ReturnKeyEvent[] events)
    {
        RecipientBeforeSend = Current;
        Batches.Add(events.ToArray());
        Current = Source;
        return (uint)events.Length;
    }
}
