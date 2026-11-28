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

using LiveChartsCore.Kernel.Sketches;
using LiveChartsCore.Motion;
using LiveChartsCore.Native;
using LiveChartsCore.Win2D.Drawing;
using LiveChartsCore.Win2D.Painting;
using Microsoft.Graphics.Canvas.UI.Xaml;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace LiveChartsCore.Win2D.WinUI;

/// <summary>
/// Hosts a Win2D <see cref="CanvasControl"/>. Win2D handles the swap chain, the DPI scaling and
/// the device loss, LiveCharts draws when the control asks for a frame.
/// </summary>
public partial class MotionCanvas : Grid
{
    private readonly MotionCanvasComposer _composer;
    private readonly CanvasControl _canvasControl;

    /// <summary>Initializes a new instance of the <see cref="MotionCanvas"/> class.</summary>
    public MotionCanvas()
    {
        _ = LiveChartsWin2D.EnsureInitialized();

        _canvasControl = new CanvasControl
        {
            ForceSoftwareRenderer = LiveChartsWin2D.ForceSoftwareRenderer
        };

        IFrameTicker ticker = LiveCharts.RenderingSettings.TryUseVSync
            ? new NativeFrameTicker()
            : new AsyncLoopTicker();

        _composer = new MotionCanvasComposer(new Win2DRenderMode(_canvasControl), ticker);

        Children.Add(_canvasControl);

        // a panel without a background is not hit testable, the pointer would go through the chart.
        Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent);

        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    /// <inheritdoc cref="CoreMotionCanvas"/>
    public CoreMotionCanvas CanvasCore { get; } = new();

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (!Children.Contains(_canvasControl)) Children.Add(_canvasControl);
        _composer.Initialize(CanvasCore);
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        // a stale Unloaded raised after the Loaded of an immediate re-add, see SourceGenDrawnView.
        if (IsLoaded) return;

        _composer.Dispose(CanvasCore);

        // Win2D: remove the CanvasControl from the tree on unload so it releases its device resources.
        _canvasControl.RemoveFromVisualTree();
    }

    private sealed class Win2DRenderMode(CanvasControl control) : IRenderMode
    {
        private CoreMotionCanvas? _canvas;
        private DispatcherQueue? _dispatcher;

        public event CoreMotionCanvas.FrameRequestHandler? FrameRequest;

        public void InitializeRenderMode(CoreMotionCanvas canvas)
        {
            _canvas = canvas;
            _dispatcher = DispatcherQueue.GetForCurrentThread();
            control.Draw += OnDraw;
            // Direct2D draws on the GPU, unless the software renderer (WARP) is forced.
            CoreMotionCanvas.s_rendererName =
                $"Win2D CanvasControl ({(control.ForceSoftwareRenderer ? "software" : "GPU")})";
        }

        public void InvalidateRenderer()
        {
            if (_dispatcher is null || _dispatcher.HasThreadAccess) control.Invalidate();
            else _ = _dispatcher.TryEnqueue(control.Invalidate);
        }

        public void DisposeRenderMode()
        {
            control.Draw -= OnDraw;
            _canvas = null;
        }

        private void OnDraw(CanvasControl sender, CanvasDrawEventArgs args)
        {
            if (_canvas is null) return;

            var background =
                ((sender.Parent as FrameworkElement)?.Parent as IChartView)?.BackColor ?? default;

            FrameRequest?.Invoke(new Win2DDrawingContext(
                _canvas, args.DrawingSession, sender.Size, background.AsWinColor()));
        }
    }
}
