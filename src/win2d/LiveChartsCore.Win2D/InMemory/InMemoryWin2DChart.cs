// The MIT License(MIT)
//
// Copyright(c) 2021 Alberto Rodriguez Orozco & LiveCharts Contributors
//
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
//
// The above copyright notice and this permission notice shall be included in all
// copies or substantial portions of the Software.
//
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
// SOFTWARE.

using LiveChartsCore.Drawing;
using LiveChartsCore.Kernel.Sketches;
using LiveChartsCore.Motion;
using LiveChartsCore.Win2D.Drawing;
using LiveChartsCore.Win2D.Painting;
using Microsoft.Graphics.Canvas;
using Windows.Foundation;

namespace LiveChartsCore.Win2D.InMemory;

/// <summary>
/// A chart drawn to an image, without a control, the Win2D counterpart of the SkiaSharp SKCharts.
/// It draws on an off screen <see cref="CanvasRenderTarget"/>, no window is needed, Win2D falls
/// back to its software renderer when the machine has no usable GPU.
/// </summary>
public abstract class InMemoryWin2DChart(IDrawnView? drawnView = null)
{
    private readonly IDrawnView? _drawnView = drawnView;

    static InMemoryWin2DChart()
    {
        _ = LiveChartsWin2D.EnsureInitialized();
    }

    /// <summary>Gets the core canvas.</summary>
    public CoreMotionCanvas CoreCanvas { get; } = new();

    /// <summary>Gets or sets the background, empty uses the background of the theme.</summary>
    public LvcColor Background { get; set; } = LvcColor.Empty;

    /// <summary>Gets or sets the height in pixels.</summary>
    public int Height
    {
        get => _drawnView is null ? field : (int)_drawnView.ControlSize.Height;
        set => field = value;
    } = 600;

    /// <summary>Gets or sets the width in pixels.</summary>
    public int Width
    {
        get => _drawnView is null ? field : (int)_drawnView.ControlSize.Width;
        set => field = value;
    } = 900;

    internal bool ExplicitDisposing { get; set; }

    /// <summary>Gets the core chart.</summary>
    protected abstract Chart GetCoreChart();

    /// <summary>
    /// Draws the chart on a new bitmap, the caller disposes it.
    /// </summary>
    /// <param name="device">The device, null uses the shared device.</param>
    public virtual CanvasRenderTarget GetImage(CanvasDevice? device = null)
    {
        if (Width <= 0 || Height <= 0)
            throw new InvalidOperationException(
                "The image needs a size, if you are building a chart image from a control in the UI, " +
                "ensure the control is loaded before requesting an image from it.");

        device ??= LiveChartsWin2D.SharedDevice;
        var target = new CanvasRenderTarget(device, Width, Height, 96);

        using (var session = target.CreateDrawingSession())
            DrawOnCanvas(session);

        return target;
    }

    /// <summary>Gets the pixels of the chart, 4 bytes per pixel in BGRA order, premultiplied alpha.</summary>
    public byte[] GetPixels()
    {
        using var image = GetImage();
        return image.GetPixelBytes();
    }

    /// <summary>Saves the chart to a file.</summary>
    public async Task SaveImageAsync(string path, CanvasBitmapFileFormat format = CanvasBitmapFileFormat.Png, float quality = 0.8f)
    {
        using var image = GetImage();
        await image.SaveAsync(Path.GetFullPath(path), format, quality);
    }

    /// <summary>Saves the chart to a stream.</summary>
    public async Task SaveImageAsync(Stream stream, CanvasBitmapFileFormat format = CanvasBitmapFileFormat.Png, float quality = 0.8f)
    {
        using var image = GetImage();
        using var memory = new Windows.Storage.Streams.InMemoryRandomAccessStream();
        await image.SaveAsync(memory, format, quality);
        memory.Seek(0);
        await memory.AsStreamForRead().CopyToAsync(stream);
    }

    /// <summary>Saves the chart to a file, blocking until it is written.</summary>
    public void SaveImage(string path, CanvasBitmapFileFormat format = CanvasBitmapFileFormat.Png, float quality = 0.8f)
    {
        // draw on the calling thread, an image of a control reads the control, and a UI control throws
        // RPC_E_WRONG_THREAD on any other thread; only the write runs on the pool, so the UI thread can
        // block on it without a deadlock.
        using var image = GetImage();
        var fullPath = Path.GetFullPath(path);
        Task.Run(async () => await image.SaveAsync(fullPath, format, quality)).GetAwaiter().GetResult();
    }

    /// <summary>Draws the chart on the given drawing session.</summary>
    public virtual void DrawOnCanvas(CanvasDrawingSession session)
    {
        var chart = GetCoreChart() ?? throw new InvalidOperationException("The chart is not initialized.");

        var bg = Background == LvcColor.Empty
            ? chart.GetTheme().VirtualBackroundColor
            : Background;
        var size = new Size(Width, Height);

        if (_drawnView is not null)
        {
            _drawnView.CoreCanvas.DrawFrame(new Win2DDrawingContext(CoreCanvas, session, size, bg.AsWinColor()));
            return;
        }

        chart.Canvas.DisableAnimations = true;
        chart.IsLoaded = true;
        chart._isFirstDraw = true;
        if (ExplicitDisposing) chart.DisableTooltipCache = true;

        chart.Measure();
        chart.Canvas.DrawFrame(new Win2DDrawingContext(CoreCanvas, session, size, bg.AsWinColor()));

        if (!ExplicitDisposing) chart.Unload();
    }
}
