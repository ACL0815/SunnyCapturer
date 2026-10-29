using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using static KairosCapture.Capture.ToolbarScreenProbe;

namespace KairosCapture.Capture;

internal sealed partial class RegionOverlay
{
    private sealed record CompositionObservation(long RenderingTicks, long CallbackTicks);
    private sealed record ProbeTiming(long ReadyTicks, long RevisionTicks, long GestureEndTicks, GestureEnd GestureEnd);
    private sealed record ChildClipObservation(ObservationStatus Status, string? Type, DiagnosticRect Bounds,
        DiagnosticNumber RadiusX, DiagnosticNumber RadiusY, DiagnosticMatrix Transform, DiagnosticMatrix ToScene, bool ClipToBounds);
    private sealed record GlassObservation(string? SourceType, DiagnosticNumber PixelWidth, DiagnosticNumber PixelHeight,
        DiagnosticRect Crop, string? CropSourceType, DiagnosticNumber CropSourceWidth, DiagnosticNumber CropSourceHeight,
        bool Frozen, string? CacheType, DiagnosticNumber CacheScale, string? EffectType, DiagnosticNumber BlurRadius,
        DiagnosticNumber Width, DiagnosticNumber Height, DiagnosticRect RenderSize);
    private sealed record SurfaceObservation(string? EffectType, DiagnosticNumber ShadowRadius, DiagnosticNumber ShadowDepth,
        DiagnosticNumber ShadowOpacity, string? CacheType, DiagnosticNumber CacheScale);
    private sealed record RenderObservation(DiagnosticNumber Tier, DiagnosticNumber ProcessRenderMode, DiagnosticNumber HwndRenderMode,
        DiagnosticNumber Style, DiagnosticNumber ExStyle, DiagnosticNumber Layered, DiagnosticNumber UsesPerPixelOpacity,
        DiagnosticNumber MaxHardwareTextureWidth, DiagnosticNumber MaxHardwareTextureHeight);
    private sealed record ProbeLayout(Visibility Visibility, bool IsVisible, double Opacity, bool MeasureValid, bool ArrangeValid,
        double Width, double Height, DiagnosticRect Calculated, DiagnosticRect MeasuredScreen, DiagnosticRect ClippedScene,
        DiagnosticMatrix ToClient, ImmutableArray<ClipObservation> Clips);
    private sealed record ProbeChrome(long Number, long Ticks, long Revision, FrameChromeState Chrome, DiagnosticRect Selection, int SubmittedHandles);
    private sealed record ProbeSnapshot(SessionObservation State, DiagnosticRect Selection, DiagnosticRect Desktop,
        DpiObservation Dpi, ProbeChrome Render, ProbeLayout Toolbar, ProbeLayout Scene);
    private sealed record ProbeContext(long Ticks, DateTimeOffset Utc, ProbeSnapshot Snapshot,
        ChildClipObservation ChildClip, GlassObservation Glass, RenderObservation Rendering, SurfaceObservation Surface);
    private sealed record ProbeEvidence(long Sequence, long Generation, long Revision, ProbeTiming Timing,
        ImmutableArray<CompositionObservation> Frames, ProbeContext? BeforeReference = null, ProbeContext? BeforeRecheck = null,
        [property: JsonIgnore] Result? Result = null);
    private ProbeEvidence? _activeProbeEvidence;
    private static readonly JsonSerializerOptions EvidenceJson = new()
    {
        Converters = { new JsonStringEnumConverter(), new CompactNumber(), new CompactRect(), new CompactMatrix() }
    };
    private sealed class CompactEvidence(List<string> contexts) : JsonConverter<ProbeEvidence>
    {
        public override ProbeEvidence Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options) => throw new NotSupportedException();
        public override void Write(Utf8JsonWriter json, ProbeEvidence evidence, JsonSerializerOptions options)
        {
            string? before = Data(evidence.BeforeReference), after = Data(evidence.BeforeRecheck);
            json.WriteStartObject();
            json.WriteNumber("Sequence", evidence.Sequence); json.WriteNumber("Generation", evidence.Generation); json.WriteNumber("Revision", evidence.Revision);
            json.WritePropertyName("Timing"); JsonSerializer.Serialize(json, evidence.Timing, options);
            json.WritePropertyName("Frames"); JsonSerializer.Serialize(json, evidence.Frames, options);
            WriteContext("BeforeReference", evidence.BeforeReference, before);
            WriteContext("BeforeRecheck", evidence.BeforeRecheck, after);
            json.WriteEndObject();

            string? Data(ProbeContext? context) => context == null ? null : JsonSerializer.Serialize(new
                { context.Snapshot, context.ChildClip, context.Glass, context.Rendering, context.Surface }, options);
            void WriteContext(string name, ProbeContext? context, string? data)
            {
                json.WritePropertyName(name);
                if (context == null) { json.WriteNullValue(); return; }
                int id = contexts.IndexOf(data!);
                if (id < 0) { id = contexts.Count; contexts.Add(data!); }
                json.WriteStartObject(); json.WriteNumber("Ticks", context.Ticks); json.WriteString("Utc", context.Utc);
                json.WriteNumber("ContextId", id); json.WriteEndObject();
            }
        }
    }
    private sealed class CompactNumber : JsonConverter<DiagnosticNumber>
    {
        public override DiagnosticNumber Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options) => throw new NotSupportedException();
        public override void Write(Utf8JsonWriter json, DiagnosticNumber value, JsonSerializerOptions options)
        {
            json.WriteStartArray(); json.WriteStringValue(value.Status.ToString());
            if (value.Status == ObservationStatus.Known) json.WriteNumberValue(value.Value);
            else if (value.Code != 0) json.WriteNumberValue(value.Code);
            json.WriteEndArray();
        }
    }
    private sealed class CompactRect : JsonConverter<DiagnosticRect>
    {
        public override DiagnosticRect Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options) => throw new NotSupportedException();
        public override void Write(Utf8JsonWriter json, DiagnosticRect value, JsonSerializerOptions options)
        {
            json.WriteStartArray(); json.WriteStringValue(value.Status.ToString());
            if (value.Status == ObservationStatus.Known)
            {
                json.WriteNumberValue(value.X); json.WriteNumberValue(value.Y); json.WriteNumberValue(value.Width); json.WriteNumberValue(value.Height);
            }
            else if (value.Code != 0) json.WriteNumberValue(value.Code);
            json.WriteEndArray();
        }
    }
    private sealed class CompactMatrix : JsonConverter<DiagnosticMatrix>
    {
        public override DiagnosticMatrix Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options) => throw new NotSupportedException();
        public override void Write(Utf8JsonWriter json, DiagnosticMatrix value, JsonSerializerOptions options)
        {
            json.WriteStartArray(); json.WriteStringValue(value.Status.ToString());
            if (value.Status == ObservationStatus.Known)
            {
                json.WriteNumberValue(value.M11); json.WriteNumberValue(value.M12); json.WriteNumberValue(value.M21);
                json.WriteNumberValue(value.M22); json.WriteNumberValue(value.OffsetX); json.WriteNumberValue(value.OffsetY);
            }
            json.WriteEndArray();
        }
    }

    private ProbeEvidence NewProbeEvidence(long sequence, long generation) => new(sequence, generation, _visualRevision,
        new(_toolbarSession!.ReadyTicks, _revisionObservedTicks, _gestureEndObservedTicks, _lastGestureEnd), ImmutableArray<CompositionObservation>.Empty);

    private ProbeContext ReadProbeContext(OverlaySnapshot snapshot)
    {
        long ticks = Stopwatch.GetTimestamp();
        DateTimeOffset utc = DateTimeOffset.UtcNow;
        UIElement? child = _toolbar.Child;
        Geometry? clip = child?.Clip;
        var childClip = new ChildClipObservation(clip == null ? ObservationStatus.NotObserved : ObservationStatus.Known,
            clip?.GetType().Name, clip == null ? new(ObservationStatus.NotObserved) : DiagnosticRect.Known(clip.Bounds),
            clip is RectangleGeometry rectangle ? ReadNumber(rectangle.RadiusX) : new(ObservationStatus.NotObserved),
            clip is RectangleGeometry rounded ? ReadNumber(rounded.RadiusY) : new(ObservationStatus.NotObserved),
            clip == null ? new(ObservationStatus.NotObserved) : DiagnosticMatrix.Known(clip.Transform.Value),
            child == null ? new(ObservationStatus.NotObserved) : ReadTransform(child, _scene), child?.ClipToBounds ?? false);
        BitmapSource? bitmap = _glassImage.Source as BitmapSource;
        CroppedBitmap? crop = bitmap as CroppedBitmap;
        var glass = new GlassObservation(_glassImage.Source?.GetType().Name,
            bitmap == null ? new(ObservationStatus.NotObserved) : ReadNumber(bitmap.PixelWidth),
            bitmap == null ? new(ObservationStatus.NotObserved) : ReadNumber(bitmap.PixelHeight),
            crop == null ? new(ObservationStatus.NotObserved) : DiagnosticRect.Known(new(crop.SourceRect.X, crop.SourceRect.Y, crop.SourceRect.Width, crop.SourceRect.Height)),
            crop?.Source?.GetType().Name,
            crop?.Source == null ? new(ObservationStatus.NotObserved) : ReadNumber(crop.Source.PixelWidth),
            crop?.Source == null ? new(ObservationStatus.NotObserved) : ReadNumber(crop.Source.PixelHeight), bitmap?.IsFrozen ?? false,
            _glassImage.CacheMode?.GetType().Name,
            _glassImage.CacheMode is BitmapCache cache ? ReadNumber(cache.RenderAtScale) : new(ObservationStatus.NotObserved),
            _glassImage.Effect?.GetType().Name,
            _glassImage.Effect is BlurEffect blur ? ReadNumber(blur.Radius) : new(ObservationStatus.NotObserved),
            ReadNumber(_glassImage.Width), ReadNumber(_glassImage.Height), DiagnosticRect.Known(new Rect(_glassImage.RenderSize)));
        HwndTarget? target = (PresentationSource.FromVisual(this) as HwndSource)?.CompositionTarget;
        DiagnosticNumber hwndMode = target == null ? new(ObservationStatus.NoPresentationSource) : ReadNumber((int)target.RenderMode);
        Size texture = RenderCapability.MaxHardwareTextureSize;
        DiagnosticNumber style = ReadWindowStyle(_handle, -16), exStyle = ReadWindowStyle(_handle, -20);
        var compact = new ProbeSnapshot(snapshot.State, snapshot.Selection, snapshot.Desktop, snapshot.Dpi,
            new(snapshot.Render.Number, snapshot.Render.Ticks, snapshot.Render.Revision, snapshot.Render.Chrome,
                snapshot.Render.Selection, snapshot.Render.Handles.Length),
            Layout(ElementRole.Toolbar), Layout(ElementRole.Scene));
        return new(ticks, utc, compact, childClip, glass,
            new(ReadNumber(RenderCapability.Tier >> 16), ReadNumber((int)RenderOptions.ProcessRenderMode), hwndMode, style, exStyle,
                exStyle.Status == ObservationStatus.Known ? ReadNumber(((long)exStyle.Value & 0x80000) != 0 ? 1 : 0) : exStyle,
                target == null ? new(ObservationStatus.NoPresentationSource) : ReadNumber(target.UsesPerPixelOpacity ? 1 : 0),
                ReadNumber(texture.Width), ReadNumber(texture.Height)),
            new(_toolbarSurface.Effect?.GetType().Name,
                _toolbarSurface.Effect is DropShadowEffect shadow ? ReadNumber(shadow.BlurRadius) : new(ObservationStatus.NotObserved),
                _toolbarSurface.Effect is DropShadowEffect depth ? ReadNumber(depth.ShadowDepth) : new(ObservationStatus.NotObserved),
                _toolbarSurface.Effect is DropShadowEffect opacity ? ReadNumber(opacity.Opacity) : new(ObservationStatus.NotObserved),
                _toolbarSurface.CacheMode?.GetType().Name,
                _toolbarSurface.CacheMode is BitmapCache surfaceCache ? ReadNumber(surfaceCache.RenderAtScale) : new(ObservationStatus.NotObserved)));

        ProbeLayout Layout(ElementRole role)
        {
            ElementObservation e = snapshot.Elements.Single(e => e.Role == role);
            return new(e.Visibility, e.IsVisible, e.EffectiveOpacity, e.MeasureValid, e.ArrangeValid, e.RenderWidth, e.RenderHeight,
                e.Calculated, e.MeasuredScreen, e.ClippedScene, e.ToClient,
                e.Clips.Where(c => c.Depth >= 0 && (c.ClipToBounds || c.ExplicitClip.Status == ObservationStatus.Known || !c.Visible || c.Opacity != 1)).ToImmutableArray());
        }
    }

    private static DiagnosticNumber ReadWindowStyle(IntPtr hwnd, int index)
    {
        if (hwnd == IntPtr.Zero) return new(ObservationStatus.NoPresentationSource);
        Marshal.SetLastPInvokeError(0);
        long value = GetWindowLongPtrW(hwnd, index).ToInt64();
        int error = Marshal.GetLastPInvokeError();
        return value == 0 && error != 0 ? new(ObservationStatus.NativeFailure, Code: error) : ReadNumber(unchecked((uint)value));
    }
    [DllImport("user32.dll", SetLastError = true)] private static extern IntPtr GetWindowLongPtrW(IntPtr hwnd, int index);
}
