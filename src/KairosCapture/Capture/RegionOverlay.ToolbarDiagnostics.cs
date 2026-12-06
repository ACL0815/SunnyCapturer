using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using static KairosCapture.Capture.ToolbarScreenProbe;

namespace KairosCapture.Capture;

internal sealed partial class RegionOverlay
{
    private sealed record ReadySummary(long Sequence, DateTimeOffset Utc, string Visibility, bool IsVisible, double EffectiveOpacity,
        DiagnosticRect Calculated, DiagnosticRect MeasuredScreen, double ActualWidth, double ActualHeight);
    private sealed record ManualMark(long Sequence, DateTimeOffset Utc, ProbeEvidence? Result);
    private sealed class ToolbarSession
    {
        internal DateTimeOffset StartUtc;
        internal long StartTicks;
        internal long ReadyTicks;
        internal ReadySummary? LastReady;
        internal OverlaySnapshot? Latest, PreClose;
        internal bool WasReady, Closed, Queued;
        internal long OnRenderAfterReady, CompositionCallbacks, DistinctCompositionTimestamps;
        internal int ReadyEntries, Started, Completed, Stale, AbandonedAtClose, AutoRequests, AutoSuppressed, MarkOverflow;
        internal double ReferenceBuildMs, ReferenceRecheckMs, MaximumReferenceCallbackMs;
        internal int ReferenceCallbackOverflow, ReferenceRenderedPixels;
        internal string? CloseIntent;
        internal DateTimeOffset CloseStartedUtc;
        internal ProbeEvidence? Last, FirstDrawn, FirstNonDrawn, FirstMarkedNonDrawn, FirstMissing, FirstMarkedMissing;
        internal readonly int[] VerdictCounts = new int[4];
        internal readonly List<ToolbarProbeReference.CallbackCost> ReferenceCallbacks = new();
        internal readonly List<ManualMark> Marks = new(4);
        internal MissingRepeat? MissingRepeat;
    }
    private enum RepeatStatus { Delayed, Running, Completed, Aborted }
    private enum RepeatAbort { None, Changed, Unavailable, Busy, LostReady, Close, Shutdown, Superseded, Deadline, AutoLimit }
    private enum ReferenceRelation { Unavailable, Same, Changed }
    private sealed record MissingRepeat(long OriginalSequence, long OriginalGeneration, long Revision, long OriginalCaptureTicks,
        long PlannedTicks, long Sequence, long Generation, RepeatStatus Status = RepeatStatus.Delayed,
        RepeatAbort Abort = RepeatAbort.None, ReferenceRelation Relation = ReferenceRelation.Unavailable,
        long? CaptureIntervalTicks = null, long FinishedTicks = 0, [property: JsonIgnore] ProbeEvidence? Result = null);
    private enum ToolbarProbePhase { Idle, RepeatDelay, WaitingFrames, Preparing, Capturing, Rechecking }
    private ToolbarSession? _toolbarSession;
    private Func<string, LogWriteResult>? _appendSessionSummary;
    private Func<Request, Task<Result>>? _runToolbarProbe;
    private Func<long, Request>? _createToolbarReference;
    private ToolbarProbePhase _toolbarProbePhase;
    private string? _toolbarProbeKey, _lastAutoProbeKey, _pendingAutoProbeKey;
    private TimeSpan? _lastCompositionTime;
    private int _distinctProbeFrames;
    private long _probeSequence, _probeGeneration, _probeDeadline;
    private bool _renderingSubscribed;
    private DispatcherTimer? _toolbarProbeTimer;
    private Request? _pendingToolbarRequest;
    private Request? _missingRepeatOriginalRequest;
    private string? _missingRepeatKey;
    private bool MissingRepeatActive => _toolbarSession?.MissingRepeat is { Status: RepeatStatus.Delayed or RepeatStatus.Running };
    internal Task<LogWriteResult>? SummaryWrite { get; private set; }
    internal bool ToolbarFrameWaitAttached => _renderingSubscribed;
    private static readonly JsonSerializerOptions SummaryJson = new() { Converters = { new JsonStringEnumConverter() } };

    private void InitializeToolbarDiagnostics(Func<string, LogWriteResult>? sink, Func<Request, Task<Result>>? run,
        Func<long, Request>? create)
    {
        if (_liveTrace == null) return;
        _toolbarSession = new(); _appendSessionSummary = sink;
        _runToolbarProbe = run ?? Queue.Submit; _createToolbarReference = create;
        Dispatcher.ShutdownStarted += OnToolbarDispatcherShutdown;
    }

    private void AccumulateToolbarSession(OverlaySnapshot snapshot, OverlayEvent reason)
    {
        if (_toolbarSession is not { } session) return;
        if (session.Latest == null) { session.StartUtc = _liveTrace!.LastUtc; session.StartTicks = _liveTrace.LastTicks; }
        session.Latest = snapshot;
        if (_observedRevision != snapshot.State.Revision)
        {
            _observedRevision = snapshot.State.Revision; _revisionObservedTicks = _liveTrace!.LastTicks;
        }
        bool ready = snapshot.State.Chrome == FrameChromeState.Ready;
        if (ready)
        {
            if (!session.WasReady) { session.ReadyEntries++; session.ReadyTicks = _liveTrace!.LastTicks; }
            ElementObservation toolbar = snapshot.Elements.Single(e => e.Role == ElementRole.Toolbar);
            session.LastReady = new(_liveTrace!.Sequence, _liveTrace.LastUtc, toolbar.Visibility.ToString(), toolbar.IsVisible,
                toolbar.EffectiveOpacity, toolbar.Calculated, toolbar.MeasuredScreen, toolbar.ActualWidth, toolbar.ActualHeight);
            if (reason == OverlayEvent.Rendered) session.OnRenderAfterReady++;
        }
        session.WasReady = ready;
        if (reason == OverlayEvent.Closing) session.PreClose = snapshot;
        if (reason == OverlayEvent.Closing) session.CloseStartedUtc = _liveTrace!.LastUtc;
    }

    private string ToolbarValidityKey(OverlaySnapshot snapshot, bool appearance = true) => JsonSerializer.Serialize(new
    {
        snapshot.State.Revision, snapshot.State.Chrome, Selection, snapshot.Native.ClientScreen, snapshot.Native.WindowDpi,
        snapshot.Dpi.ToDevice, snapshot.Dpi.SceneToClient,
        Elements = snapshot.Elements.Where(e => e.Role is ElementRole.Toolbar or ElementRole.Scene or ElementRole.Chip),
        Tool = Editor.Tool.ToString(), Editor.Thickness, Stroke = Editor.Stroke.ToString(), Hover = appearance && _toolbar.IsMouseOver, Focus = appearance && _toolbar.IsKeyboardFocusWithin
    }, SummaryJson);

    private void ScheduleToolbarProbe(OverlaySnapshot snapshot)
    {
        if (_toolbarSession is not { Closed: false } session) return;
        if (MissingRepeatActive)
        {
            if (snapshot.State.Chrome != FrameChromeState.Ready) InvalidateToolbarProbe(Reason.LostReady);
            else if (_missingRepeatKey != ToolbarValidityKey(snapshot)) InvalidateChangedToolbarProbe();
            return;
        }
        if (snapshot.State.Chrome != FrameChromeState.Ready)
        {
            _pendingAutoProbeKey = null;
            if (_toolbarProbePhase != ToolbarProbePhase.Idle) InvalidateToolbarProbe(Reason.LostReady);
            _lastAutoProbeKey = null;
            return;
        }
        string autoKey = ToolbarValidityKey(snapshot, false);
        if (_toolbarProbePhase is ToolbarProbePhase.Preparing or ToolbarProbePhase.Capturing or ToolbarProbePhase.Rechecking)
        {
            _pendingAutoProbeKey = autoKey == _lastAutoProbeKey ? null : autoKey;
            return;
        }
        string key = ToolbarValidityKey(snapshot);
        if (_toolbarProbePhase == ToolbarProbePhase.WaitingFrames)
        {
            if (_toolbarProbeKey != key || (!_renderingSubscribed && _distinctProbeFrames < 3 && _handle != IntPtr.Zero))
                BeginToolbarWait(_probeSequence, key);
            return;
        }
        if (_lastAutoProbeKey == autoKey) return;
        _lastAutoProbeKey = autoKey;
        if (session.AutoRequests >= 6) { session.AutoSuppressed++; return; }
        session.AutoRequests++;
        BeginToolbarWait(_liveTrace!.Sequence, key);
    }

    private void DrainPendingToolbarProbe()
    {
        string? pending = _pendingAutoProbeKey;
        _pendingAutoProbeKey = null;
        if (pending == null || _toolbarSession is not { Closed: false } ||
            _toolbarProbePhase != ToolbarProbePhase.Idle || Dispatcher.HasShutdownStarted) return;
        ScheduleToolbarProbe(ReadDiagnosticSnapshot());
    }

    private void MarkToolbarProbe()
    {
        if (_toolbarSession is not { Closed: false } session) return;
        _pendingAutoProbeKey = null;
        long sequence = _liveTrace!.Sequence; DateTimeOffset utc = _liveTrace.LastUtc;
        if (session.Marks.Count == 4) { session.Marks.RemoveAt(0); session.MarkOverflow++; }
        if (_toolbarProbePhase != ToolbarProbePhase.Idle) InvalidateToolbarProbe(Reason.Superseded);
        session.Marks.Add(new(sequence, utc, null));
        if (ChromeState != FrameChromeState.Ready)
        {
            PublishToolbarResult(Unknown(sequence, Reason.LostReady), NewProbeEvidence(sequence, ++_probeGeneration)); return;
        }
        BeginToolbarWait(sequence, ToolbarValidityKey(ReadDiagnosticSnapshot()));
    }

    private void BeginToolbarWait(long sequence, string key)
    {
        DetachToolbarWait(); _probeGeneration++;
        _probeSequence = sequence; _toolbarProbeKey = key;
        _activeProbeEvidence = NewProbeEvidence(sequence, _probeGeneration);
        _lastAutoProbeKey = ToolbarValidityKey(ReadDiagnosticSnapshot(), false);
        _distinctProbeFrames = 0; _lastCompositionTime = null;
        _toolbarProbePhase = ToolbarProbePhase.WaitingFrames;
        if (_handle != IntPtr.Zero)
        {
            CompositionTarget.Rendering += OnToolbarComposition;
            _renderingSubscribed = true;
        }
        ArmToolbarDeadline(500);
    }

    private void OnToolbarComposition(object? sender, EventArgs args)
    {
        if (args is RenderingEventArgs frame) ObserveCompositionFrame(frame.RenderingTime);
    }

    internal void ObserveCompositionFrame(TimeSpan timestamp)
    {
        if (_toolbarSession is not { Closed: false } session || _toolbarProbePhase != ToolbarProbePhase.WaitingFrames) return;
        if (_distinctProbeFrames >= 3) return;
        session.CompositionCallbacks++;
        if (ChromeState != FrameChromeState.Ready) { InvalidateToolbarProbe(Reason.LostReady); return; }
        string key = ToolbarValidityKey(ReadDiagnosticSnapshot());
        if (key != _toolbarProbeKey)
        {
            if (MissingRepeatActive) { InvalidateChangedToolbarProbe(); return; }
            BeginToolbarWait(_probeSequence, key);
        }
        if (_lastCompositionTime == timestamp) return;
        _lastCompositionTime = timestamp; session.DistinctCompositionTimestamps++;
        _activeProbeEvidence = _activeProbeEvidence! with
        {
            Frames = _activeProbeEvidence.Frames.Add(new(timestamp.Ticks, Stopwatch.GetTimestamp()))
        };
        if (++_distinctProbeFrames < 3) return;
        DetachToolbarWait(stopDeadline: false);
        long generation = _probeGeneration;
        Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
        {
            if (_toolbarSession is { Closed: false } && _toolbarProbePhase == ToolbarProbePhase.WaitingFrames &&
                _distinctProbeFrames >= 3 && generation == _probeGeneration) DispatchToolbarProbe();
        }));
    }

    private void ArmToolbarDeadline(int milliseconds)
    {
        _toolbarProbeTimer ??= new DispatcherTimer(DispatcherPriority.Background, Dispatcher);
        _toolbarProbeTimer.Stop(); _toolbarProbeTimer.Tick -= OnToolbarDeadline;
        _toolbarProbeTimer.Interval = TimeSpan.FromMilliseconds(milliseconds);
        _toolbarProbeTimer.Tick += OnToolbarDeadline; _toolbarProbeTimer.Start();
    }

    private void OnToolbarDeadline(object? sender, EventArgs args) => ExpireToolbarProbe();
    private void OnToolbarDispatcherShutdown(object? sender, EventArgs args)
    {
        _pendingAutoProbeKey = null;
        if (_toolbarProbePhase != ToolbarProbePhase.Idle) InvalidateToolbarProbe(Reason.DispatcherShutdown);
        DetachToolbarWait();
    }
    internal void ExpireToolbarProbe()
    {
        if (_toolbarSession == null) return;
        if (_toolbarProbePhase == ToolbarProbePhase.RepeatDelay) { StartMissingRepeat(); return; }
        if (_toolbarProbePhase != ToolbarProbePhase.Idle)
            InvalidateToolbarProbe(_toolbarProbePhase == ToolbarProbePhase.WaitingFrames ? Reason.NoFrames : Reason.Deadline);
    }

    private void DetachToolbarWait(bool stopDeadline = true)
    {
        if (_renderingSubscribed) CompositionTarget.Rendering -= OnToolbarComposition;
        _renderingSubscribed = false;
        if (stopDeadline && _toolbarProbeTimer != null) { _toolbarProbeTimer.Stop(); _toolbarProbeTimer.Tick -= OnToolbarDeadline; }
    }

    private bool ToolbarRequestCurrent(long generation) => _toolbarSession is { Closed: false } &&
        generation == _probeGeneration && Stopwatch.GetTimestamp() <= _probeDeadline &&
        ChromeState == FrameChromeState.Ready && _toolbarProbeKey == ToolbarValidityKey(ReadDiagnosticSnapshot());

    private async Task<Request> CreateToolbarReferenceAsync(long sequence, long generation, bool recheck)
    {
        void Record(ToolbarProbeReference.CallbackCost cost)
        {
            if (_toolbarSession is not { Closed: false } session || generation != _probeGeneration) return;
            if (session.ReferenceCallbacks.Count == 24) { session.ReferenceCallbacks.RemoveAt(0); session.ReferenceCallbackOverflow++; }
            session.ReferenceCallbacks.Add(cost with { Stage = (recheck ? "recheck-" : "build-") + cost.Stage });
            session.MaximumReferenceCallbackMs = Math.Max(session.MaximumReferenceCallbackMs, cost.Milliseconds);
            session.ReferenceRenderedPixels += cost.RenderedPixels;
            if (recheck) session.ReferenceRecheckMs += cost.Milliseconds; else session.ReferenceBuildMs += cost.Milliseconds;
        }
        long started = Stopwatch.GetTimestamp();
        OverlaySnapshot snapshot;
        try
        {
            if (!ToolbarRequestCurrent(generation)) throw new OperationCanceledException();
            snapshot = ReadDiagnosticSnapshot();
            ProbeContext context = ReadProbeContext(snapshot);
            _activeProbeEvidence = recheck ? _activeProbeEvidence! with { BeforeRecheck = context }
                : _activeProbeEvidence! with { BeforeReference = context };
            if (_createToolbarReference != null) return _createToolbarReference(sequence);
            if (snapshot.Dpi.SceneToClient.Status != ObservationStatus.Known || snapshot.Dpi.ToDevice.Status != ObservationStatus.Known)
                throw new InvalidOperationException("Physical mapping is unavailable.");
            Matrix mapping = snapshot.Dpi.SceneToClient.Matrix; mapping.Append(snapshot.Dpi.ToDevice.Matrix);
            if (Math.Abs(mapping.M11 - 1) > .000001 || Math.Abs(mapping.M22 - 1) > .000001 ||
                Math.Abs(mapping.M12) > .000001 || Math.Abs(mapping.M21) > .000001 || Math.Abs(mapping.OffsetX) > .000001 || Math.Abs(mapping.OffsetY) > .000001)
                throw new InvalidOperationException("Physical mapping is unsupported.");
        }
        finally { Record(new("mapping", Stopwatch.GetElapsedTime(started).TotalMilliseconds, 0, 0)); }
        ElementObservation toolbar = snapshot.Elements.Single(e => e.Role == ElementRole.Toolbar);
        ElementObservation scene = snapshot.Elements.Single(e => e.Role == ElementRole.Scene);
        return await ToolbarProbeReference.CreateAsync(sequence, _visualRevision, _handle, _bounds, _toolbar, _toolbarSurface, _scene, _screenshot,
            toolbar.MeasuredScreen, scene.MeasuredScreen, Selection, FrameHandles().Select(h => h.Center).ToImmutableArray(),
            snapshot.Elements.Single(e => e.Role == ElementRole.Chip).MeasuredScreen,
            () => ToolbarRequestCurrent(generation), Record);
    }

    private void DispatchToolbarProbe()
    {
        DetachToolbarWait();
        _toolbarProbePhase = ToolbarProbePhase.Preparing;
        long generation = ++_probeGeneration;
        _activeProbeEvidence = _activeProbeEvidence! with { Generation = generation };
        _probeDeadline = DeadlineAfter(1200);
        ArmToolbarDeadline(1200);
        _ = RunToolbarProbeAsync(generation, _probeSequence);
    }

    private async Task RunToolbarProbeAsync(long generation, long sequence)
    {
        try
        {
            if (!ToolbarRequestCurrent(generation)) throw new OperationCanceledException();
            Request request = await CreateToolbarReferenceAsync(sequence, generation, false);
            if (!ToolbarRequestCurrent(generation)) throw new OperationCanceledException();
            if (request.Sequence != sequence || request.Revision != _activeProbeEvidence!.Revision) throw new OperationCanceledException();
            if (MissingRepeatActive && !CheckRepeatReference(request)) { InvalidateToolbarProbe(Reason.ReferenceInvalid); return; }
            _pendingToolbarRequest = request with { DeadlineTicks = _probeDeadline };
            _toolbarProbePhase = ToolbarProbePhase.Capturing;
            _toolbarSession!.Started++;
            Result result;
            try { result = await _runToolbarProbe!(_pendingToolbarRequest); }
            catch (Exception error) { result = Unknown(sequence, Reason.WorkerFailure, error.HResult); }
            await Dispatcher.InvokeAsync(() => { }, DispatcherPriority.Background);
            if (_toolbarSession is { Closed: false } && generation == _probeGeneration)
                _activeProbeEvidence = _activeProbeEvidence! with { Result = result };
            if (!ToolbarRequestCurrent(generation)) throw new OperationCanceledException();
            _toolbarProbePhase = ToolbarProbePhase.Rechecking;
            Request rechecked = await CreateToolbarReferenceAsync(sequence, generation, true);
            if (!ToolbarRequestCurrent(generation)) throw new OperationCanceledException();
            if (result.Sequence != sequence || (result.Reason == Reason.None && result.Revision != request.Revision))
                result = Unknown(sequence, Reason.ReferenceInvalid);
            if (!ToolbarProbeReference.SameReference(request, rechecked))
            {
                _toolbarSession!.Stale++;
                result = result with { Verdict = Verdict.Unknown, Reason = Reason.ReferenceInvalid };
            }
            if (MissingRepeatActive && !CheckRepeatReference(rechecked)) { InvalidateToolbarProbe(Reason.ReferenceInvalid); return; }
            DetachToolbarWait(); _pendingToolbarRequest = null; _toolbarProbePhase = ToolbarProbePhase.Idle;
            _toolbarSession!.Completed++;
            if (MissingRepeatActive)
            {
                if (result.Reason is Reason.Deadline or Reason.Superseded or Reason.Closed or Reason.LostReady or Reason.DispatcherShutdown)
                    AbortMissingRepeat(result.Reason switch
                    {
                        Reason.Deadline => RepeatAbort.Deadline, Reason.Superseded => RepeatAbort.Superseded,
                        Reason.Closed => RepeatAbort.Close, Reason.LostReady => RepeatAbort.LostReady, _ => RepeatAbort.Shutdown
                    }, _activeProbeEvidence);
                else CompleteMissingRepeat(result, _activeProbeEvidence!);
                _activeProbeEvidence = null;
                return;
            }
            PublishToolbarResult(result, _activeProbeEvidence);
            ProbeEvidence original = _activeProbeEvidence!;
            _activeProbeEvidence = null;
            if (result.Verdict == Verdict.Missing && _toolbarSession.MissingRepeat == null)
                ScheduleMissingRepeat(original, request, result);
            DrainPendingToolbarProbe();
        }
        catch (OperationCanceledException)
        {
            if (_toolbarSession is { Closed: false } session && generation == _probeGeneration)
            {
                session.Stale++;
                if (Stopwatch.GetTimestamp() > _probeDeadline) InvalidateToolbarProbe(Reason.Deadline);
                else if (ChromeState != FrameChromeState.Ready) InvalidateToolbarProbe(Reason.LostReady);
                else if (MissingRepeatActive && _missingRepeatKey != ToolbarValidityKey(ReadDiagnosticSnapshot()))
                    InvalidateChangedToolbarProbe();
                else InvalidateToolbarProbe(Reason.ReferenceInvalid);
            }
        }
        catch (Exception error)
        {
            if (_toolbarSession is { Closed: false } && generation == _probeGeneration)
                InvalidateToolbarProbe(Reason.ReferenceInvalid, error.HResult);
        }
    }

    private void InvalidateToolbarProbe(Reason reason, int code = 0)
    {
        ProbeEvidence? evidence = _activeProbeEvidence;
        DetachToolbarWait(); _probeGeneration++;
        _pendingToolbarRequest = null; _toolbarProbePhase = ToolbarProbePhase.Idle;
        if (MissingRepeatActive)
        {
            if (evidence != null && code != 0)
                evidence = evidence with { Result = (evidence.Result ?? Unknown(evidence.Sequence, reason)) with { Code = code } };
            AbortMissingRepeat(reason switch
            {
                Reason.LostReady => RepeatAbort.LostReady, Reason.Closed => RepeatAbort.Close,
                Reason.DispatcherShutdown => RepeatAbort.Shutdown, Reason.Superseded => RepeatAbort.Superseded,
                Reason.Deadline or Reason.NoFrames => RepeatAbort.Deadline,
                _ => _toolbarSession!.MissingRepeat!.Relation == ReferenceRelation.Changed ? RepeatAbort.Changed : RepeatAbort.Unavailable
            }, evidence);
            _activeProbeEvidence = null;
            _pendingAutoProbeKey = null;
            return;
        }
        PublishToolbarResult(Unknown(_probeSequence, reason, code), evidence);
        _activeProbeEvidence = null;
        DrainPendingToolbarProbe();
    }

    private void ScheduleMissingRepeat(ProbeEvidence original, Request request, Result result)
    {
        if (_toolbarSession is not { Closed: false, MissingRepeat: null } session) return;
        long due = DeadlineAfter(1000);
        session.MissingRepeat = new(original.Sequence, original.Generation, original.Revision, result.StartedTicks,
            due, -original.Sequence, _probeGeneration + 1);
        if (session.AutoRequests >= 6) { AbortMissingRepeat(RepeatAbort.AutoLimit); return; }
        session.AutoRequests++;
        if (_pendingAutoProbeKey != null || _toolbarProbePhase != ToolbarProbePhase.Idle) { AbortMissingRepeat(RepeatAbort.Busy); return; }
        _missingRepeatOriginalRequest = request;
        _missingRepeatKey = _toolbarProbeKey;
        _toolbarProbePhase = ToolbarProbePhase.RepeatDelay;
        _activeProbeEvidence = null;
        ArmToolbarDeadline(1000);
    }

    private void StartMissingRepeat()
    {
        if (_toolbarSession is not { Closed: false, MissingRepeat: { Status: RepeatStatus.Delayed } repeat }) return;
        if (_toolbarProbePhase != ToolbarProbePhase.RepeatDelay) { AbortMissingRepeat(RepeatAbort.Busy); return; }
        if (Dispatcher.HasShutdownStarted) { InvalidateToolbarProbe(Reason.DispatcherShutdown); return; }
        if (ChromeState != FrameChromeState.Ready) { InvalidateToolbarProbe(Reason.LostReady); return; }
        if (_missingRepeatKey != ToolbarValidityKey(ReadDiagnosticSnapshot())) { InvalidateChangedToolbarProbe(); return; }
        long remaining = repeat.PlannedTicks - Stopwatch.GetTimestamp();
        if (remaining > 0) { ArmToolbarDeadline(Math.Max(1, (int)Math.Ceiling(1000d * remaining / Stopwatch.Frequency))); return; }
        BeginToolbarWait(repeat.Sequence, _missingRepeatKey!);
        _toolbarSession.MissingRepeat = repeat with { Status = RepeatStatus.Running, Generation = _probeGeneration };
    }

    private bool CheckRepeatReference(Request request)
    {
        if (_missingRepeatOriginalRequest is not { } original)
        {
            _toolbarSession!.MissingRepeat = _toolbarSession.MissingRepeat! with { Relation = ReferenceRelation.Unavailable };
            return false;
        }
        bool same = original.Revision == request.Revision && ToolbarProbeReference.SameReference(original, request);
        _toolbarSession!.MissingRepeat = _toolbarSession.MissingRepeat! with { Relation = same ? ReferenceRelation.Same : ReferenceRelation.Changed };
        return same;
    }

    private void InvalidateChangedToolbarProbe()
    {
        if (MissingRepeatActive)
            _toolbarSession!.MissingRepeat = _toolbarSession.MissingRepeat! with { Relation = ReferenceRelation.Changed };
        InvalidateToolbarProbe(Reason.ReferenceInvalid);
    }

    private void CompleteMissingRepeat(Result result, ProbeEvidence evidence)
    {
        if (result.Verdict == Verdict.Unknown) result = result with { Revision = evidence.Revision };
        MissingRepeat repeat = _toolbarSession!.MissingRepeat!;
        _toolbarSession.MissingRepeat = repeat with
        {
            Generation = evidence.Generation, Status = RepeatStatus.Completed, FinishedTicks = Stopwatch.GetTimestamp(),
            CaptureIntervalTicks = repeat.OriginalCaptureTicks > 0 && result.StartedTicks >= repeat.OriginalCaptureTicks
                ? result.StartedTicks - repeat.OriginalCaptureTicks : null,
            Result = evidence with { Result = result }
        };
        _toolbarSession.VerdictCounts[(int)result.Verdict]++;
        TraceToolbarResult(result);
        _missingRepeatOriginalRequest = null; _missingRepeatKey = null;
    }

    private void AbortMissingRepeat(RepeatAbort reason, ProbeEvidence? evidence = null)
    {
        if (_toolbarSession?.MissingRepeat is not { } repeat) return;
        _toolbarSession.MissingRepeat = repeat with
        {
            Status = RepeatStatus.Aborted, Abort = reason, FinishedTicks = Stopwatch.GetTimestamp(),
            Generation = evidence?.Generation ?? repeat.Generation,
            Relation = reason == RepeatAbort.Unavailable ? ReferenceRelation.Unavailable : repeat.Relation,
            CaptureIntervalTicks = repeat.OriginalCaptureTicks > 0 && evidence?.Result is { StartedTicks: > 0 } captured && captured.StartedTicks >= repeat.OriginalCaptureTicks
                ? captured.StartedTicks - repeat.OriginalCaptureTicks : null,
            Result = evidence == null ? null : evidence with { Result = (evidence.Result ?? Unknown(repeat.Sequence, Reason.ReferenceInvalid)) with
            { Sequence = repeat.Sequence, Verdict = Verdict.Unknown, Reason = reason switch
            {
                RepeatAbort.Close => Reason.Closed, RepeatAbort.Shutdown => Reason.DispatcherShutdown,
                RepeatAbort.LostReady => Reason.LostReady, RepeatAbort.Superseded => Reason.Superseded,
                RepeatAbort.Deadline => Reason.Deadline, _ => Reason.ReferenceInvalid
            }, Revision = evidence.Revision } }
        };
        _missingRepeatOriginalRequest = null; _missingRepeatKey = null;
        _pendingAutoProbeKey = null;
        DetachToolbarWait(); _toolbarProbePhase = ToolbarProbePhase.Idle;
    }

    private void PublishToolbarResult(Result result, ProbeEvidence? evidence = null)
    {
        if (_toolbarSession is not { Closed: false } session) return;
        evidence ??= NewProbeEvidence(result.Sequence, _probeGeneration);
        if (result.Verdict == Verdict.Unknown) result = result with { Revision = evidence.Revision };
        evidence = evidence with { Result = result };
        session.Last = evidence;
        session.VerdictCounts[(int)result.Verdict]++;
        if (result.Verdict == Verdict.Drawn) session.FirstDrawn ??= evidence;
        if (result.Verdict is Verdict.Missing or Verdict.Ambiguous) session.FirstNonDrawn ??= evidence;
        TraceToolbarResult(result);
        int mark = session.Marks.FindIndex(m => m.Sequence == result.Sequence);
        if (mark < 0)
        {
            if (result.Verdict == Verdict.Missing) session.FirstMissing ??= evidence;
            return;
        }
        if (result.Verdict == Verdict.Missing) session.FirstMarkedMissing ??= evidence;
        session.Marks[mark] = session.Marks[mark] with { Result = evidence };
        if (result.Verdict is Verdict.Missing or Verdict.Ambiguous) session.FirstMarkedNonDrawn ??= evidence;
    }

    private void CloseToolbarDiagnostics()
    {
        if (_toolbarSession is not { Closed: false } session) return;
        _pendingAutoProbeKey = null;
        if (session.Last == null && _toolbarProbePhase == ToolbarProbePhase.Idle)
            PublishToolbarResult(Unknown(0, session.LastReady == null ? Reason.NeverReady : Reason.NotRequested));
        if (_toolbarProbePhase is ToolbarProbePhase.Preparing or ToolbarProbePhase.Capturing or ToolbarProbePhase.Rechecking) session.AbandonedAtClose++;
        if (_toolbarProbePhase != ToolbarProbePhase.Idle) InvalidateToolbarProbe(Reason.Closed);
        session.Closed = true; DetachToolbarWait();
        Dispatcher.ShutdownStarted -= OnToolbarDispatcherShutdown;
    }

    private void ObserveCloseIntent(string reason)
    {
        _closeIntent ??= reason;
        if (_toolbarSession is { Closed: false } session) session.CloseIntent ??= reason;
    }

    private void QueueToolbarSummary()
    {
        if (_toolbarSession is not { Queued: false } session) return;
        session.Queued = true;
        var contexts = new List<string>();
        var evidenceOptions = new JsonSerializerOptions(EvidenceJson);
        evidenceOptions.Converters.Add(new CompactEvidence(contexts));
        string row = Row("OverlaySession", json =>
        {
            json.WriteNumber("schema", 1); _liveTrace!.WriteIdentity(json);
            json.WriteString("startUtc", session.StartUtc); json.WriteString("endUtc", _liveTrace.LastUtc);
            json.WriteString("closeStartedUtc", session.CloseStartedUtc);
            json.WriteNumber("startTicks", session.StartTicks); json.WriteNumber("endTicks", _liveTrace.LastTicks); json.WriteNumber("frequency", Stopwatch.Frequency);
            json.WriteNumber("durationMs", 1000d * (_liveTrace.LastTicks - session.StartTicks) / Stopwatch.Frequency);
            json.WriteString("completion", Result.Completion.ToString()); json.WriteString("endReason", Failure == null ? Result.Completion.ToString() : "Failure");
            json.WriteString("closeIntent", session.CloseIntent);
            json.WriteNumber("failureCode", Failure?.HResult ?? 0); json.WriteBoolean("rawAccepted", _rawAccepted);
            json.WriteString("preCloseChrome", session.PreClose?.State.Chrome.ToString());
            json.WriteString("preCloseGesture", session.PreClose?.State.Gesture.ToString());
            json.WriteString("gestureEnd", session.PreClose?.State.End.ToString());
            json.WriteString("terminalChrome", session.Latest?.State.Chrome.ToString());
            json.WriteString("terminalGesture", session.Latest?.State.Gesture.ToString());
            json.WriteBoolean("editing", _editing); json.WriteBoolean("ocr", _ocrMode);
            json.WriteNumber("readyEntries", session.ReadyEntries);
            json.WritePropertyName("lastReady"); JsonSerializer.Serialize(json, session.LastReady, SummaryJson);
            json.WriteNumber("chromeOnRenderAfterReady", session.OnRenderAfterReady);
            json.WriteNumber("compositionCallbacksDuringWait", session.CompositionCallbacks);
            json.WriteNumber("distinctCompositionTimestampsDuringWait", session.DistinctCompositionTimestamps);
            json.WritePropertyName("nativeAtEnd"); JsonSerializer.Serialize(json, session.Latest?.Native, SummaryJson);
            json.WritePropertyName("dpiAtEnd"); JsonSerializer.Serialize(json, session.Latest?.Dpi, SummaryJson);
            json.WriteNumber("started", session.Started); json.WriteNumber("completed", session.Completed);
            json.WriteNumber("stale", session.Stale); json.WriteNumber("abandonedAtClose", session.AbandonedAtClose);
            json.WriteNumber("autoSuppressed", session.AutoSuppressed); json.WriteNumber("markOverflow", session.MarkOverflow);
            json.WriteNumber("referenceBuildMs", session.ReferenceBuildMs); json.WriteNumber("referenceRecheckMs", session.ReferenceRecheckMs);
            json.WritePropertyName("evidence");
            JsonSerializer.Serialize(json, new[] { session.Last, session.FirstDrawn, session.FirstNonDrawn, session.FirstMissing,
                session.FirstMarkedNonDrawn, session.FirstMarkedMissing, session.MissingRepeat?.Result }
                .Concat(session.Marks.Select(m => m.Result)).OfType<ProbeEvidence>().DistinctBy(e => e.Generation), evidenceOptions);
            json.WritePropertyName("probeContexts"); json.WriteStartArray();
            foreach (string context in contexts) json.WriteRawValue(context);
            json.WriteEndArray();
            json.WritePropertyName("probeContextProjection");
            JsonSerializer.Serialize(json, new
            {
                kind = "TargetedFields",
                omitted = new[] { "HistoricalFullNativeSnapshot", "ChipAndFrameChromeElements", "SubmittedHandleRectangles",
                    "LayoutWantedLoadedHitTestVisible", "LayoutActualDesiredSize", "LayoutCanvasCoordinates",
                    "LayoutCalculatedRevisionAndCurrent", "LayoutObservedSceneAndExpectedScreen", "NeutralAncestorClips", "ChildClipDuplicate" },
                native = "Result before/after retain selected native facts; nativeAtEnd is not historical probe geometry",
                pixels = "NotCollected"
            }, SummaryJson);
            json.WritePropertyName("missingRepeat");
            if (session.MissingRepeat is not { } repeat) json.WriteNullValue();
            else
            {
                json.WriteStartObject(); json.WritePropertyName("observation"); JsonSerializer.Serialize(json, repeat, SummaryJson);
                json.WritePropertyName("result"); WriteProbeResult(json, repeat.Result); json.WriteEndObject();
            }
            json.WritePropertyName("lastProbe"); WriteProbeResult(json, session.Last);
            json.WritePropertyName("firstDrawn"); WriteProbeResult(json, session.FirstDrawn);
            json.WritePropertyName("firstNonDrawn"); WriteProbeResult(json, session.FirstNonDrawn);
            json.WritePropertyName("firstMissing"); WriteProbeResult(json, session.FirstMissing);
            json.WritePropertyName("verdictCounts"); json.WriteStartObject();
            foreach (Verdict verdict in Enum.GetValues<Verdict>()) json.WriteNumber(verdict.ToString(), session.VerdictCounts[(int)verdict]);
            json.WriteEndObject();
            json.WriteNumber("maximumReferenceCallbackMs", session.MaximumReferenceCallbackMs);
            json.WriteNumber("referenceRenderedPixels", session.ReferenceRenderedPixels);
            json.WriteNumber("referenceCallbackOverflow", session.ReferenceCallbackOverflow);
            json.WritePropertyName("referenceCallbacks"); JsonSerializer.Serialize(json, session.ReferenceCallbacks, SummaryJson);
            json.WritePropertyName("firstMarkedNonDrawn"); WriteProbeResult(json, session.FirstMarkedNonDrawn);
            json.WritePropertyName("firstMarkedMissing"); WriteProbeResult(json, session.FirstMarkedMissing);
            json.WritePropertyName("marks"); json.WriteStartArray();
            foreach (ManualMark mark in session.Marks)
            {
                json.WriteStartObject(); json.WriteNumber("seq", mark.Sequence); json.WriteString("utc", mark.Utc);
                json.WritePropertyName("result"); WriteProbeResult(json, mark.Result); json.WriteEndObject();
            }
            json.WriteEndArray();
            json.WriteNumber("verboseLastSeq", _liveTrace.Sequence); json.WriteNumber("verboseWriteFailures", _liveTrace.WriteFailures);
            json.WriteNumber("verboseLastWriteCode", _liveTrace.LastWriteCode);
            json.WriteNumber("priorSessionWriteFailures", App.SessionWriteFailures);
            json.WriteNumber("priorSessionWriteSuppressions", App.SessionWriteSuppressions);
        });
        SummaryWrite = App.QueueOverlaySession(row, _appendSessionSummary);
    }

    private static void WriteProbeResult(Utf8JsonWriter json, ProbeEvidence? evidence, bool native = true)
    {
        if (evidence?.Result is not { } result) { json.WriteNullValue(); return; }
        json.WriteStartObject();
        json.WriteNumber("seq", result.Sequence); json.WriteString("verdict", result.Verdict.ToString()); json.WriteString("reason", result.Reason.ToString());
        json.WritePropertyName("drawn"); JsonSerializer.Serialize(json, result.Drawn);
        json.WriteNumber("discriminative", result.Discriminative); json.WriteNumber("present", result.Present); json.WriteNumber("absent", result.Absent);
        json.WriteNumber("controlsMatched", result.ControlsMatched); json.WriteNumber("code", result.Code); json.WriteNumber("captureMs", result.CaptureMs);
        json.WriteNumber("revision", result.Revision); json.WriteNumber("captureStartedTicks", result.StartedTicks); json.WriteNumber("captureEndedTicks", result.EndedTicks);
        json.WriteNumber("evidenceId", evidence.Generation);
        if (result.CaptureUtc.HasValue) json.WriteString("captureUtc", result.CaptureUtc.Value);
        if (result.SampleArea is { } area) WriteRect(json, "sample", new(ObservationStatus.Known, area.X, area.Y, area.Width, area.Height));
        foreach (var pair in new[] { ("before", result.Before), ("after", result.After) })
        {
            if (!native || pair.Item2 is not { } facts) continue;
            json.WritePropertyName(pair.Item1); json.WriteStartObject();
            WriteNumber(json, "visible", facts.Geometry.Visible); WriteNumber(json, "cloaked", facts.Cloaked);
            WriteNumber(json, "topmost", facts.Topmost); WriteNumber(json, "foreground", facts.Foreground);
            WriteNumber(json, "foregroundOwnProcess", facts.ForegroundOwnProcess); WriteNumber(json, "occluded", facts.Occluded);
            WriteRect(json, "clientScreen", facts.Geometry.ClientScreen); WriteNumber(json, "windowDpi", facts.Geometry.WindowDpi);
            json.WriteEndObject();
        }
        json.WriteEndObject();
    }
}
