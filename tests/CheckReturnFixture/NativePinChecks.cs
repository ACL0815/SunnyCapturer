using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using KairosCapture;
using KairosCapture.Capture;

namespace CheckReturnFixture;

internal static class NativePinChecks
{
    internal static async Task RunAsync(Action verifyIdle, CancellationToken cancellationToken)
    {
        foreach (Size size in new[] { new Size(1000, 1600), new Size(16000, 1000) })
        {
            int width = (int)size.Width, height = (int)size.Height;
            var source = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, new byte[width * height * 4], width * 4);
            source.Freeze();
            var pin = new PinWindow(source, new System.Drawing.Rectangle(-20000, -20000, width, height), new Int32Rect(0, 0, width, height), new AppSettings());
            try
            {
                await Dispatcher.CurrentDispatcher.InvokeAsync(verifyIdle, DispatcherPriority.ContextIdle, cancellationToken);
                verifyIdle();
                IntPtr handle = new WindowInteropHelper(pin).EnsureHandle();
                var origin = new NativePoint();
                Require(!IsWindowVisible(handle) && GetClientRect(handle, out NativeRect client) && ClientToScreen(handle, ref origin) &&
                    client.Right == width + 2 * PinWindow.ShadowPixels && client.Bottom == height + 2 * PinWindow.ShadowPixels &&
                    origin.X == -20000 - PinWindow.ShadowPixels && origin.Y == -20000 - PinWindow.ShadowPixels,
                    "Hidden native pin bounds must match large/tall source pixels plus outside shadow without desktop MaxTrack clipping.");
                DpiScale dpi = VisualTreeHelper.GetDpi(pin);
                var view = (FrameworkElement)pin.Content;
                var layout = new Size((width + 2 * PinWindow.ShadowPixels) / dpi.DpiScaleX, (height + 2 * PinWindow.ShadowPixels) / dpi.DpiScaleY);
                pin.Measure(layout); pin.Arrange(new Rect(layout)); pin.UpdateLayout();
                view.Measure(layout); view.Arrange(new Rect(layout)); view.UpdateLayout();
                var image = ((Canvas)pin.PreviewRoot).Children.OfType<Image>().Single();
                Rect drawn = image.TransformToAncestor(view).TransformBounds(new Rect(image.RenderSize));
                Require(Math.Abs(drawn.Width * dpi.DpiScaleX - width) < .00001 && Math.Abs(drawn.Height * dpi.DpiScaleY - height) < .00001 &&
                    !pin.IsVisible && !IsWindowVisible(handle), "Native pin layout must retain 1:1 dimensions without showing its HWND.");
                await Dispatcher.CurrentDispatcher.InvokeAsync(verifyIdle, DispatcherPriority.ContextIdle, cancellationToken);
                verifyIdle();
                pin.ZoomAt(pin.ImageBounds.TopLeft + new Vector(width / 2d, height / 2d), 1.12);
                Require(GetClientRect(handle, out client) && client.Right == Math.Round(pin.ImageBounds.Width) + 2 * PinWindow.ShadowPixels &&
                    client.Bottom == Math.Round(pin.ImageBounds.Height) + 2 * PinWindow.ShadowPixels,
                    "Native resized pin client bounds must remain synchronized with zoom geometry.");
            }
            finally { pin.Close(); }
        }
    }

    private static void Require(bool condition, string message)
    { if (!condition) throw new InvalidOperationException(message); }

    [StructLayout(LayoutKind.Sequential)] private struct NativePoint { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] private struct NativeRect { public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool GetClientRect(IntPtr handle, out NativeRect rectangle);
    [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool ClientToScreen(IntPtr handle, ref NativePoint point);
    [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool IsWindowVisible(IntPtr handle);
}
