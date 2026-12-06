namespace KairosCapture
{
    internal static class App
    {
        internal static readonly List<string> Logs = [];
        internal static void LogCheckReturn(string text) => Logs.Add(text);
    }
}

namespace KairosCapture.Capture
{
    internal enum CaptureCompletion { Cancelled, Copied }
    internal sealed record CaptureSessionResult(CaptureCompletion Completion)
    {
        internal bool ReturnToPreviousForeground { get; init; }
    }
}
