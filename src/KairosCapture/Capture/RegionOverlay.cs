using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media.Effects;
using System.Windows.Controls.Primitives;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using KairosCapture.Editor;
using DrawingRectangle = System.Drawing.Rectangle;

namespace KairosCapture.Capture;

/// <summary>One physical desktop raster, one live object editor, and a movable export crop.</summary>
internal sealed partial class RegionOverlay : Window
{
    [Flags]
    internal enum FrameHandle { None = 0, Left = 1, Right = 2, Top = 4, Bottom = 8 }
    private enum FrameGesture { None, New, Move, Resize }
    private enum GestureEnd { None, Released, ReleasedMove, MouseUp, Deactivated, CaptureLost, Escape }
    private enum FrameChromeState { Closed, Raw, Dragging, Empty, Ready }
    private enum OverlayEvent { Created, Activated, Deactivated, ContentRendered, GestureBegan, GestureEnded, GestureCancelled,
        ReleasedMove, CaptureRequested, CaptureGained, CaptureLost, RegionChanged, ToolbarMeasured, PointerUpIdle, SecondPress, CursorReadFailed, Closing, Closed,
        SourceInitialized, Loaded, DpiChanged, PlacementApplied, PlacementFailed, LayoutChanged, VisibilityChanged, ElementSizeChanged,
        Rendered, EditorChanged, ToolChanged, OutputPending, OutputCompleted, OutputFailed, SnapshotRequested, WindowClosed, ToolbarProbed }
    private enum InputSource { None, Overlay, Editor, Control, Other }
    private static int _nextTraceId;
    private readonly int _traceId = Interlocked.Increment(ref _nextTraceId);
    private readonly Action<string> _logState;
    private readonly Queue<string> _trace = new(20);
    private int _traceDropped;
    private bool _traceAnomaly;
    private readonly Func<Point?> _readCursor;
    private readonly Func<MouseButtonState> _readLeftButton;
    private readonly Func<bool> _captureMouse, _hasCapture;
    private readonly Action _releaseCapture;
    private readonly DrawingRectangle _bounds;
    private readonly bool _editing;
    private readonly BitmapSource _screenshot;
    private readonly AppSettings _settings;
    private readonly bool _ocrMode;
    private readonly Func<BitmapSource, Window, AppSettings, string?> _saveImage;
    private readonly Action<BitmapSource> _copyImage;
    private readonly Image _glassImage;
    private readonly Border _chip;
    private readonly List<RadioButton> _toolButtons = new();
    private string? _savedPath;
    private readonly Canvas _scene;
    private readonly FrameChrome _chrome;
    private readonly Border _toolbar;
    private readonly Border _toolbarSurface;
    private readonly TextBlock _label, _error;
    private readonly Button _undo, _redo;
    private ImmutableArray<DrawingRectangle> _monitors;
    private readonly Func<string, LogWriteResult>? _appendTelemetry;
    private readonly DateTimeOffset _sessionStartUtc = DateTimeOffset.UtcNow;
    private readonly long _sessionStartTicks = Stopwatch.GetTimestamp();
    private IntPtr _handle;
    private HwndSource? _hwndSource;
    private string? _closeIntent, _lastOutputError;
    private bool _closed, _rawAccepted, _outputPending, _telemetryQueued;
    private FrameGesture _gesture;
    private FrameHandle _frameHandle;
    private Point _start, _lastPoint;
    private GestureEnd _lastGestureEnd;
    private bool _pointerPromoted;
    private Int32Rect _before;

    internal AnnotationCanvas Editor { get; }
    internal Int32Rect Selection { get; private set; }
    internal Exception? Failure { get; private set; }
    internal CaptureSessionResult Result { get; private set; } = new(CaptureCompletion.Cancelled);
    internal bool IsClosed => _closed;
    internal bool IsFrameGestureActive => _gesture != FrameGesture.None;
    internal bool ToolbarVisible => _toolbar.Visibility == Visibility.Visible;
    internal FrameworkElement PreviewRoot => _scene;
    internal FrameworkElement Toolbar => _toolbar;
    internal Task<LogWriteResult>? TelemetryWrite { get; private set; }
    private FrameChromeState ChromeState => _closed ? FrameChromeState.Closed : !_editing ? FrameChromeState.Raw :
        _gesture != FrameGesture.None ? FrameChromeState.Dragging :
        Selection.Width < 2 || Selection.Height < 2 ? FrameChromeState.Empty : FrameChromeState.Ready;

    internal RegionOverlay(BitmapSource screenshot, DrawingRectangle bounds, bool editing = true,
        AppSettings? settings = null, bool ocrMode = false, AnnotationCanvas? editor = null,
        Func<BitmapSource, Window, AppSettings, string?>? saveImage = null, Action<BitmapSource>? copyImage = null,
        Action<string>? logState = null, Func<Point?>? readCursor = null, Func<MouseButtonState>? readLeftButton = null,
        Func<bool>? captureMouse = null, Func<bool>? hasCapture = null, Action? releaseCapture = null,
        Func<ImmutableArray<string>, LogWriteResult>? appendTraceSnapshot = null, Func<IntPtr, NativeOverlaySnapshot>? readNativeSnapshot = null,
        Func<ModifierKeys>? readDiagnosticModifiers = null, Func<string, LogWriteResult>? appendSessionSummary = null,
        Func<ToolbarScreenProbe.Request, Task<ToolbarScreenProbe.Result>>? runToolbarProbe = null,
        Func<long, ToolbarScreenProbe.Request>? createToolbarReference = null,
        ImmutableArray<DrawingRectangle> monitors = default, Func<string, LogWriteResult>? appendTelemetry = null)
    {
        ArgumentNullException.ThrowIfNull(screenshot);
        CaptureGeometry.ValidateSize(bounds.Width, bounds.Height);
        if (screenshot.PixelWidth != bounds.Width || screenshot.PixelHeight != bounds.Height)
            throw new ArgumentException("Bildraster und Desktopgrenzen müssen übereinstimmen.", nameof(screenshot));
        _bounds = bounds;
        _monitors = monitors;
        _appendTelemetry = appendTelemetry;
        _editing = editing;
        _screenshot = screenshot;
        _settings = settings ?? new();
        _ocrMode = ocrMode;
        _saveImage = saveImage ?? ((image, parent, preferences) => ImageOutput.Save(image, parent, preferences));
        _copyImage = copyImage ?? ImageOutput.Copy;
        _logState = logState ?? App.LogOverlayDiagnostic;
        _readCursor = readCursor ?? ReadPhysicalCursor;
        _readLeftButton = readLeftButton ?? (() => Mouse.LeftButton);
        _captureMouse = captureMouse ?? CaptureMouse;
        _hasCapture = hasCapture ?? (() => IsMouseCaptured);
        _releaseCapture = releaseCapture ?? ReleaseMouseCapture;
        _readDiagnosticModifiers = readDiagnosticModifiers ?? (() => Keyboard.Modifiers);
        Title = "Kairos Capture – auf dem Bildschirm bearbeiten";
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = Top = 0;
        Width = Height = 1;
        Topmost = true;
        ShowInTaskbar = false;
        Background = Brushes.Black;
        Foreground = Brush("#F4F2FA");
        FontFamily = new FontFamily("Segoe UI");
        FontSize = 13;
        FlowDirection = FlowDirection.LeftToRight;
        Cursor = Cursors.Cross;
        // No layout rounding: one scene unit maps to exactly one physical desktop pixel.
        UseLayoutRounding = false;
        _scene = new Canvas { Width = bounds.Width, Height = bounds.Height, Background = Brushes.Black, ClipToBounds = true };
        TextElement.SetForeground(_scene, Foreground);
        TextElement.SetFontFamily(_scene, FontFamily);
        TextElement.SetFontSize(_scene, FontSize);
        var image = new Image { Source = screenshot, Width = bounds.Width, Height = bounds.Height, Stretch = Stretch.Fill, IsHitTestVisible = false };
        _scene.Children.Add(image);
        Editor = editor ?? new AnnotationCanvas(screenshot);
        if (Editor.Parent != null || VisualTreeHelper.GetParent(Editor) != null) throw new InvalidOperationException("Der Editor gehört noch zu einem anderen Fenster.");
        Editor.SetEditingBounds(new Int32Rect(0, 0, bounds.Width, bounds.Height));
        Editor.IsHitTestVisible = false;
        Editor.Clip = new RectangleGeometry(Rect.Empty);
        _scene.Children.Add(Editor);
        _chrome = new FrameChrome(this) { Width = bounds.Width, Height = bounds.Height, IsHitTestVisible = false };
        _scene.Children.Add(_chrome);
        _label = new TextBlock { FontSize = 12, FontWeight = FontWeights.SemiBold };
        _chip = new Border { Style = (Style)FindResource("GlassPanel"), Padding = new Thickness(10, 5, 10, 5),
            Child = _label, IsHitTestVisible = false, Visibility = Visibility.Collapsed };
        _scene.Children.Add(_chip);
        _error = new TextBlock { Margin = new Thickness(8, 4, 8, 2), TextWrapping = TextWrapping.Wrap,
            Foreground = Brush("#FFE0A3"), Visibility = Visibility.Collapsed };
        var stack = new StackPanel();
        var tools = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
        (EditorTool Tool, string Label, string Key)[] choices = {
            (EditorTool.Select, "Auswahl", "V"), (EditorTool.Rectangle, "Rechteck", "R"), (EditorTool.Ellipse, "Ellipse", "E"),
            (EditorTool.Arrow, "Pfeil", "A"), (EditorTool.Pen, "Stift", "P"), (EditorTool.Text, "Text", "T"),
            (EditorTool.Highlight, "Markieren", "H"), (EditorTool.Redact, "Schwärzen", "B") };
        Style toolStyle = (Style)FindResource("GlassToolToggle");
        // The parallel resource writer may still supply the initial ToggleButton/RadioButton placeholder.
        if (toolStyle.BasedOn != null && !toolStyle.BasedOn.TargetType.IsAssignableFrom(toolStyle.TargetType)) toolStyle = toolStyle.BasedOn;
        foreach (var choice in choices)
        {
            var button = new RadioButton { Style = toolStyle,
                Content = GlassWindow.Icon(this, choice.Tool.ToString()), ToolTip = choice.Label + " · " + choice.Key,
                Tag = choice.Tool, GroupName = "OverlayTools", Focusable = false, Width = 34, Height = 34,
                Margin = new Thickness(1), Padding = new Thickness(5) };
            System.Windows.Automation.AutomationProperties.SetName(button, choice.Label);
            button.Click += (_, _) => { if (_closed || _outputPending) return; Editor.Tool = choice.Tool; UpdateTools(); TraceLiveOnly(OverlayEvent.ToolChanged); Editor.Focus(); };
            _toolButtons.Add(button); tools.Children.Add(button);
        }
        AddDivider(tools);
        foreach (string colour in new[] { "#7D4BE3", "#B097E9", "#D3B576", "#FFFFFF", "#EF6461", "#000000" })
        {
            var swatch = new RadioButton { Style = (Style)FindResource("GlassSwatch"), Background = Brush(colour),
                GroupName = "OverlayColours", ToolTip = "Farbe " + colour + " · ausgewähltes Objekt ändern",
                Width = 24, Height = 30, Margin = new Thickness(0, 3, 0, 3), Focusable = false,
                IsChecked = colour == "#B097E9" };
            swatch.Click += (_, _) => { if (!_closed && !_outputPending) Editor.Stroke = Brush(colour); };
            tools.Children.Add(swatch);
        }
        var thicknessPicker = new ComboBox { Width = 58, Height = 32, MinHeight = 32, Margin = new Thickness(5, 2, 2, 2),
            ToolTip = "Strichdicke · ausgewähltes Objekt ändern", SelectedValuePath = "Tag" };
        foreach (double thickness in new[] { 1d, 3, 6, 12, 24 })
        {
            var dot = new System.Windows.Shapes.Ellipse { Width = Math.Min(18, thickness + 2), Height = Math.Min(18, thickness + 2),
                Fill = Foreground, HorizontalAlignment = HorizontalAlignment.Center };
            thicknessPicker.Items.Add(new ComboBoxItem { Content = dot, Tag = thickness, ToolTip = thickness + " px", MinHeight = 26 });
        }
        thicknessPicker.SelectedValue = Editor.Thickness;
        thicknessPicker.SelectionChanged += (_, _) => { if (!_closed && !_outputPending && thicknessPicker.SelectedValue is double value) Editor.Thickness = value; };
        tools.Children.Add(thicknessPicker);
        AddDivider(tools);
        _undo = AddButton(tools, "Undo", "Rückgängig · Strg+Z", Editor.Undo);
        _redo = AddButton(tools, "Redo", "Wiederholen · Strg+Y", Editor.Redo);
        AddButton(tools, "Delete", "Löschen · Entf", Editor.DeleteSelected);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        AddButton(actions, "Ocr", "Text erkennen · O", () => _ = CompleteAsync(CaptureCompletion.Ocr));
        AddDivider(actions);
        AddButton(actions, "Close", "Abbrechen · Esc", () => Cancel("CancelButton"));
        AddButton(actions, "Pin", "Anpinnen · I", () => _ = CompleteAsync(CaptureCompletion.Pinned));
        Button save = AddButton(actions, "Download", "Speichern · Strg+S", () => _ = CompleteAsync(CaptureCompletion.Saved));
        save.Tag = "Save";
        AddButton(actions, "Copy", "Bild kopieren und schließen · Enter / Strg+C", () => _ = CompleteAsync(CaptureCompletion.Copied));
        Button check = AddButton(actions, "Check", "Fertig · Bild kopieren und zur letzten Anwendung zurückkehren", () => _ = CompleteAsync(CaptureCompletion.Copied, returnToPreviousForeground: true));
        check.Style = (Style)FindResource("GlassConfirmButton");
        var toolbarRow = new Grid();
        toolbarRow.ColumnDefinitions.Add(new ColumnDefinition());
        toolbarRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        toolbarRow.Children.Add(tools);
        Grid.SetColumn(actions, 1); toolbarRow.Children.Add(actions);
        stack.Children.Add(toolbarRow); stack.Children.Add(_error);
        var grid = new Grid { ClipToBounds = true };
        _glassImage = new Image { Stretch = Stretch.Fill, IsHitTestVisible = false,
            Effect = new BlurEffect { Radius = 18, RenderingBias = RenderingBias.Performance } };
        // The backdrop must never contribute its source size to the toolbar's automatic height.
        var backdrop = new Canvas { IsHitTestVisible = false };
        backdrop.Children.Add(_glassImage);
        grid.Children.Add(backdrop);
        _toolbarSurface = new Border { Style = (Style)FindResource("GlassPanel"), Child = stack, Padding = new Thickness(8) };
        grid.Children.Add(_toolbarSurface);
        _toolbar = new Border { Child = grid, CornerRadius = new CornerRadius(24),
            Width = Math.Min(1020, Math.Max(1, bounds.Width - 24)), MaxHeight = Math.Max(1, bounds.Height - 16),
            Visibility = Visibility.Collapsed };
        _scene.Children.Add(_toolbar);
        _toolbar.SizeChanged += (_, _) => TraceState(OverlayEvent.ToolbarMeasured);
        RenderOptions.SetBitmapScalingMode(_scene, BitmapScalingMode.NearestNeighbor);
        Content = new Viewbox { Stretch = Stretch.Fill, Child = _scene };
        Editor.Changed += OnEditorChanged;
        UpdateTools();
        InitializeDiagnostics(appendTraceSnapshot, readNativeSnapshot);
        InitializeToolbarDiagnostics(appendSessionSummary, runToolbarProbe, createToolbarReference);
        TraceState(OverlayEvent.Created);
    }

    private void OnEditorChanged(object? sender, EventArgs e)
    {
        UpdateTools();
        TraceLiveOnly(OverlayEvent.EditorChanged, onlyIfChanged: true);
    }

    private static SolidColorBrush Brush(string colour) => new((Color)ColorConverter.ConvertFromString(colour));

    private void AddDivider(Panel panel) => panel.Children.Add(new Border { Width = 1, Height = 22,
        Background = (Brush)FindResource("GlassStroke"), Margin = new Thickness(7, 7, 7, 7) });

    private Button AddButton(Panel panel, string glyph, string tooltip, Action click)
    {
        var button = new Button { Style = (Style)FindResource("GlassIconButton"), Content = GlassWindow.Icon(this, glyph),
            ToolTip = tooltip, Tag = glyph, Margin = new Thickness(1), Width = 34, Height = 34,
            Padding = new Thickness(5), Focusable = false };
        System.Windows.Automation.AutomationProperties.SetName(button, tooltip);
        button.Click += (_, _) => { if (!_closed && !_outputPending) click(); };
        panel.Children.Add(button);
        return button;
    }

    private void UpdateTools()
    {
        if (_undo != null) _undo.IsEnabled = Editor.CanUndo;
        if (_redo != null) _redo.IsEnabled = Editor.CanRedo;
        foreach (var button in _toolButtons) button.IsChecked = Equals(button.Tag, Editor.Tool);
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        _handle = new WindowInteropHelper(this).Handle;
        _hwndSource = HwndSource.FromHwnd(_handle);
        if (_hwndSource?.CompositionTarget is { } target) target.RenderMode = RenderMode.SoftwareOnly;
        _hwndSource?.AddHook(WindowMessage);
        IntPtr limits = Marshal.AllocHGlobal(Marshal.SizeOf<MinMaxInfo>());
        try
        {
            Marshal.StructureToPtr(new MinMaxInfo(), limits, false);
            SendMessage(_handle, 0x0024, IntPtr.Zero, limits);
        }
        finally { Marshal.FreeHGlobal(limits); }
        if (_monitors.IsDefaultOrEmpty && _handle != IntPtr.Zero)
        {
            _monitors = CaptureService.QueryMonitorBounds();
            if (ChromeState == FrameChromeState.Ready) PositionToolbar();
        }
        TraceLiveOnly(OverlayEvent.SourceInitialized);
        PlaceOverDesktop();
    }

    private IntPtr WindowMessage(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message == 0x0024) // WM_GETMINMAXINFO, in physical pixels.
        {
            MinMaxInfo limits = Marshal.PtrToStructure<MinMaxInfo>(lParam);
            limits.MaxTrackSize = limits.MaxSize = new NativePoint { X = 32768, Y = 32768 };
            limits.MinTrackSize = new NativePoint { X = 1, Y = 1 };
            Marshal.StructureToPtr(limits, lParam, false);
            // Keep unhandled so Window's own hook receives and caches these updated limits.
        }
        return IntPtr.Zero;
    }

    protected override void OnContentRendered(EventArgs e)
    {
        base.OnContentRendered(e);
        PlaceOverDesktop();
        bool activated = Activate();
        Focus();
        TraceState(OverlayEvent.ContentRendered, data: Convert.ToInt32(activated));
    }

    protected override void OnActivated(EventArgs e)
    {
        base.OnActivated(e);
        TraceState(OverlayEvent.Activated);
    }

    protected override void OnDeactivated(EventArgs e)
    {
        base.OnDeactivated(e);
        TraceState(OverlayEvent.Deactivated);
        FinishFrameGesture(GestureEnd.Deactivated);
    }

    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);
        ObserveDpiChange(oldDpi, newDpi);
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
        {
            if (_closed) return;
            PlaceOverDesktop();
            if (ChromeState == FrameChromeState.Ready) PositionToolbar();
        }));
    }

    private void PlaceOverDesktop()
    {
        if (_handle == IntPtr.Zero || _closed) return;
        AdvanceDiagnosticRevision();
        uint flags = IsVisible ? 0x0040u : 0x0010u;
        if (!SetWindowPos(_handle, new IntPtr(-1), _bounds.X, _bounds.Y, _bounds.Width, _bounds.Height, flags))
        {
            Failure = new Win32Exception(Marshal.GetLastWin32Error(), "Das Overlay konnte nicht über dem Desktop platziert werden.");
            TraceLiveOnly(OverlayEvent.PlacementFailed, data: ((Win32Exception)Failure).NativeErrorCode);
            Cancel("PlacementFailed");
            return;
        }
        var origin = new NativePoint();
        if (!GetClientRect(_handle, out NativeRect client) || !ClientToScreen(_handle, ref origin))
            Failure = new Win32Exception(Marshal.GetLastWin32Error(), "Die physischen Fenstergrenzen konnten nicht geprüft werden.");
        else if (origin.X != _bounds.X || origin.Y != _bounds.Y || client.Right - client.Left != _bounds.Width || client.Bottom - client.Top != _bounds.Height)
        {
            // A synchronous WM_DPICHANGED during the first SetWindowPos can shift or rescale the window.
            if (!SetWindowPos(_handle, new IntPtr(-1), _bounds.X, _bounds.Y, _bounds.Width, _bounds.Height, flags))
                Failure = new Win32Exception(Marshal.GetLastWin32Error(), "Das Overlay konnte nicht über dem Desktop platziert werden.");
            else
            {
                origin = new NativePoint();
                if (!GetClientRect(_handle, out client) || !ClientToScreen(_handle, ref origin))
                    Failure = new Win32Exception(Marshal.GetLastWin32Error(), "Die physischen Fenstergrenzen konnten nicht geprüft werden.");
                else if (origin.X != _bounds.X || origin.Y != _bounds.Y || client.Right - client.Left != _bounds.Width || client.Bottom - client.Top != _bounds.Height)
                    Failure = new InvalidOperationException("Das Overlay deckt das Desktopraster nicht pixelgenau ab.");
            }
        }
        TraceLiveOnly(Failure == null ? OverlayEvent.PlacementApplied : OverlayEvent.PlacementFailed,
            data: Failure is Win32Exception nativeFailure ? nativeFailure.NativeErrorCode : Failure?.HResult ?? 0);
        if (Failure != null) Cancel("PlacementFailed");
    }

    // An ancestry guard also works before a presentation source exists (offscreen route checks).
    internal bool IsControlSource(DependencyObject? source)
    {
        for (DependencyObject? node = source; node != null; node = ParentOf(node))
            if (node == _toolbar || node is TextBox) return true;
        return false;
    }

    private static DependencyObject? ParentOf(DependencyObject node) => node is Visual || node is System.Windows.Media.Media3D.Visual3D
        ? VisualTreeHelper.GetParent(node) : LogicalTreeHelper.GetParent(node);

    protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseLeftButtonDown(e);
        if (_closed || _outputPending) { e.Handled = true; return; }
        if (IsControlSource(e.OriginalSource as DependencyObject)) return;
        if (!ReadCursor(out Point point)) return;
        _pointerPromoted = e.StylusDevice != null;
        if (!HandlePointerDown(point, e.ClickCount, Keyboard.IsKeyDown(Key.Space))) return;
        e.Handled = true;
        if (_gesture == FrameGesture.None) return;
        Focus();
        bool captured = _captureMouse();
        TraceState(OverlayEvent.CaptureRequested, data: Convert.ToInt32(captured));
        if (!captured) Cancel("MouseCaptureFailed");
    }

    protected override void OnPreviewMouseMove(MouseEventArgs e)
    {
        base.OnPreviewMouseMove(e);
        if (_closed) return;
        if (_gesture != FrameGesture.None)
        {
            if (ReadCursor(out Point point)) HandlePointerMove(point, _readLeftButton());
            e.Handled = true;
        }
        else if (!IsControlSource(e.OriginalSource as DependencyObject) && ReadCursor(out Point point))
        {
            FrameHandle handle = HitFrame(point);
            Cursor = handle switch {
                FrameHandle.Left or FrameHandle.Right => Cursors.SizeWE,
                FrameHandle.Top or FrameHandle.Bottom => Cursors.SizeNS,
                FrameHandle.Left | FrameHandle.Top or FrameHandle.Right | FrameHandle.Bottom => Cursors.SizeNWSE,
                FrameHandle.Right | FrameHandle.Top or FrameHandle.Left | FrameHandle.Bottom => Cursors.SizeNESW,
                _ => Selection.IsEmpty ? Cursors.Cross : null };
        }
    }

    protected override void OnPreviewMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseLeftButtonUp(e);
        if (_gesture == FrameGesture.None) { TraceState(OverlayEvent.PointerUpIdle, e.OriginalSource as DependencyObject); return; }
        if (ReadCursor(out Point point, useLastPoint: true)) FinishFrameGesture(GestureEnd.MouseUp, point);
        e.Handled = true;
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);
        TraceState(OverlayEvent.CaptureLost, e.OriginalSource as DependencyObject);
        if (e.OriginalSource == this) FinishFrameGesture(GestureEnd.CaptureLost);
    }

    protected override void OnGotMouseCapture(MouseEventArgs e)
    {
        base.OnGotMouseCapture(e);
        TraceState(OverlayEvent.CaptureGained, e.OriginalSource as DependencyObject);
    }

    protected override void OnPreviewMouseRightButtonDown(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseRightButtonDown(e);
        e.Handled = true;
        if (!_outputPending) Cancel("RightClick");
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        if (RouteDiagnosticKey(e.Key, _readDiagnosticModifiers()))
        {
            e.Handled = true;
            return;
        }
        // The inline text box owns Space, Ctrl+C, Delete and local undo, including Esc to discard text.
        if (IsControlSource(e.OriginalSource as DependencyObject) && Editor.IsEditingText) return;
        if (Editor.IsEditingText) return;
        e.Handled = HandleSessionKey(e.Key, Keyboard.Modifiers);
    }

    internal bool HandleSessionKey(Key key, ModifierKeys modifiers = ModifierKeys.None)
    {
        if (_closed || _outputPending) return true;
        if (Editor.IsEditingText) return false;
        if (key == Key.Escape)
        {
            if (!_editing) Cancel("Escape");
            else if (_gesture != FrameGesture.None) FinishFrameGesture(GestureEnd.Escape);
            else if (!Editor.HandleKey(Key.Escape)) Cancel("Escape");
            return true;
        }
        if (Selection.IsEmpty) return false;
        if ((key == Key.C && modifiers == ModifierKeys.Control) || (key == Key.Enter && modifiers == ModifierKeys.None))
        { _ = CompleteAsync(CaptureCompletion.Copied); return true; }
        if (key == Key.S && modifiers == ModifierKeys.Control) { _ = CompleteAsync(CaptureCompletion.Saved); return true; }
        if (Editor.HandleKey(key, modifiers)) return true;
        if (key == Key.O && modifiers == ModifierKeys.None) { _ = CompleteAsync(CaptureCompletion.Ocr); return true; }
        // P belongs to Stift; I (pInnen) is the free pin shortcut.
        if (key == Key.I && modifiers == ModifierKeys.None) { _ = CompleteAsync(CaptureCompletion.Pinned); return true; }
        if (modifiers == ModifierKeys.None)
        {
            EditorTool? tool = key switch { Key.V => EditorTool.Select, Key.R => EditorTool.Rectangle, Key.E => EditorTool.Ellipse,
                Key.A => EditorTool.Arrow, Key.P => EditorTool.Pen, Key.T => EditorTool.Text, Key.H => EditorTool.Highlight, Key.B => EditorTool.Redact, _ => null };
            if (tool != null) { Editor.Tool = tool.Value; UpdateTools(); TraceLiveOnly(OverlayEvent.ToolChanged); return true; }
        }
        return false;
    }

    internal bool HandlePointerDown(Point point, int clickCount = 1, bool move = false)
    {
        if (_closed || _outputPending) return true;
        if (_gesture != FrameGesture.None) TraceState(OverlayEvent.SecondPress);
        // Only a double-click on plain selection content finishes; handles, Space-move and empty space keep their single-click gestures.
        if (clickCount >= 2 && !move && _editing && Selection.Width >= 2 && Selection.Height >= 2 &&
            new Rect(Selection.X, Selection.Y, Selection.Width, Selection.Height).Contains(point) &&
            HitFrame(Clamp(point)) == FrameHandle.None && !Editor.HasAnnotationAt(point))
        {
            _ = CompleteAsync(CaptureCompletion.Copied);
            return true;
        }
        return BeginFrameGesture(point, move);
    }

    internal bool BeginFrameGesture(Point point, bool move = false)
    {
        if (_closed || _outputPending || _gesture != FrameGesture.None) return false;
        _before = Selection;
        _start = Clamp(point);
        _frameHandle = HitFrame(_start);
        if (Selection.IsEmpty) _gesture = FrameGesture.New;
        else if (move && _editing) _gesture = FrameGesture.Move;
        else if (_frameHandle != FrameHandle.None && _editing && !Editor.HasAnnotationAt(_start)) _gesture = FrameGesture.Resize;
        else if (_editing && Editor.Tool == EditorTool.Select &&
            new Rect(Selection.X, Selection.Y, Selection.Width, Selection.Height).Contains(_start) && !Editor.HasAnnotationAt(_start))
            _gesture = FrameGesture.Move;
        else return false;
        _lastPoint = _start;
        _lastGestureEnd = GestureEnd.None;
        Editor.EndGesture();
        Editor.CommitText();
        RefreshRegion(OverlayEvent.GestureBegan);
        return true;
    }

    internal void UpdateFrameGesture(Point point)
    {
        if (_gesture == FrameGesture.None) return;
        point = _lastPoint = Clamp(point);
        int dx = (int)Math.Round(point.X - _start.X), dy = (int)Math.Round(point.Y - _start.Y);
        if (_gesture == FrameGesture.New)
        {
            int x = (int)_start.X, y = (int)_start.Y, endX = (int)point.X, endY = (int)point.Y;
            SetRegion(new Int32Rect(Math.Min(x, endX), Math.Min(y, endY), Math.Abs(endX - x), Math.Abs(endY - y)));
        }
        else if (_gesture == FrameGesture.Move)
            SetRegion(new Int32Rect(Math.Clamp(_before.X + dx, 0, _bounds.Width - _before.Width),
                Math.Clamp(_before.Y + dy, 0, _bounds.Height - _before.Height), _before.Width, _before.Height));
        else
        {
            int l = _before.X, r = l + _before.Width, t = _before.Y, b = t + _before.Height;
            if (_frameHandle.HasFlag(FrameHandle.Left)) l = Math.Clamp(l + dx, 0, r - 2);
            if (_frameHandle.HasFlag(FrameHandle.Right)) r = Math.Clamp(r + dx, l + 2, _bounds.Width);
            if (_frameHandle.HasFlag(FrameHandle.Top)) t = Math.Clamp(t + dy, 0, b - 2);
            if (_frameHandle.HasFlag(FrameHandle.Bottom)) b = Math.Clamp(b + dy, t + 2, _bounds.Height);
            SetRegion(new Int32Rect(l, t, r - l, b - t));
        }
    }

    internal void HandlePointerMove(Point point, MouseButtonState leftButton)
    {
        if (leftButton == MouseButtonState.Pressed) UpdateFrameGesture(point);
        else FinishFrameGesture(GestureEnd.ReleasedMove, point);
    }

    internal void EndFrameGesture(bool cancel = false) =>
        FinishFrameGesture(cancel ? GestureEnd.Escape : GestureEnd.Released);

    private void FinishFrameGesture(GestureEnd reason, Point? position = null)
    {
        if (_gesture == FrameGesture.None) return;
        bool cancel = reason == GestureEnd.Escape;
        if (reason is GestureEnd.Deactivated or GestureEnd.CaptureLost)
        {
            bool pressed = _readLeftButton() == MouseButtonState.Pressed;
            if (pressed && _hasCapture()) return;
            cancel = pressed;
            if (!cancel && position == null)
            {
                ReadCursor(out Point current, useLastPoint: true);
                position = current;
            }
        }
        _traceAnomaly |= reason is GestureEnd.Deactivated or GestureEnd.CaptureLost or GestureEnd.ReleasedMove;
        if (!cancel && position is Point point) UpdateFrameGesture(point);
        _lastGestureEnd = reason;
        if (_liveTrace != null) _gestureEndObservedTicks = Stopwatch.GetTimestamp();
        if (reason == GestureEnd.ReleasedMove) TraceState(OverlayEvent.ReleasedMove);
        _gesture = FrameGesture.None;
        if (cancel) Selection = _before;
        if (Selection.Width < 2 || Selection.Height < 2) Selection = Int32Rect.Empty;
        RefreshRegion(cancel ? OverlayEvent.GestureCancelled : OverlayEvent.GestureEnded);
        // ReleaseMouseCapture synchronously raises capture loss and can synthesize a move.
        if (_hasCapture()) _releaseCapture();
        if (!_editing && !cancel && !Selection.IsEmpty)
        {
            _rawAccepted = true;
            ObserveCloseIntent("RawAccepted");
            Close();
            return;
        }
        if (_ocrMode && !cancel && !Selection.IsEmpty) _ = CompleteAsync(CaptureCompletion.Ocr);
    }

    private Point Clamp(Point point) => new(Math.Round(Math.Clamp(point.X, 0, _bounds.Width)), Math.Round(Math.Clamp(point.Y, 0, _bounds.Height)));

    internal void SetRegion(Int32Rect region)
    {
        if (_closed || _outputPending) return;
        if (region.X < 0 || region.Y < 0 || region.Width < 0 || region.Height < 0 ||
            (long)region.X + region.Width > _bounds.Width || (long)region.Y + region.Height > _bounds.Height)
            throw new ArgumentOutOfRangeException(nameof(region));
        Selection = region;
        RefreshRegion();
    }

    private void RefreshRegion(OverlayEvent reason = OverlayEvent.RegionChanged)
    {
        long diagnosticRevision = _visualRevision;
        ObserveRegionDiagnosticChange();
        Visibility toolbarBefore = _toolbar.Visibility, chipBefore = _chip.Visibility;
        bool ready = Selection.Width >= 2 && Selection.Height >= 2;
        Editor.Clip = new RectangleGeometry(ready ? new Rect(Selection.X, Selection.Y, Selection.Width, Selection.Height) : Rect.Empty);
        Editor.IsHitTestVisible = ChromeState == FrameChromeState.Ready;
        _toolbar.Visibility = ChromeState == FrameChromeState.Ready ? Visibility.Visible : Visibility.Collapsed;
        _label.Text = $"{Selection.Width} × {Selection.Height}";
        _chip.Visibility = ChromeState == FrameChromeState.Ready ? Visibility.Visible : Visibility.Collapsed;
        PositionToolbar();
        _chrome.InvalidateVisual();
        if (toolbarBefore != _toolbar.Visibility || chipBefore != _chip.Visibility || reason != OverlayEvent.RegionChanged ||
            (_liveTrace != null && diagnosticRevision != _visualRevision))
            TraceState(reason);
    }

    internal Rect ToolbarBounds { get; private set; }

    private Rect ResolveMonitorSceneRect(int anchorX, int anchorY)
    {
        var sceneDesktop = new DrawingRectangle(0, 0, _bounds.Width, _bounds.Height);
        if (_monitors.IsDefaultOrEmpty) return new Rect(0, 0, _bounds.Width, _bounds.Height);
        var candidates = new List<DrawingRectangle>(_monitors.Length);
        foreach (DrawingRectangle m in _monitors)
        {
            var local = DrawingRectangle.Intersect(new DrawingRectangle(m.X - _bounds.X, m.Y - _bounds.Y, m.Width, m.Height), sceneDesktop);
            if (local.Width > 0 && local.Height > 0) candidates.Add(local);
        }
        if (candidates.Count == 0) return new Rect(0, 0, _bounds.Width, _bounds.Height);
        foreach (DrawingRectangle r in candidates)
            if (anchorX >= r.Left && anchorX < r.Right && anchorY >= r.Top && anchorY < r.Bottom)
                return new Rect(r.X, r.Y, r.Width, r.Height);
        if (!Selection.IsEmpty)
        {
            var sel = new DrawingRectangle(Selection.X, Selection.Y, Selection.Width, Selection.Height);
            long bestArea = 0;
            DrawingRectangle bestOverlap = default;
            foreach (DrawingRectangle r in candidates)
            {
                var inter = DrawingRectangle.Intersect(r, sel);
                long area = (long)inter.Width * inter.Height;
                if (area > bestArea) { bestArea = area; bestOverlap = r; }
            }
            if (bestArea > 0) return new Rect(bestOverlap.X, bestOverlap.Y, bestOverlap.Width, bestOverlap.Height);
        }
        DrawingRectangle nearest = candidates[0];
        long bestDist = long.MaxValue;
        foreach (DrawingRectangle r in candidates)
        {
            long cx = Math.Clamp(anchorX, r.Left, r.Right - 1);
            long cy = Math.Clamp(anchorY, r.Top, r.Bottom - 1);
            long dx = anchorX - cx, dy = anchorY - cy;
            long dist = dx * dx + dy * dy;
            if (dist < bestDist) { bestDist = dist; nearest = r; }
        }
        return new Rect(nearest.X, nearest.Y, nearest.Width, nearest.Height);
    }

    private void PositionToolbar()
    {
        if (_toolbar.Visibility != Visibility.Visible) return;
        Rect toolbarMonitor = ResolveMonitorSceneRect(Selection.X + Math.Max(0, Selection.Width - 1), Selection.Y + Math.Max(0, Selection.Height - 1));
        _toolbar.Width = Math.Min(1020, Math.Max(1, toolbarMonitor.Width - 24));
        _toolbar.MaxHeight = Math.Max(1, toolbarMonitor.Height - 16);
        _toolbar.Measure(new Size(_toolbar.Width, _toolbar.MaxHeight));
        Size size = _toolbar.DesiredSize;
        _glassImage.Width = size.Width;
        _glassImage.Height = size.Height;
        double x = Math.Clamp((double)Selection.X + Selection.Width - size.Width,
            toolbarMonitor.Left, Math.Max(toolbarMonitor.Left, toolbarMonitor.Right - size.Width));
        double y = Selection.Y + Selection.Height + 12;
        if (y + size.Height > toolbarMonitor.Bottom) y = Selection.Y - size.Height - 12;
        y = Math.Clamp(y, toolbarMonitor.Top, Math.Max(toolbarMonitor.Top, toolbarMonitor.Bottom - size.Height));
        Canvas.SetLeft(_toolbar, x);
        Canvas.SetTop(_toolbar, y);
        ToolbarBounds = new Rect(x, y, size.Width, size.Height);
        _toolbar.Child.Clip = new RectangleGeometry(new Rect(0, 0, size.Width, size.Height), 24, 24);
        int left = (int)x, top = (int)y;
        int width = Math.Min((int)Math.Ceiling(size.Width), _bounds.Width - left);
        int height = Math.Min((int)Math.Ceiling(size.Height), _bounds.Height - top);
        if (width > 0 && height > 0)
        {
            var crop = new CroppedBitmap(_screenshot, new Int32Rect(left, top, width, height)); crop.Freeze();
            _glassImage.Source = crop;
        }
        Rect chipMonitor = ResolveMonitorSceneRect(Selection.X, Selection.Y);
        _chip.Measure(new Size(chipMonitor.Width, chipMonitor.Height));
        Canvas.SetLeft(_chip, Math.Clamp(Selection.X + 10, chipMonitor.Left, Math.Max(chipMonitor.Left, chipMonitor.Right - _chip.DesiredSize.Width)));
        Canvas.SetTop(_chip, Math.Clamp(Selection.Y - _chip.DesiredSize.Height - 10, chipMonitor.Top, Math.Max(chipMonitor.Top, chipMonitor.Bottom - _chip.DesiredSize.Height)));
        ObserveCalculatedChrome();
    }

    internal (FrameHandle Handle, Point Center)[] FrameHandles()
    {
        double l = Selection.X, t = Selection.Y, r = l + Selection.Width, b = t + Selection.Height;
        return new[] { (FrameHandle.Left | FrameHandle.Top, new Point(l,t)), (FrameHandle.Right | FrameHandle.Top,new Point(r,t)),
            (FrameHandle.Right | FrameHandle.Bottom,new Point(r,b)), (FrameHandle.Left | FrameHandle.Bottom,new Point(l,b)),
            (FrameHandle.Left,new Point(l,(t+b)/2)), (FrameHandle.Right,new Point(r,(t+b)/2)),
            (FrameHandle.Top,new Point((l+r)/2,t)), (FrameHandle.Bottom,new Point((l+r)/2,b)) };
    }

    private FrameHandle HitFrame(Point point)
    {
        if (Selection.IsEmpty) return FrameHandle.None;
        FrameHandle result = FrameHandle.None;
        double best = double.MaxValue;
        foreach (var handle in FrameHandles())
        {
            Vector d = point - handle.Center;
            if (Math.Abs(d.X) <= 7 && Math.Abs(d.Y) <= 7 && d.LengthSquared < best)
            { best = d.LengthSquared; result = handle.Handle; }
        }
        return result;
    }

    internal Task<bool> CompleteAsync(CaptureCompletion completion, bool returnToPreviousForeground = false)
    {
        if (completion == CaptureCompletion.Copied)
            return Task.FromResult(ExecuteOutput(completion, image =>
            {
                // SaveOnCopy remains a direct file drop, independent of the explicit Save preference.
                if (_settings.SaveOnCopy)
                {
                    _savedPath = ImageOutput.SaveDirect(image, _settings.SaveFolder, DateTime.Now);
                }
                _copyImage(image); return true;
            }, returnToPreviousForeground));
        if (completion == CaptureCompletion.Saved)
            return Task.FromResult(ExecuteOutput(completion, image => (_savedPath = _saveImage(image, this, _settings)) != null));
        return Task.FromResult(completion is CaptureCompletion.Ocr or CaptureCompletion.Pinned && ExecuteOutput(completion, _ => true));
    }

    internal bool ExecuteOutput(CaptureCompletion completion, Func<BitmapSource, bool> write, bool returnToPreviousForeground = false)
    {
        if (_closed || _outputPending || Selection.IsEmpty || completion == CaptureCompletion.Cancelled) return false;
        _outputPending = true;
        TraceLiveOnly(OverlayEvent.OutputPending, data: (int)completion);
        try
        {
            Editor.EndGesture(); Editor.CommitText();
            if (Editor.IsMouseCaptured) Editor.ReleaseMouseCapture();
            BitmapSource image = Editor.Flatten(Selection);
            if (!write(image)) return false;
            _scene.Children.Remove(Editor);
            Editor.Clip = null;
            Result = new CaptureSessionResult(completion, Editor, Selection)
                { Screenshot = _screenshot, Bounds = _bounds, Image = completion is CaptureCompletion.Ocr or CaptureCompletion.Pinned ? image : null,
                    SavedPath = _savedPath, ReturnToPreviousForeground = returnToPreviousForeground };
            TraceLiveOnly(OverlayEvent.OutputCompleted, data: (int)completion);
            ObserveCloseIntent("OutputCompleted");
            Close();
            return true;
        }
        catch (Exception exception) { ShowOutputError(exception); return false; }
        finally { _outputPending = false; TraceLiveOnly(OverlayEvent.OutputPending); }
    }

    private void ShowOutputError(Exception exception)
    {
        if (_closed) return;
        _lastOutputError = DescribeTelemetryError(exception);
        _error.Text = "Ausgabe fehlgeschlagen: " + exception.Message;
        _error.Visibility = Visibility.Visible;
        PositionToolbar();
        TraceLiveOnly(OverlayEvent.OutputFailed, data: exception.HResult);
    }

    internal void Cancel() => Cancel("ProgrammaticCancel");

    internal void Cancel(string intent)
    {
        if (_closed) return;
        Result = new CaptureSessionResult(CaptureCompletion.Cancelled);
        ObserveCloseIntent(intent);
        Close();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        if (!e.Cancel) { ObserveCloseIntent("WindowClose"); PrepareClose(); }
    }

    private void PrepareClose()
    {
        if (_closed) return;
        CapturePreCloseTelemetry();
        _traceAnomaly |= _gesture != FrameGesture.None ||
            (ChromeState == FrameChromeState.Ready && (!ToolbarVisible || _chip.Visibility != Visibility.Visible));
        TraceState(OverlayEvent.Closing);
        CloseToolbarDiagnostics();
        AdvanceDiagnosticRevision();
        _closed = true;
        _toolbar.Visibility = _chip.Visibility = Visibility.Collapsed;
        Editor.IsHitTestVisible = false;
        _chrome.InvalidateVisual();
        TraceState(OverlayEvent.Closed);
        // Window destruction can release capture before OnClosed arrives.
        _gesture = FrameGesture.None;
        if (!_rawAccepted && Result.Completion == CaptureCompletion.Cancelled) Selection = Int32Rect.Empty;
    }

    protected override void OnClosed(EventArgs e)
    {
        PrepareClose();
        Editor.Changed -= OnEditorChanged;
        Editor.EndGesture(); Editor.CommitText();
        if (Editor.IsMouseCaptured) Editor.ReleaseMouseCapture();
        _scene.Children.Remove(Editor);
        Editor.Clip = null;
        if (_hasCapture()) _releaseCapture();
        _hwndSource?.RemoveHook(WindowMessage);
        if (_handle != IntPtr.Zero) _glassImage.Source = null;
        if (_liveTrace == null && _traceAnomaly) _logState(string.Join(Environment.NewLine, _trace));
        _trace.Clear();
        base.OnClosed(e);
        TraceLiveOnly(OverlayEvent.WindowClosed);
        QueueToolbarSummary();
        QueueSessionTelemetry();
        DetachDiagnostics();
    }

    private void TraceState(OverlayEvent reason, DependencyObject? source = null, int data = 0)
    {
        if (_liveTrace != null) { TraceLiveOnly(reason, source, data); return; }
        if (_closed && reason != OverlayEvent.Closed) return;
        _traceAnomaly |= reason is OverlayEvent.CursorReadFailed or OverlayEvent.SecondPress ||
            (reason == OverlayEvent.CaptureRequested && data == 0);
        if (_trace.Count == 20) { _trace.Dequeue(); _traceDropped++; }
        InputSource origin = source == null ? InputSource.None : source == this ? InputSource.Overlay :
            source == Editor ? InputSource.Editor : IsControlSource(source) ? InputSource.Control : InputSource.Other;
        _trace.Enqueue(string.Create(CultureInfo.InvariantCulture,
            $"id={_traceId} event={reason} source={origin} gesture={_gesture} selection={Selection.X},{Selection.Y},{Selection.Width},{Selection.Height} " +
            $"toolbar={_toolbar.Visibility} chip={_chip.Visibility} chrome={ChromeState} handles={(ChromeState == FrameChromeState.Ready ? 8 : 0)} " +
            $"end={_lastGestureEnd} point={_lastPoint.X},{_lastPoint.Y} promoted={Convert.ToInt32(_pointerPromoted)} " +
            $"bounds={ToolbarBounds.X},{ToolbarBounds.Y},{ToolbarBounds.Width},{ToolbarBounds.Height} " +
            $"chipBounds={Canvas.GetLeft(_chip)},{Canvas.GetTop(_chip)},{_chip.ActualWidth},{_chip.ActualHeight} " +
            $"actual={_toolbar.ActualWidth},{_toolbar.ActualHeight} active={Convert.ToInt32(IsActive)} capture={Convert.ToInt32(_hasCapture())} " +
            $"editorGesture={Convert.ToInt32(Editor.HasActiveGesture)} editing={Convert.ToInt32(_editing)} ocr={Convert.ToInt32(_ocrMode)} dropped={_traceDropped} data={data}"));
    }

    private bool ReadCursor(out Point cursor, bool useLastPoint = false)
    {
        if (_readCursor() is not Point point)
        {
            int error = Marshal.GetLastWin32Error();
            TraceState(OverlayEvent.CursorReadFailed, data: error);
            cursor = _lastPoint;
            if (useLastPoint) return true;
            Failure = new Win32Exception(error, "Die Zeigerposition konnte nicht gelesen werden.");
            Cancel("CursorReadFailed");
            return false;
        }
        cursor = point;
        return true;
    }

    private Point? ReadPhysicalCursor() => GetPhysicalCursorPos(out NativePoint point)
        ? new Point((long)point.X - _bounds.X, (long)point.Y - _bounds.Y) : null;

    [StructLayout(LayoutKind.Sequential)] private struct NativePoint { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] private struct NativeRect { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] private struct MinMaxInfo
    { public NativePoint Reserved, MaxSize, MaxPosition, MinTrackSize, MaxTrackSize; }
    [DllImport("user32.dll", SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(IntPtr window, IntPtr insertAfter, int x, int y, int width, int height, uint flags);
    [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll", SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetPhysicalCursorPos(out NativePoint point);
    [DllImport("user32.dll", SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ClientToScreen(IntPtr window, ref NativePoint point);
    [DllImport("user32.dll", SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetClientRect(IntPtr window, out NativeRect rectangle);

    private sealed class FrameChrome(RegionOverlay overlay) : FrameworkElement
    {
        protected override void OnRender(DrawingContext dc)
        {
            var submitted = overlay._liveTrace == null ? null : new List<SubmittedHandle>();
            try
            {
                var full = new Rect(0, 0, Width, Height);
                Int32Rect s = overlay.Selection;
                var mask = new GeometryGroup { FillRule = FillRule.EvenOdd };
                mask.Children.Add(new RectangleGeometry(full));
                if (s.Width > 0 && s.Height > 0) mask.Children.Add(new RectangleGeometry(new Rect(s.X, s.Y, s.Width, s.Height)));
                dc.DrawGeometry(new SolidColorBrush(Color.FromArgb(150, 9, 14, 19)), null, mask);
                if (s.Width <= 0 || s.Height <= 0) return;
                dc.DrawRectangle(null, new Pen(Brush("#B097E9"), 1), new Rect(s.X + .5, s.Y + .5, Math.Max(0, s.Width - 1), Math.Max(0, s.Height - 1)));
                if (overlay.ChromeState != FrameChromeState.Ready) return;
                foreach (var handle in overlay.FrameHandles())
                {
                    var rectangle = new Rect(handle.Center.X - 4, handle.Center.Y - 4, 8, 8);
                    dc.DrawRectangle(Brush("#D3B576"), new Pen(Brush("#090E13"), 1), rectangle);
                    submitted?.Add(new(handle.Handle, DiagnosticRect.Known(rectangle)));
                }
            }
            finally { if (submitted != null) overlay.ObserveChromeRender(submitted); }
        }
    }
}
