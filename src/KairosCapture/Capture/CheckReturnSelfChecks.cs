using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace KairosCapture.Capture;

internal static class CheckReturnSelfChecks
{
    private static readonly ReturnWindow A = new(new IntPtr(101), 11, 12), B = new(new IntPtr(102), 11, 12), C = new(new IntPtr(103), 13, 14);
    private static readonly ReturnForeground ForegroundA = new(A, ReturnWindowKind.External), ForegroundB = new(B, ReturnWindowKind.External),
        ForegroundC = new(C, ReturnWindowKind.External), Kairos = new(new(new IntPtr(201), 20, 21), ReturnWindowKind.Kairos);
    private static readonly CaptureSessionResult Check = new(CaptureCompletion.Copied) { ReturnToPreviousForeground = true };

    internal static void Run()
    {
        CheckParser();
        CheckSettings();
        CheckUi();
        CheckSender();
        AppDiagnostics.AwaitOnDispatcher(CheckLifecycleAsync());
        CheckRealCompletion();
        AppDiagnostics.AwaitOnDispatcher(CheckDelayedDestinationAsync());
        AppDiagnostics.AwaitOnDispatcher(CheckCaptureWiringAsync());
    }

    private static void CheckParser()
    {
        Require(ReturnChord.Default.ToString() == "LeftAlt+Tab" && ReturnChord.Default.CreateBatch().SequenceEqual(new ReturnKeyEvent[]
            { new(new(0xA4), false), new(new(9), false), new(new(9), true), new(new(0xA4), true) }), "Default must be exactly left Alt plus Tab.");
        foreach ((string text, string canonical) in new[] { ("Alt+Tab", "LeftAlt+Tab"), ("Strg+Umschalt+f8", "LeftCtrl+LeftShift+F8"),
            ("RWin+RShift+RAlt+RCtrl+7", "RightCtrl+RightAlt+RightShift+RightWin+7"), ("Control+Escape", "LeftCtrl+Escape"),
            ("Win+Right", "LeftWin+Right"), ("RightCtrl+Tab", "RightCtrl+Tab"), ("LeftAlt+Shift+Tab", "LeftAlt+LeftShift+Tab"),
            ("Ctrl+RightAlt+Q", "LeftCtrl+RightAlt+Q"), ("  ", "") })
        {
            Require(ReturnChord.TryParse(text, out ReturnChord chord) && chord.ToString() == canonical, "Return parser rejected " + text);
            Require(ReturnChord.TryParse(chord.ToString(), out ReturnChord again) && chord.CreateBatch().SequenceEqual(again.CreateBatch()), "Return chord must roundtrip.");
        }
        foreach (string? invalid in new string?[] { null, "+Tab", "Alt+", "Ctrl++A", "Ctrl+Ctrl+A", "LCtrl+RCtrl+A", "Alt+Shift", "F0", "F25", "F01", "12345", "None", "0x41", "Alt+Tab+X",
            "Delete", "Enter", "Backspace", "Tab", "Escape", "Space", "A", "z", "0", "7", "F8", "Left",
            "Shift+A", "Shift+7", "Shift+Enter", "Shift+Delete", "Shift+Tab", "RightShift+F8", "RightAlt+Q", "AltGr+Q", "RAlt+Tab", "Shift+AltGr+Q" })
            Require(!ReturnChord.TryParse(invalid, out _), "Malformed chord accepted: " + invalid);
        ReturnChord.TryParse("RightCtrl+RightAlt+RightShift+RightWin+Delete", out ReturnChord right);
        ReturnKeyEvent[] events = right.CreateBatch();
        Require(events.Select(item => item.Key.VirtualKey).SequenceEqual(new ushort[] { 0xA3, 0xA5, 0xA1, 0x5C, 0x2E, 0x2E, 0x5C, 0xA1, 0xA5, 0xA3 }) &&
            events.Select(item => item.Key.Extended).SequenceEqual(new[] { true, true, false, true, true, true, true, false, true, true }), "Side keys and extended flags must match.");
        Require(!HotkeyGesture.TryParse("LeftAlt+Tab", out _) && !HotkeyGesture.TryParse("Alt+Tab", out _) &&
            HotkeyGesture.TryParse("Ctrl+Alt+A", out _), "Return parser must not change global registration semantics.");
    }

    private static void CheckSettings()
    {
        string directory = Path.Combine(Path.GetTempPath(), "kairos-check-return-settings-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        string path = Path.Combine(directory, "settings.json");
        try
        {
            foreach ((string raw, string expected, string persisted, bool diagnostic) in new[] {
                ("\"LeftAlt+Tab\"", "LeftAlt+Tab", "\"LeftAlt+Tab\"", false),
                ("null", "", "null", true), ("\"FutureModifier+FutureKey\"", "", "\"FutureModifier+FutureKey\"", true),
                ("\"sHiFt + a\"", "", "\"sHiFt + a\"", true), ("\"AltGr+Q\"", "", "\"AltGr+Q\"", true),
                ("\"\"", "", "\"\"", false), ("\"  \"", "", "\"\"", false),
                ("\"Strg+F8\"", "LeftCtrl+F8", "\"LeftCtrl+F8\"", false),
                ("false", "", "false", true), ("true", "", "true", true), ("42", "", "42", true),
                ("{\"future\":true}", "", "{\"future\":true}", true), ("[\"Alt\",\"Tab\"]", "", "[\"Alt\",\"Tab\"]", true) })
            {
                File.WriteAllText(path, "{\"Hotkey\":\"Strg+Alt+F8\",\"Model\":\"retained-model\",\"SaveOnCopy\":true,\"CheckReturnHotkey\":" + raw + "}");
                AppSettings settings = AppSettings.Load(path);
                Require(settings.CheckReturnHotkey == expected && (settings.CheckReturnDiagnostic != null) == diagnostic, "Persisted return setting normalization failed.");
                Require(settings.Model == "retained-model" && settings.SaveOnCopy && settings.Hotkey == "Strg+Alt+F8", "A malformed return token must preserve all other preferences.");
                settings.WelcomeShown = true;
                settings.Save(path);
                AppSettings reloaded = AppSettings.Load(path);
                using JsonDocument saved = JsonDocument.Parse(File.ReadAllText(path));
                using JsonDocument expectedToken = JsonDocument.Parse(persisted);
                string savedToken = JsonSerializer.Serialize(saved.RootElement.GetProperty("CheckReturnHotkey"));
                Require(reloaded.CheckReturnHotkey == expected && (reloaded.CheckReturnDiagnostic != null) == diagnostic && savedToken == JsonSerializer.Serialize(expectedToken.RootElement) &&
                    reloaded.Model == "retained-model" && reloaded.SaveOnCopy && reloaded.Hotkey == "Strg+Alt+F8" && reloaded.WelcomeShown,
                    "Unrelated saves must preserve invalid raw JSON, its diagnostic and the other preferences through reload.");
            }
            File.WriteAllText(path, "{}");
            AppSettings defaults = AppSettings.Load(path);
            defaults.Save(path);
            Require(AppSettings.Load(path).CheckReturnHotkey == "LeftAlt+Tab", "Missing property must retain and persist the default.");
        }
        finally { Directory.Delete(directory, true); }
    }

    private static void CheckUi()
    {
        var window = new MainWindow(diagnosticsMode: true);
        try
        {
            var text = (TextBox)window.FindName("CheckReturnHotkeyBox");
            var apply = (Button)window.FindName("CheckReturnApply");
            var error = (TextBlock)window.FindName("CheckReturnError");
            Require(!text.IsReadOnly && text.Text == "LeftAlt+Tab", "Return UI must use editable text with the default chord.");
            int saves = 0;
            window.SettingsChanged += () => saves++;
            text.Text = "Ctrl+RAlt+Tab";
            apply.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Require(window.Settings.CheckReturnHotkey == "LeftCtrl+RightAlt+Tab" && text.Text == "LeftCtrl+RightAlt+Tab" && saves == 1, "Apply must persist a validated chord.");
            text.Text = "Ctrl++A";
            apply.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Require(window.Settings.CheckReturnHotkey == "LeftCtrl+RightAlt+Tab" && saves == 1 && error.Visibility == Visibility.Visible, "Invalid edits must retain the last valid preference and show an inline error.");
            window.RefreshCheckReturnSetting();
            Require(text.Text == "LeftCtrl+RightAlt+Tab" && error.Visibility == Visibility.Collapsed, "Reopening settings must reset unapplied edits to the persisted chord.");
            window.Settings.CheckReturnHotkey = "FutureModifier+FutureKey";
            window.RefreshCheckReturnSetting();
            Require(text.Text == "FutureModifier+FutureKey" && error.Visibility == Visibility.Visible && error.Text == window.Settings.CheckReturnDiagnostic,
                "Opening settings must show a preserved invalid value and its persisted diagnostic inline.");
            text.Text = "Delete";
            apply.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Require(window.Settings.CheckReturnDisplayText == "FutureModifier+FutureKey" && saves == 1, "An invalid UI edit must not overwrite a persisted invalid value either.");
            text.Text = " ";
            apply.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Require(window.Settings.CheckReturnChord.IsDisabled && text.Text == "" && saves == 2 && error.Visibility == Visibility.Collapsed, "Empty Apply must disable return.");
            Require(!window.IsVisible && new WindowInteropHelper(window).Handle == IntPtr.Zero, "Return UI checks must never create a native window.");
        }
        finally { window.Close(); }
    }

    private static void CheckSender()
    {
        Require(ReturnInputSender.Send(ReturnChord.Disabled, _ => throw new InvalidOperationException("Disabled must not submit input")) is
            { Accepted: 0, Expected: 0, SenderFailed: false, CleanupSucceeded: true }, "Disabled must never reach the raw sender.");
        ReturnChord.TryParse("RightCtrl+RightAlt+RightShift+RightWin+Delete", out ReturnChord sided);
        foreach (ReturnChord chord in new[] { ReturnChord.Default, sided })
        {
            ReturnKeyEvent[] batch = chord.CreateBatch();
            for (int prefix = 0; prefix <= batch.Length; prefix++)
            foreach (bool throws in new[] { false, true })
            {
                var held = new HashSet<ReturnKey>();
                var calls = new List<ReturnKeyEvent[]>();
                uint Send(ReturnKeyEvent[] events)
                {
                    calls.Add(events);
                    foreach (ReturnKeyEvent item in calls.Count == 1 ? events.Take(prefix) : events)
                    { if (item.Up) held.Remove(item.Key); else held.Add(item.Key); }
                    if (calls.Count == 1 && throws) throw new InvalidOperationException("after accepted prefix");
                    return (uint)(calls.Count == 1 ? prefix : events.Length);
                }
                ReturnDelivery delivery = ReturnInputSender.Send(chord, Send);
                Require(held.Count == 0 && calls[0].SequenceEqual(batch) && calls.Skip(1).All(call => call.Length == 1 && call[0].Up) &&
                    delivery.SenderFailed == throws && delivery.CleanupSucceeded && delivery.Accepted == (throws ? null : (uint?)prefix),
                    $"Prefix {prefix}, throw={throws}: one balanced attempt and release-only cleanup must clear all possibly owned keys.");
                var pressed = new List<ReturnKey>();
                foreach (ReturnKeyEvent item in batch.Take(prefix)) { if (!item.Up) pressed.Add(item.Key); else pressed.Remove(item.Key); }
                ReturnKey[] expected = throws ? batch.Where(item => !item.Up).Select(item => item.Key).Reverse().ToArray() : pressed.AsEnumerable().Reverse().ToArray();
                Require(calls.Skip(1).Select(call => call[0].Key).SequenceEqual(expected), "Cleanup must release exactly the possible keys in reverse order.");
                if (!throws && prefix == batch.Length) Require(calls.Count == 1, "Complete insertion must not retry or compensate.");
            }
            foreach (string fault in new[] { "short-once", "throw-once", "always-short", "always-throw" })
            {
                var attempts = new Dictionary<ReturnKey, int>();
                int calls = 0;
                ReturnDelivery delivery = ReturnInputSender.Send(chord, events =>
                {
                    if (++calls == 1) throw new InvalidOperationException("uncertain submission");
                    Require(events.Length == 1 && events[0].Up, "Cleanup must never replay down events.");
                    ReturnKey key = events[0].Key;
                    int count = attempts.TryGetValue(key, out int old) ? old + 1 : 1;
                    attempts[key] = count;
                    if (fault.EndsWith("throw", StringComparison.Ordinal) || fault == "throw-once" && count == 1) throw new InvalidOperationException("cleanup failure");
                    return fault == "always-short" || fault == "short-once" && count == 1 ? 0u : 1u;
                });
                Require(attempts.Count == batch.Count(item => !item.Up) && attempts.Values.All(value => value == 2) &&
                    delivery.CleanupSucceeded == fault.EndsWith("once", StringComparison.Ordinal), "Cleanup must retry each key independently, twice at most, and report OS rejection.");
            }
        }
    }

    private static async Task CheckLifecycleAsync()
    {
        foreach (string chordText in new[] { "LeftAlt+Tab", "Ctrl+F8", "RightWin+Right", "Ctrl+Enter" })
        {
            ReturnChord.TryParse(chordText, out ReturnChord chord);
            var already = new Desktop();
            var session = new CheckReturnSession(chord, already);
            session.FreezeSource();
            Require((await session.CompleteAsync(Check)).Status == "AlreadyReturned" && already.Batches.Count == 0, "Already at source must suppress EVERY chord.");
        }
        foreach (CaptureSessionResult result in new CaptureSessionResult[] { new(CaptureCompletion.Cancelled), new(CaptureCompletion.Copied),
            new CaptureSessionResult(CaptureCompletion.Saved) { ReturnToPreviousForeground = true }, new CaptureSessionResult(CaptureCompletion.Pinned) { ReturnToPreviousForeground = true } })
        {
            var desktop = new Desktop(); var session = Start(desktop); desktop.Foreground = ForegroundB;
            Require((await session.CompleteAsync(result)).Status == "NoIntent" && desktop.Batches.Count == 0 && desktop.Settles == 0, "No Check intent must not replay a remembered Resume intent or Pin.");
        }
        var disabled = new Desktop(); var off = Start(disabled, ReturnChord.Disabled); disabled.Foreground = ForegroundB;
        Require((await off.CompleteAsync(Check)).Status == "Disabled" && disabled.Batches.Count == 0, "Empty disables return.");
        var fallback = new Desktop { Foreground = Kairos };
        var fallbackSession = new CheckReturnSession(ReturnChord.Default, fallback);
        fallback.Foreground = ForegroundA; fallbackSession.FreezeSource(); fallback.Foreground = ForegroundB;
        Require((await fallbackSession.CompleteAsync(Check)).Status == "SubmittedConfirmed" && fallback.Batches.Count == 1, "External pre-overlay source must replace an ineligible Kairos entry.");
        var preferred = new Desktop(); var preferredSession = new CheckReturnSession(ReturnChord.Default, preferred);
        preferred.Foreground = ForegroundC; preferredSession.FreezeSource(); preferred.Foreground = ForegroundA;
        Require((await preferredSession.CompleteAsync(Check)).Status == "AlreadyReturned", "Eligible entry source must win over pre-overlay foreground.");
        var missing = new Desktop { Foreground = Kairos }; var missingSession = Start(missing); missing.Foreground = ForegroundA; missingSession.FreezeSource();
        Require((await missingSession.CompleteAsync(Check)).Status == "UnknownSource" && missing.Batches.Count == 0, "Source must never be guessed after close.");
        var stale = new Desktop(); var staleSession = Start(stale); stale.Valid = false;
        Require((await staleSession.CompleteAsync(Check)).Status == "StaleSource", "Reused HWND with changed PID or TID must be rejected.");
        foreach ((string status, Action<Desktop> configure) in new (string, Action<Desktop>)[] {
            ("HeldInput", d => d.Input = new(1, true)), ("UnknownInput", d => d.Input = null),
            ("InterveningInput", d => d.OnSettle = () => d.Input = new(2, false)),
            ("ForegroundChanged", d => d.OnDelay = () => d.Foreground = ForegroundC),
            ("ForegroundTimeout", d => { d.Foreground = default; d.RealDelay = true; }),
            ("StaleSource", d => d.OnDelay = () => d.Valid = false),
            ("ForegroundTimeout", d => { d.Foreground = Kairos; d.RealDelay = true; }) })
        {
            var desktop = new Desktop(); var session = Start(desktop); desktop.Foreground = ForegroundB; configure(desktop);
            Require((await session.CompleteAsync(Check)).Status == status && desktop.Batches.Count == 0, "Return must skip safely on " + status);
        }
        foreach (string change in new[] { "input", "held", "foreground", "identity", "source" })
        {
            var desktop = new Desktop(); var session = Start(desktop); desktop.Foreground = ForegroundB;
            desktop.OnObserve = count =>
            {
                if (count != 5) return;
                if (change == "input") desktop.Input = new(2, false);
                if (change == "held") desktop.Input = new(1, true);
                if (change == "foreground") desktop.Foreground = ForegroundC;
                if (change == "source") desktop.Foreground = ForegroundA;
            };
            if (change == "identity") desktop.OnValidate = count => { if (count == 4) desktop.Valid = false; };
            CheckReturnOutcome outcome = await session.CompleteAsync(Check);
            Require(desktop.Batches.Count == 0 && outcome.Status == (change == "input" ? "InterveningInput" : change == "held" ? "HeldInput" :
                change == "identity" ? "StaleSource" : change == "source" ? "AlreadyReturned" : "ForegroundChanged"), "Final no-yield recheck must catch " + change);
        }
        var afterKairos = new Desktop(); var afterKairosSession = Start(afterKairos); afterKairos.Foreground = Kairos;
        afterKairos.OnDelay = () => afterKairos.Foreground = ForegroundB;
        Require((await afterKairosSession.CompleteAsync(Check)).Status == "SubmittedConfirmed" && afterKairos.Batches.Count == 1, "Necessary observation may wait for Kairos to yield to stable external foreground.");
        var afterUnknown = new Desktop(); var afterUnknownSession = Start(afterUnknown); afterUnknown.Foreground = default;
        afterUnknown.OnDelay = () => afterUnknown.Foreground = ForegroundB;
        Require((await afterUnknownSession.CompleteAsync(Check)).Status == "SubmittedConfirmed" && afterUnknown.Batches.Count == 1,
            "Transient Unknown may settle to stable external foreground within the same budget.");
        var once = new Desktop(); var single = Start(once); once.Foreground = ForegroundB;
        var settle = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        once.Settle = settle.Task;
        Task<CheckReturnOutcome> first = single.CompleteAsync(Check), second = single.CompleteAsync(Check);
        Require(ReferenceEquals(first, second) && once.Batches.Count == 0, "Async completion must be cached before dispatcher settle.");
        settle.SetResult();
        CheckReturnOutcome delivered = await first;
        Require(delivered.Status == "SubmittedConfirmed" && delivered.Delivery?.Accepted == 4 && delivered.Observed == ForegroundA && once.Batches.Count == 1,
            "Input acceptance and observed destination must remain separate evidence, even for distinct same-PID windows.");
        await single.CompleteAsync(Check);
        Require(once.Batches.Count == 1, "Completion must never send twice.");
        var reentrant = new Desktop(); var reentrantSession = Start(reentrant); reentrant.Foreground = ForegroundB;
        Task<CheckReturnOutcome>? nested = null;
        reentrant.OnSend = () => { if (reentrant.Batches.Count == 1) nested = reentrantSession.CompleteAsync(Check); };
        Task<CheckReturnOutcome> outer = reentrantSession.CompleteAsync(Check);
        await outer;
        Require(ReferenceEquals(outer, nested) && reentrant.Batches.Count == 1, "Synchronous re-entry at the sender must reuse the cached completion.");
        var cancelled = new Desktop(); var cancelledSession = Start(cancelled); cancelled.Foreground = ForegroundB;
        using var cts = new CancellationTokenSource(); cancelled.OnSettle = cts.Cancel;
        Require((await cancelledSession.CompleteAsync(Check, cts.Token)).Status == "Cancelled" && cancelled.Batches.Count == 0, "Cancellation during settle must suppress return.");
        var broken = new Desktop(); var brokenSession = Start(broken); broken.OnSettle = () => throw new InvalidOperationException("settle failed");
        Require((await brokenSession.CompleteAsync(Check)).Status == "ObservationFailed", "Return failure must be diagnostic and retain successful copy.");
        var unreadable = new Desktop(); var unreadableSession = Start(unreadable); unreadable.Foreground = ForegroundB;
        unreadable.OnObserve = count => { if (count == 6) throw new InvalidOperationException("post-send observation failed"); };
        CheckReturnOutcome unknownDestination = await unreadableSession.CompleteAsync(Check);
        Require(unknownDestination.Status == "SubmittedUnconfirmed" && unknownDestination.Reason == "ObservationFailedAfterSubmission" && unknownDestination.Delivery?.Accepted == 4 && unreadable.Batches.Count == 1,
            "A failed destination observation must retain accepted-input evidence without retry.");
        using var preCancelled = new CancellationTokenSource(); preCancelled.Cancel();
        var noStart = new Desktop(); var noStartSession = Start(noStart);
        Require((await noStartSession.CompleteAsync(Check, preCancelled.Token)).Status == "Cancelled" && noStart.Settles == 0 && noStart.Batches.Count == 0,
            "Pre-cancelled completion must not settle or send.");
    }

    private static CheckReturnSession Start(Desktop desktop, ReturnChord? chord = null)
    { var session = new CheckReturnSession(chord ?? ReturnChord.Default, desktop); session.FreezeSource(); return session; }

    private static void CheckRealCompletion()
    {
        var desktop = new Desktop(); var session = Start(desktop);
        BitmapSource image = BitmapSource.Create(20, 20, 96, 96, PixelFormats.Bgra32, null, new byte[1600], 80);
        int copies = 0;
        var overlay = new RegionOverlay(image, new System.Drawing.Rectangle(0, 0, 20, 20), copyImage: _ => copies++);
        overlay.SetRegion(new Int32Rect(0, 0, 20, 20));
        var check = Descendants(overlay.Toolbar).OfType<Button>().Single(button => Equals(button.Tag, "Check"));
        check.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        desktop.Foreground = ForegroundB;
        desktop.OnSettle = () => Require(overlay.IsClosed && copies == 1 && new WindowInteropHelper(overlay).Handle == IntPtr.Zero,
            "Return settle must follow actual successful Check close without any native overlay.");
        Task<CheckReturnOutcome> completion = session.CompleteAsync(overlay.Result);
        AppDiagnostics.AwaitOnDispatcher(completion);
        Require(completion.Result.Status == "SubmittedConfirmed" && copies == 1, "Actual Check result must use the return policy after copy success.");
    }

    internal static async Task CheckDelayedDestinationAsync()
    {
        var delayed = new Desktop { ReturnAfterSend = false, RealDelay = true };
        var session = Start(delayed); delayed.Foreground = ForegroundB;
        int afterSendDelays = 0;
        delayed.OnDelay = () => { if (delayed.Batches.Count > 0 && ++afterSendDelays == 2) delayed.Foreground = ForegroundA; };
        CheckReturnOutcome confirmed = await session.CompleteAsync(Check);
        Require(confirmed.Status == "SubmittedConfirmed" && confirmed.Observed == ForegroundA && afterSendDelays == 2 && delayed.Batches.Count == 1,
            "Destination must remain under observation until delayed arrival, without resending.");
        Require(delayed.SettleTokens.Count == 2 && delayed.SettleTokens[0] == delayed.SettleTokens[1] &&
            delayed.DelayTokens.All(token => token == delayed.SettleTokens[0]), "Pre-settle, post-settle and observations must share one cancellable budget.");

        var timedOut = new Desktop { ReturnAfterSend = false, RealDelay = true };
        var timedOutSession = Start(timedOut); timedOut.Foreground = ForegroundB;
        CheckReturnOutcome unconfirmed = await timedOutSession.CompleteAsync(Check);
        Require(unconfirmed.Status == "SubmittedUnconfirmed" && unconfirmed.Reason == "ForegroundTimeout" && unconfirmed.Delivery?.Accepted == 4 &&
            unconfirmed.Observed == ForegroundB && timedOut.Batches.Count == 1, "Full insertion with no observed source must remain unconfirmed on timeout.");

        using var abort = new CancellationTokenSource();
        var aborted = new Desktop { ReturnAfterSend = false };
        var abortedSession = Start(aborted); aborted.Foreground = ForegroundB;
        aborted.OnDelay = () => { if (aborted.Batches.Count > 0) abort.Cancel(); };
        CheckReturnOutcome interrupted = await abortedSession.CompleteAsync(Check, abort.Token);
        Require(interrupted.Status == "SubmittedUnconfirmed" && interrupted.Reason == "Cancelled" && interrupted.Delivery?.Accepted == 4 && aborted.Batches.Count == 1,
            "User abort during destination observation must stop the wait, retain submission evidence and never resend.");

        var blocked = new Desktop { Settle = new TaskCompletionSource().Task };
        var blockedSession = Start(blocked); blocked.Foreground = ForegroundB;
        CheckReturnOutcome bounded = await blockedSession.CompleteAsync(Check).WaitAsync(TimeSpan.FromSeconds(2));
        Require(bounded.Status == "ForegroundTimeout" && blocked.SettleTokens.Single().IsCancellationRequested && blocked.Batches.Count == 0,
            "An unresponsive dispatcher settle must consume the same bounded budget without emitting input.");
        using var cancelSettle = new CancellationTokenSource();
        var waiting = new Desktop { Settle = new TaskCompletionSource().Task };
        var waitingSession = Start(waiting); waiting.Foreground = ForegroundB;
        Task<CheckReturnOutcome> pending = waitingSession.CompleteAsync(Check, cancelSettle.Token);
        cancelSettle.Cancel();
        Require((await pending).Status == "Cancelled" && waiting.Batches.Count == 0, "Dispatcher settle must be cancellable before completion.");
    }

    internal static async Task CheckCaptureWiringAsync()
    {
        BitmapSource image = BitmapSource.Create(20, 20, 96, 96, PixelFormats.Bgra32, null, new byte[1600], 80);
        image.Freeze();
        foreach (string route in new[] { "Check", "Copy", "Enter", "Ctrl+C", "Pin", "Cancel", "CopyFailure", "Resume", "ReturnAbort", "ShowFailure" })
        {
            var owner = new Window { Visibility = Visibility.Collapsed };
            var desktop = new Desktop();
            RegionOverlay? active = null;
            var settle = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            using var cancel = new CancellationTokenSource();
            desktop.Settle = settle.Task;
            int copies = 0, pins = 0, hides = 0;
            bool entryBeforeHide = false, frozenAfterFinalHide = false;
            var visibility = DependencyPropertyDescriptor.FromProperty(UIElement.VisibilityProperty, typeof(Window));
            void VisibilityChanged(object? sender, EventArgs e)
            {
                if (owner.Visibility != Visibility.Hidden) return;
                if (++hides == 1) owner.Visibility = Visibility.Collapsed;
            }
            visibility.AddValueChanged(owner, VisibilityChanged);
            var states = new List<bool>();
            void StateChanged(object? sender, EventArgs e) => states.Add(CaptureService.IsCapturing);
            CaptureService.CaptureStateChanged += StateChanged;
            desktop.OnObserve = count =>
            {
                if (count == 1) entryBeforeHide = owner.Visibility == Visibility.Collapsed && CaptureService.IsCapturing;
                if (count == 2) frozenAfterFinalHide = owner.Visibility == Visibility.Hidden && hides == 2;
            };
            desktop.OnSettle = () => Require(active is { IsClosed: true } && copies == 1 && owner.Visibility == Visibility.Hidden && CaptureService.IsCapturing,
                "Return settle must follow successful copy, overlay close and owner cleanup while the capture guard remains held.");
            desktop.OnSend = () => Require(active is { IsClosed: true } && owner.Visibility == Visibility.Hidden && CaptureService.IsCapturing,
                "Return submission must follow owner cleanup and precede guard release.");
            var inputs = new CaptureTestInputs(new(0, 0, 20, 20), image, _ =>
            {
                Require(active is { IsClosed: false } && CaptureService.IsCapturing, "Copy must succeed before the overlay closes.");
                copies++;
                if (route == "CopyFailure") throw new InvalidOperationException("Injected copy failure");
            }, desktop)
            {
                RestorePin = _ => { Require(active is { IsClosed: true } && owner.Visibility == Visibility.Hidden && CaptureService.IsCapturing, "Pin must use its separate restoration path after cleanup."); pins++; },
                ShowOverlay = (actualOwner, overlay) =>
                {
                    active = overlay;
                    Require(ReferenceEquals(actualOwner, owner) && desktop.Observations == 2 && owner.Visibility == Visibility.Hidden,
                        "The real capture core must snapshot entry and freeze before invoking its modal boundary.");
                    Require(entryBeforeHide && frozenAfterFinalHide, "Entry snapshot must precede hiding and FreezeSource must follow the final hide, including a visibility change after the first hide.");
                    Require(new WindowInteropHelper(overlay).Handle == IntPtr.Zero && !overlay.IsVisible, "Safe modal override must not create or show an HWND.");
                    overlay.SetRegion(new Int32Rect(0, 0, 20, 20));
                    owner.Visibility = Visibility.Collapsed;
                    desktop.Foreground = ForegroundB;
                    if (route == "ShowFailure") throw new InvalidOperationException("Injected modal failure");
                    if (route == "Cancel") overlay.Cancel();
                    else if (route == "Enter") overlay.HandleSessionKey(System.Windows.Input.Key.Enter);
                    else if (route == "Ctrl+C") overlay.HandleSessionKey(System.Windows.Input.Key.C, System.Windows.Input.ModifierKeys.Control);
                    else
                    {
                        string button = route is "CopyFailure" or "ReturnAbort" ? "Check" : route is "Resume" ? "Copy" : route;
                        Descendants(overlay.Toolbar).OfType<Button>().Single(item => Equals(item.Tag, button)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        if (route == "CopyFailure")
                        {
                            Require(!overlay.IsClosed && !overlay.Result.ReturnToPreviousForeground && overlay.Result.Completion == CaptureCompletion.Cancelled,
                                "Failed copy must retain the open editor and publish no return intent.");
                            overlay.Cancel();
                        }
                    }
                }
            };
            try
            {
                Task<CaptureSessionResult> capture = CaptureService.CaptureEditedAsync(owner, new(), route == "Resume" ? CaptureMode.Resume : CaptureMode.Region, cancel.Token, inputs);
                if (route is "Check" or "ReturnAbort")
                {
                    Require(!capture.IsCompleted && CaptureService.IsCapturing && desktop.Batches.Count == 0, "Capture must remain guarded while asynchronous return is pending.");
                    CaptureSessionResult duplicate = await CaptureService.CaptureEditedAsync(owner, new(), CaptureMode.Region, CancellationToken.None, inputs);
                    Require(duplicate.Completion == CaptureCompletion.Cancelled && desktop.Observations == 2,
                        "A second capture must be rejected before taking another snapshot or showing an overlay.");
                    if (route == "ReturnAbort") cancel.Cancel();
                }
                settle.TrySetResult();
                if (route == "ShowFailure")
                {
                    try { await capture; throw new SelfCheckFailure("Modal failure must propagate."); }
                    catch (InvalidOperationException ex) when (ex.Message == "Injected modal failure") { }
                }
                else
                {
                    CaptureSessionResult result = await capture;
                    Require(result.Completion == (route is "Cancel" or "CopyFailure" ? CaptureCompletion.Cancelled : route == "Pin" ? CaptureCompletion.Pinned : CaptureCompletion.Copied),
                        "Capture result must preserve the completion route.");
                    Require(result.ReturnToPreviousForeground == (route is "Check" or "ReturnAbort"), "Only successful Check may publish return intent, including after Resume.");
                }
                Require(!CaptureService.IsCapturing && states.SequenceEqual(new[] { true, false }), "Every completion or exception must release the capture guard exactly once.");
                Require(desktop.Batches.Count == (route == "Check" ? 1 : 0) && desktop.Settles == (route == "Check" ? 2 : route == "ReturnAbort" ? 1 : 0) && pins == (route == "Pin" ? 1 : 0) &&
                    copies == (route is "Pin" or "Cancel" or "ShowFailure" ? 0 : 1),
                    "Copy, Enter, Ctrl+C, Resume, failures and Pin must retain separate return behavior.");
                Require(route != "Check" || inputs.ReturnOutcome?.Status == "SubmittedConfirmed", "CaptureService must await and record the actual return outcome.");
                Require(route != "ReturnAbort" || inputs.ReturnOutcome?.Status == "Cancelled", "Cancellation during return must preserve successful copy and release the capture guard.");
                Require(active is { IsClosed: true } && new WindowInteropHelper(active).Handle == IntPtr.Zero && !owner.IsVisible && new WindowInteropHelper(owner).Handle == IntPtr.Zero,
                    "The real capture core must close synthetic overlays and owners without creating any HWND.");
            }
            finally
            {
                settle.TrySetResult(); active?.Cancel(); CaptureService.CaptureStateChanged -= StateChanged;
                visibility.RemoveValueChanged(owner, VisibilityChanged); owner.Close();
            }
        }
    }

    private static IEnumerable<DependencyObject> Descendants(DependencyObject root)
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        { DependencyObject child = VisualTreeHelper.GetChild(root, i); yield return child; foreach (DependencyObject descendant in Descendants(child)) yield return descendant; }
    }

    private sealed class Desktop : ICheckReturnDesktop
    {
        internal ReturnForeground Foreground = ForegroundA;
        internal ReturnInput? Input = new(1, false);
        internal bool Valid = true, RealDelay, ReturnAfterSend = true;
        internal int Settles, Observations, Validations;
        internal Action? OnSettle, OnDelay, OnSend;
        internal Action<int>? OnObserve, OnValidate;
        internal Task Settle = Task.CompletedTask;
        internal List<ReturnKeyEvent[]> Batches = new();
        internal List<CancellationToken> SettleTokens = new(), DelayTokens = new();
        public ReturnForeground ObserveForeground() { Observations++; OnObserve?.Invoke(Observations); return Foreground; }
        public bool IsSourceValid(ReturnWindow window) { Validations++; OnValidate?.Invoke(Validations); return Valid && window == A; }
        public ReturnInput? ReadInput() => Input;
        public Task SettleAsync(CancellationToken cancellationToken) { Settles++; SettleTokens.Add(cancellationToken); OnSettle?.Invoke(); return Settle.WaitAsync(cancellationToken); }
        public Task DelayAsync(TimeSpan delay, CancellationToken cancellationToken)
        { DelayTokens.Add(cancellationToken); OnDelay?.Invoke(); return RealDelay ? Task.Delay(delay, cancellationToken) : Task.CompletedTask; }
        public uint Send(ReturnKeyEvent[] events)
        { Require(Foreground.Kind == ReturnWindowKind.External, "Never send input to Unknown, shell, desktop or Kairos foreground."); Batches.Add(events); OnSend?.Invoke(); if (ReturnAfterSend) Foreground = ForegroundA; return (uint)events.Length; }
    }

    private static void Require(bool condition, string message) { if (!condition) throw new SelfCheckFailure(message); }
}
