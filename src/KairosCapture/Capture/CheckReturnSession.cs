using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace KairosCapture.Capture;

internal readonly record struct ReturnWindow(IntPtr Handle, uint ProcessId, uint ThreadId);
internal enum ReturnWindowKind { Unknown, Kairos, External }
internal readonly record struct ReturnForeground(ReturnWindow Window, ReturnWindowKind Kind);
internal readonly record struct ReturnInput(uint LastInputTick, bool Held);
internal sealed record CheckReturnOutcome(string Status, ReturnDelivery? Delivery = null, ReturnForeground? Observed = null, string? Reason = null);

internal interface ICheckReturnDesktop
{
    ReturnForeground ObserveForeground();
    bool IsSourceValid(ReturnWindow window);
    ReturnInput? ReadInput();
    Task SettleAsync(CancellationToken cancellationToken);
    Task DelayAsync(TimeSpan delay, CancellationToken cancellationToken);
    uint Send(ReturnKeyEvent[] events);
}

internal sealed class CheckReturnSession
{
    private readonly ReturnChord _chord;
    private readonly ICheckReturnDesktop _desktop;
    private readonly ReturnForeground _entry;
    private ReturnWindow? _source;
    private bool _sourceFrozen;
    private readonly object _completionLock = new();
    private Task<CheckReturnOutcome>? _completion;

    internal CheckReturnSession(ReturnChord chord, ICheckReturnDesktop desktop)
    {
        _chord = chord; _desktop = desktop;
        try { _entry = desktop.ObserveForeground(); }
        catch (Exception) { _entry = default; }
    }

    internal void FreezeSource()
    {
        if (_sourceFrozen) return;
        _sourceFrozen = true;
        try
        {
            ReturnForeground beforeOverlay = _desktop.ObserveForeground();
            if (_entry.Kind == ReturnWindowKind.External && _desktop.IsSourceValid(_entry.Window)) _source = _entry.Window;
            else if (beforeOverlay.Kind == ReturnWindowKind.External && _desktop.IsSourceValid(beforeOverlay.Window)) _source = beforeOverlay.Window;
        }
        catch (Exception) { _source = null; }
    }

    internal Task<CheckReturnOutcome> CompleteAsync(CaptureSessionResult result, CancellationToken cancellationToken = default)
    {
        lock (_completionLock)
        {
            if (_completion != null) return _completion;
            var completion = new TaskCompletionSource<CheckReturnOutcome>(TaskCreationOptions.RunContinuationsAsynchronously);
            _completion = completion.Task;
            _ = FinishAsync();
            return _completion;

            async Task FinishAsync() => completion.TrySetResult(await CompleteCoreAsync(result, cancellationToken));
        }
    }

    private async Task<CheckReturnOutcome> CompleteCoreAsync(CaptureSessionResult result, CancellationToken cancellationToken)
    {
        ReturnDelivery? delivery = null;
        ReturnForeground? observed = null;
        try
        {
            if (result.Completion != CaptureCompletion.Copied || !result.ReturnToPreviousForeground) return new("NoIntent");
            if (_chord.IsDisabled) return new("Disabled");
            if (_source is not { } source) return new("UnknownSource");
            if (cancellationToken.IsCancellationRequested) return new("Cancelled");
            var watch = Stopwatch.StartNew();
            using var budget = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            budget.CancelAfter(TimeSpan.FromMilliseconds(500));
            CancellationToken token = budget.Token;
            ReturnInput? initial = _desktop.ReadInput();
            await _desktop.SettleAsync(token).WaitAsync(token);
            ReturnForeground? stable = null;
            while (true)
            {
                token.ThrowIfCancellationRequested();
                if (watch.Elapsed.TotalMilliseconds >= 500) return new("ForegroundTimeout", Observed: observed);
                if (!_desktop.IsSourceValid(source)) return new("StaleSource");
                ReturnForeground current = _desktop.ObserveForeground();
                observed = current;
                if (current.Kind == ReturnWindowKind.External && current.Window == source) return new("AlreadyReturned", Observed: current);
                if (initial is null || _desktop.ReadInput() is not { } input) return new("UnknownInput");
                if (initial.Value.Held || input.Held) return new("HeldInput");
                if (input.LastInputTick != initial.Value.LastInputTick) return new("InterveningInput");
                if (current.Kind == ReturnWindowKind.External)
                {
                    if (stable is { } previous)
                    {
                        if (current != previous) return new("ForegroundChanged", Observed: current);
                        break;
                    }
                    stable = current;
                }
                else stable = null;
                double remaining = 500 - watch.Elapsed.TotalMilliseconds;
                if (remaining <= 0) return new("ForegroundTimeout", Observed: current);
                await _desktop.DelayAsync(TimeSpan.FromMilliseconds(Math.Min(25, remaining)), token).WaitAsync(token);
            }

            token.ThrowIfCancellationRequested();
            if (!_desktop.IsSourceValid(source)) return new("StaleSource");
            ReturnForeground final = _desktop.ObserveForeground();
            observed = final;
            if (final.Kind == ReturnWindowKind.External && final.Window == source) return new("AlreadyReturned", Observed: final);
            if (final != stable) return new("ForegroundChanged", Observed: final);
            if (_desktop.ReadInput() is not { } last) return new("UnknownInput");
            if (last.Held) return new("HeldInput");
            if (last.LastInputTick != initial.Value.LastInputTick) return new("InterveningInput");
            token.ThrowIfCancellationRequested();
            if (watch.Elapsed.TotalMilliseconds >= 500) return new("ForegroundTimeout");
            delivery = ReturnInputSender.Send(_chord, _desktop.Send);
            if (!delivery.CleanupSucceeded) return new("CleanupFailed", delivery);
            if (delivery.SenderFailed) return new("SenderFailed", delivery);
            if (delivery.Accepted != delivery.Expected) return new("PartialSubmission", delivery);

            observed = null;
            await _desktop.SettleAsync(token).WaitAsync(token);
            while (true)
            {
                token.ThrowIfCancellationRequested();
                double remaining = 500 - watch.Elapsed.TotalMilliseconds;
                if (remaining <= 0) return new("SubmittedUnconfirmed", delivery, observed, "ForegroundTimeout");
                if (!_desktop.IsSourceValid(source)) return new("SubmittedUnconfirmed", delivery, observed, "StaleSource");
                observed = _desktop.ObserveForeground();
                if (observed.Value.Kind == ReturnWindowKind.External && observed.Value.Window == source)
                    return new("SubmittedConfirmed", delivery, observed);
                await _desktop.DelayAsync(TimeSpan.FromMilliseconds(Math.Min(25, remaining)), token).WaitAsync(token);
            }
        }
        catch (OperationCanceledException)
        {
            string reason = cancellationToken.IsCancellationRequested ? "Cancelled" : "ForegroundTimeout";
            return delivery == null ? new(reason, Observed: observed) : new("SubmittedUnconfirmed", delivery, observed, reason);
        }
        catch (Exception)
        {
            return delivery == null ? new("ObservationFailed") : new("SubmittedUnconfirmed", delivery, observed, "ObservationFailedAfterSubmission");
        }
    }
}
