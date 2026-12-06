using System;
using System.IO;
using System.Text.Json;
using KairosCapture;

namespace KairosCapture { internal static class App { internal static void LogCheckReturn(string _) { } } }

internal static class OfflineSettings
{
    public static int Main(string[] args)
    {
        string root = Path.GetFullPath(args[0]);
        Directory.CreateDirectory(root);
        string[] values = { "missing", "null", "\"\"", "\"invalid+key\"", "\"RightCtrl+F8\"" };
        string[] expected = { "LeftAlt+Tab", "", "", "", "RightCtrl+F8" };
        for (int i = 0; i < values.Length; i++) {
            string file = Path.Combine(root, "fake-" + i + ".json");
            string hotkey = values[i] == "missing" ? "" : ",\"CheckReturnHotkey\":" + values[i];
            string raw = "{\"OverlayDiagnosticsEnabled\":true,\"WelcomeShown\":true,\"AccountKey\":\"fake-only\",\"RecentFiles\":[\"fake-path\"]" + hotkey + "}";
            File.WriteAllText(file, raw);
            var loaded = AppSettings.Load(file);
            if (loaded.CheckReturnHotkey != expected[i] || !loaded.OverlayDiagnosticsEnabled || loaded.AccountKey != "fake-only" || loaded.RecentFiles.Length != 1 || File.ReadAllText(file) != raw) throw new Exception("Offline settings case failed " + i);
        }
        Console.WriteLine(JsonSerializer.Serialize(new { status = "pass", cases = values.Length, missingEffectiveValue = "LeftAlt+Tab", diagnosticsPreserved = true, fakeFilesUnchanged = true, evidence = "compiled actual AppSettings.Load and ReturnChord source, not the single-file release" }));
        return 0;
    }
}
