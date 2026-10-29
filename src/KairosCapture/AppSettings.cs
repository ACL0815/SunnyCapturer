using System;
using System.IO;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;
using KairosCapture.Capture;

namespace KairosCapture;

internal sealed class AppSettings
{
    internal static string DirectoryPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "KairosCapture");
    internal static string FilePath => Path.Combine(DirectoryPath, "settings.json");
    internal static string DefaultSaveFolder
    {
        get
        {
            string pictures = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
            if (string.IsNullOrWhiteSpace(pictures)) pictures = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Pictures");
            return Path.Combine(pictures, "Kairos");
        }
    }

    public string Hotkey { get; set; } = "Strg+Alt+A";
    internal ReturnChord CheckReturnChord { get; private set; } = ReturnChord.Default;
    internal string? CheckReturnDiagnostic { get; private set; }
    private JsonElement _checkReturnValue = JsonSerializer.SerializeToElement("LeftAlt+Tab");
    internal string CheckReturnDisplayText => _checkReturnValue.ValueKind == JsonValueKind.String
        ? _checkReturnValue.GetString()! : _checkReturnValue.ValueKind == JsonValueKind.Null ? "" : _checkReturnValue.GetRawText();

    [JsonPropertyName("CheckReturnHotkey")]
    public JsonElement CheckReturnValue
    {
        get => _checkReturnValue;
        set
        {
            if (value.ValueKind is JsonValueKind.String or JsonValueKind.Null)
                CheckReturnHotkey = value.ValueKind == JsonValueKind.String ? value.GetString() : null;
            else
            {
                _checkReturnValue = value.Clone();
                CheckReturnChord = ReturnChord.Disabled;
                CheckReturnDiagnostic = "Gespeichertes Rückkehr-Tastenkürzel ist ungültig. Rückkehr ist deaktiviert.";
            }
        }
    }

    [JsonIgnore]
    [AllowNull]
    public string CheckReturnHotkey
    {
        get => CheckReturnChord.ToString();
        set
        {
            bool valid = ReturnChord.TryParse(value, out ReturnChord chord);
            CheckReturnChord = chord;
            _checkReturnValue = JsonSerializer.SerializeToElement(valid ? chord.ToString() : value);
            CheckReturnDiagnostic = valid ? null : "Gespeichertes Rückkehr-Tastenkürzel ist ungültig. Rückkehr ist deaktiviert.";
        }
    }
    public string SaveFolder { get; set; } = DefaultSaveFolder;
    public bool SaveWithoutDialog { get; set; }
    public bool SaveOnCopy { get; set; }
    public bool AutoCopyOcr { get; set; } = true;
    public bool OverlayDiagnosticsEnabled { get; set; }
    public string Model { get; set; } = "";
    public string AccountKey { get; set; } = "";
    public bool WelcomeShown { get; set; }
    public string[] RecentFiles { get; set; } = Array.Empty<string>();

    internal static AppSettings Load(string? path = null)
    {
        try
        {
            var value = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path ?? FilePath)) ?? new();
            value.Hotkey = HotkeyGesture.TryParse(value.Hotkey, out var gesture) ? gesture.ToString() : "Strg+Alt+A";
            if (string.IsNullOrWhiteSpace(value.SaveFolder) || !Path.IsPathFullyQualified(value.SaveFolder)) value.SaveFolder = DefaultSaveFolder;
            value.Model ??= "";
            value.AccountKey ??= "";
            value.RecentFiles ??= Array.Empty<string>();
            if (value.CheckReturnDiagnostic is { } diagnostic) App.LogCheckReturn(diagnostic);
            return value;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or ArgumentException or NotSupportedException)
        { return new(); }
    }

    internal void Save(string? path = null)
    {
        path ??= FilePath;
        string directory = Path.GetDirectoryName(Path.GetFullPath(path))!;
        Directory.CreateDirectory(directory);
        string temporary = Path.Combine(directory, ".settings-" + Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(temporary, path, true);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }
}
