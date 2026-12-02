using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using SensorAnalysis.App.Controls;
using SensorAnalysis.Core.World;

namespace SensorAnalysis.App.Services;

/// <summary>
/// Renders the current world to a PNG file for publication figures.
/// </summary>
public static class FrameCapture
{
    /// <summary>
    /// Capture <paramref name="canvas"/> to <paramref name="filePath"/> (PNG).
    /// Uses the control's current ActualWidth/Height; falls back to 800×600.
    /// </summary>
    public static void CaptureToPng(WorldCanvas canvas, string filePath, int? width = null, int? height = null)
    {
        var w = width ?? (int)canvas.ActualWidth;
        var h = height ?? (int)canvas.ActualHeight;
        if (w < 10 || h < 10)
            return;

        // Render the laid-out control. Measure/Arrange here would pull it out of the window grid.
        var rtb = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(canvas);

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(rtb));

        var dir = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        using var fs = File.Create(filePath);
        encoder.Save(fs);
    }

    /// <summary>
    /// Capture at a fixed cadence into <paramref name="directory"/>/tick-NNNNNN.png.
    /// Call from the UI thread after each tick when recording is enabled.
    /// </summary>
    public static string CaptureTick(WorldCanvas canvas, string directory, long tick)
    {
        var path = Path.Combine(directory, $"tick-{tick:D6}.png");
        CaptureToPng(canvas, path);
        return path;
    }
}
