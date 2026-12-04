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

using System.Diagnostics.CodeAnalysis;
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
/// <remarks>
/// The control exists only while the canvas is loaded: a <see cref="CanvasControl"/> and the .NET
/// objects that handle its events reference each other across the WinRT boundary, a cycle the
/// garbage collector can't see through, so an unloaded chart that kept its control was never
/// collected. Win2D's guidance is to remove the control from the tree and drop every reference to it.
/// </remarks>
public partial class MotionCanvas : Grid
{
    private readonly MotionCanvasComposer _composer;
    private readonly Win2DRenderMode _renderMode = new();

    /// <summary>Initializes a new instance of the <see cref="MotionCanvas"/> class.</summary>
    // The charts set ObservableCollections to dependency properties (XAxes, Series...), XAML gets them
    // through a CsWinRT wrapper that reads the helper types of INotifyCollectionChanged and
    // INotifyPropertyChanged by reflection. A trimmed app (PublishTrimmed without Native AOT) removed
    // their members and crashed in the chart constructor. The SkiaSharp WinUI library keeps them by
    // accident: its XAML metadata references them.
    [DynamicDependency(DynamicallyAccessedMemberTypes.All,
        "ABI.System.Collections.Specialized.INotifyCollectionChanged", "WinRT.Runtime")]
    [DynamicDependency(DynamicallyAccessedMemberTypes.All,
        "ABI.System.ComponentModel.INotifyPropertyChanged", "WinRT.Runtime")]
    public MotionCanvas()
    {
        _ = LiveChartsWin2D.EnsureInitialized();

        IFrameTicker ticker = LiveCharts.RenderingSettings.TryUseVSync
            ? new NativeFrameTicker()
            : new AsyncLoopTicker();

        _composer = new MotionCanvasComposer(_renderMode, ticker);

        // a panel without a background is not hit testable, the pointer would go through the chart.
        Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent);

        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    /// <inheritdoc cref="CoreMotionCanvas"/>
    public CoreMotionCanvas CanvasCore { get; } = new();

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (_renderMode.Control is null)
        {
            var control = new CanvasControl { ForceSoftwareRenderer = LiveChartsWin2D.ForceSoftwareRenderer };
            Children.Add(control);
            _renderMode.Control = control;
        }

        _composer.Initialize(CanvasCore);
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        // a stale Unloaded raised after the Loaded of an immediate re-add, see SourceGenDrawnView.
        if (IsLoaded) return;

        _composer.Dispose(CanvasCore);

        var control = _renderMode.Control;
        if (control is null) return;

        _renderMode.Control = null;
        control.RemoveFromVisualTree();
        _ = Children.Remove(control);
    }

    private sealed class Win2DRenderMode : IRenderMode
    {
        private CoreMotionCanvas? _canvas;
        private DispatcherQueue? _dispatcher;
        private CanvasControl? _drawSource;

        public event CoreMotionCanvas.FrameRequestHandler? FrameRequest;

        // the control of the current load, null while the canvas is unloaded.
        public CanvasControl? Control { get; set; }

        public void InitializeRenderMode(CoreMotionCanvas canvas)
        {
            _canvas = canvas;
            _dispatcher = DispatcherQueue.GetForCurrentThread();

            var control = Control ?? throw new InvalidOperationException("The canvas control was not created.");
            _drawSource = control;
            control.Draw += OnDraw;
            // Direct2D draws on the GPU, unless the software renderer (WARP) is forced.
            CoreMotionCanvas.s_rendererName =
                $"Win2D CanvasControl ({(control.ForceSoftwareRenderer ? "software" : "GPU")})";
        }

        public void InvalidateRenderer()
        {
            if (_dispatcher is null || _dispatcher.HasThreadAccess) Control?.Invalidate();
            else _ = _dispatcher.TryEnqueue(() => Control?.Invalidate());
        }

        public void DisposeRenderMode()
        {
            if (_drawSource is not null) _drawSource.Draw -= OnDraw;
            _drawSource = null;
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
