using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using KairosCapture.Services;
using Forms = System.Windows.Forms;

namespace KairosCapture;

public partial class App : Application
{
    private Forms.NotifyIcon? _tray;
    private Icon? _trayIcon;
    private TrayMenu? _trayMenu;
    private DispatcherTimer? _countdown;
    private int _remaining;
    private string? _balloonFolder;
    private bool _diagnostics;
    private readonly List<Capture.PinWindow> _pins = new();
    internal int PinCount => _pins.Count;
    public bool IsExiting { get; private set; }

    protected override void OnStartup(StartupEventArgs e)
    {
        if (e.Args.Length == 2 && e.Args[0] is "--self-test" or "--self-check" or "--self-test-safe")
            AppDiagnostics.IsolateLogs(e.Args[1]);
        AppRestart.Gate gate = AppRestart.PrepareStartup(e.Args, out string[] startupArgs);
        if (gate is not (AppRestart.Gate.Normal or AppRestart.Gate.Ready))
        {
            IsExiting = true; Shutdown(2); return;
        }
        base.OnStartup(e);
        _diagnostics = startupArgs.Length > 0 && (startupArgs[0] is "--self-test" or "--self-check" or "--self-test-safe" or "--openai-probe" or "--openai-ocr-probe" || startupArgs[0].StartsWith("--render-", StringComparison.Ordinal));
        DispatcherUnhandledException += OnDispatcherException;
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception exception) LogException("Unhandled exception", exception);
        };
        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            LogException("Background task", args.Exception);
            args.SetObserved();
        };
        try
        {
            if (_diagnostics)
            {
                int exit = AppDiagnostics.Run(startupArgs);
                IsExiting = true;
                Shutdown(exit);
                return;
            }
            if (startupArgs.Length > 1 || (startupArgs.Length == 1 && startupArgs[0] is not ("--demo" or "--settings")))
                throw new ArgumentException("Aufruf: KairosCapture [--demo | --self-test <Ordner> | --render-preview <PNG-Datei> | --render-overlay-preview <PNG-Datei>]");
            RefreshAutostartPath();
            var window = new MainWindow();
            MainWindow = window;
            InitializeTray(window);
            window.InitializeHotkey();
            if (startupArgs.Length == 1) window.ShowFromTray();
            if (!window.Settings.WelcomeShown)
            {
                _tray?.ShowBalloonTip(4000, "Kairos Capture ist bereit", "Linksklick nimmt einen Bereich auf. Rechtsklick öffnet Aufnahmen und Einstellungen. Tastenkürzel: " + window.Settings.Hotkey, Forms.ToolTipIcon.Info);
                window.Settings.WelcomeShown = true; window.SaveSettings();
            }
        }
        catch (Exception exception)
        {
            LogException("Startup", exception);
            if (!_diagnostics)
                MessageBox.Show(exception is ArgumentException ? exception.Message :
                    "Kairos Capture konnte nicht gestartet werden. Prüfe, ob die .NET 10 Desktop Runtime für Windows x64 vorhanden ist.",
                    "Kairos Capture", MessageBoxButton.OK, MessageBoxImage.Error);
            IsExiting = true;
            Shutdown(1);
        }
    }

    private static void RefreshAutostartPath()
    {
        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", writable: true);
            // An absent value means autostart is off. Never enable it during a path migration.
            if (key?.GetValue("KairosCapture") is not string current || !IsStableInstall(Environment.ProcessPath)) return;
            string command = "\"" + Environment.ProcessPath + "\"";
            if (!string.Equals(current, command, StringComparison.OrdinalIgnoreCase))
                key.SetValue("KairosCapture", command, Microsoft.Win32.RegistryValueKind.String);
        }
        catch (Exception ex) { LogException("Autostart path update", ex); }
    }

    // Debug builds, git checkouts/worktrees and old versioned folders must not take over autostart.
    internal static bool IsStableInstall(string? processPath)
    {
        if (processPath is null ||
            !string.Equals(Path.GetFileName(processPath), "KairosCapture.exe", StringComparison.OrdinalIgnoreCase)) return false;
        string? folder = Path.GetDirectoryName(processPath);
        if (string.IsNullOrEmpty(folder)) return false;
        string folderName = Path.GetFileName(folder);
        bool isProgramsInstall = string.Equals(folderName, "KairosCapture", StringComparison.OrdinalIgnoreCase) &&
            string.Equals(Path.GetFileName(Path.GetDirectoryName(folder)), "Programs", StringComparison.OrdinalIgnoreCase);
        bool isPublishFolder = string.Equals(folderName, "KairosCapture-win-x64", StringComparison.OrdinalIgnoreCase);
        if (!isProgramsInstall && !isPublishFolder) return false;
        return !PathHasGitRoot(folder);
    }

    private static bool PathHasGitRoot(string folder)
    {
        string? current = folder;
        for (int depth = 0; depth <= 4 && !string.IsNullOrEmpty(current); depth++)
        {
            string gitPath = Path.Combine(current, ".git");
            if (Directory.Exists(gitPath) || File.Exists(gitPath)) return true;
            current = Path.GetDirectoryName(current);
        }
        return false;
    }

    private void InitializeTray(MainWindow window)
    {
        string? executable = Environment.ProcessPath;
        if (executable is not null) _trayIcon = Icon.ExtractAssociatedIcon(executable);
        _trayIcon ??= (Icon)SystemIcons.Application.Clone();
        _trayMenu = new TrayMenu(window, seconds => ToggleCountdown(window, seconds));
        _tray = new Forms.NotifyIcon { Icon = _trayIcon, Text = "Kairos Capture · " + window.Settings.Hotkey, ContextMenuStrip = _trayMenu.Menu, Visible = true };
        _tray.MouseClick += async (_, e) =>
        {
            if (e.Button != Forms.MouseButtons.Left) return;
            if (_countdown?.IsEnabled == true) { CancelCountdown(window); return; }
            await window.CaptureAsync();
        };
        _tray.BalloonTipClicked += (_, _) =>
        {
            if (_balloonFolder != null)
            {
                try { GlassWindow.Open(_balloonFolder); }
                catch (Exception ex) { LogException("Balloon folder", ex); }
            }
            else window.ShowFromTray();
        };
        window.SettingsChanged += () => RefreshTray(window);
        window.CaptureCompleted += (completion, path) =>
        {
            _balloonFolder = path == null ? null : Path.GetDirectoryName(path);
            string text = path != null ? "Gespeichert – klicken öffnet den Ordner." : "Aufnahme in die Zwischenablage kopiert.";
            _tray.ShowBalloonTip(2000, completion == Capture.CaptureCompletion.Copied ? "Kopiert" : "Gespeichert", text, Forms.ToolTipIcon.None);
        };
        window.RestartFailed += message =>
        {
            _balloonFolder = null;
            _tray.ShowBalloonTip(5000, "Neustart fehlgeschlagen", message, Forms.ToolTipIcon.Error);
        };
        Capture.CaptureService.CaptureStateChanged += (_, _) =>
        {
            if (Capture.CaptureService.IsCapturing) CancelCountdown(window);
            RefreshTray(window);
        };
    }

    private void RefreshTray(MainWindow window)
    {
        _trayMenu?.Refresh(Capture.CaptureService.IsCapturing, Capture.CaptureService.LastSession != null);
        if (_tray != null && _countdown?.IsEnabled != true) _tray.Text = "Kairos Capture · " + window.Settings.Hotkey;
    }

    internal void ShowPin(Capture.CaptureSessionResult result, AppSettings settings)
    {
        var pin = new Capture.PinWindow(result.Image!, result.Bounds, result.Region, settings);
        _pins.Add(pin);
        pin.Closed += (_, _) => { _pins.Remove(pin); if (MainWindow is MainWindow main) RefreshTray(main); };
        pin.ImageSaved += path =>
        {
            if (MainWindow is MainWindow main) main.RememberSavedFile(path);
        };
        try { pin.Show(); }
        catch { pin.Close(); _pins.Remove(pin); throw; }
        if (MainWindow is MainWindow window) RefreshTray(window);
    }

    internal void ClosePins()
    {
        foreach (var pin in _pins.ToArray()) pin.Close();
    }

    private void ToggleCountdown(MainWindow window, int seconds)
    {
        if (_countdown?.IsEnabled == true) { CancelCountdown(window); return; }
        if (Capture.CaptureService.IsCapturing) return;
        _remaining = seconds;
        _countdown = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _tray!.Text = $"Kairos · Aufnahme in {_remaining} s · Linksklick bricht ab";
        _countdown.Tick += async (_, _) =>
        {
            if (--_remaining > 0) { _tray.Text = $"Kairos · Aufnahme in {_remaining} s · Linksklick bricht ab"; return; }
            CancelCountdown(window);
            await window.CaptureAsync();
        };
        _countdown.Start();
    }
    private void CancelCountdown(MainWindow window)
    {
        _countdown?.Stop(); _countdown = null;
        if (_tray != null) _tray.Text = "Kairos Capture · " + window.Settings.Hotkey;
    }

    public void ExitApplication()
    {
        if (IsExiting) return;
        IsExiting = true;
        Shutdown();
    }

    private void OnDispatcherException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        LogException("UI action", e.Exception);
        if (_diagnostics)
        {
            IsExiting = true;
            e.Handled = true;
            Shutdown(1);
            return;
        }
        if (MainWindow is MainWindow window)
        {
            window.ShowUnexpectedError();
            e.Handled = true;
        }
    }

    protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        IsExiting = true;
        base.OnSessionEnding(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        IsExiting = true;
        try
        {
            Cleanup(() => { if (!_sessionWrites.IsCompleted || !_telemetryWrites.IsCompleted) DrainOverlaySessions(TimeSpan.FromMilliseconds(250)); });
            Cleanup(ClosePins); Cleanup(() => _countdown?.Stop());
            Cleanup(() => { if (_tray != null) _tray.Visible = false; });
            Cleanup(() => _trayMenu?.Dispose()); Cleanup(() => _tray?.Dispose()); Cleanup(() => _trayIcon?.Dispose());
        }
        finally { base.OnExit(e); }
    }

    internal static void Cleanup(Action action)
    {
        try { action(); }
        catch (Exception ex) { LogException("Shutdown cleanup", ex); }
    }

    internal static void LogException(string action, Exception exception)
        => AppendLog($"{action}: {OpenAiDiagnostics.Describe(exception)}{Environment.NewLine}{new StackTrace(exception, false)}");

    internal static void LogOpenAiDiagnostic(string diagnostic) => AppendLog("OpenAI: " + diagnostic);
    internal static void LogRestartGate(string diagnostic) => AppendLog("Restart startup " + diagnostic);
    internal static void LogCheckReturn(string diagnostic) => AppendLog("Check return " + diagnostic);

    internal static void LogOverlayDiagnostic(string diagnostic)
    {
        if (Current is App { _diagnostics: true }) return;
        AppendLog("Overlay " + diagnostic);
    }

    private static void AppendLog(string diagnostic)
    {
        try
        {
            // Never persist exception messages: provider URLs, tokens and image text can occur in them.
            string directory = DiagnosticLogDirectory;
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, "application.log");
            if (File.Exists(path) && new FileInfo(path).Length > 256 * 1024) File.Move(path, path + ".previous", true);
            File.AppendAllText(path, $"{DateTimeOffset.UtcNow:O} {diagnostic}{Environment.NewLine}");
        }
        catch (Exception) { /* Diagnostics must never stop capture or error recovery. */ }
    }
}
