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

#pragma warning disable CS8618 // the generated code initializes the properties.
#pragma warning disable IDE0130 // Namespace does not match folder structure

using LiveChartsCore;
using LiveChartsCore.Drawing;
using LiveChartsCore.Geo;
using LiveChartsCore.Kernel.Sketches;
using LiveChartsCore.Win2D.Drawing;
using LiveChartsCore.Win2D.InMemory;
using LiveChartsCore.Win2D.Painting;
using Microsoft.Graphics.Canvas;
using Windows.Foundation;

// The shared chart code (src/skiasharp/_Shared) compiles as in-memory charts with SKIA_IMAGE_LVC,
// it names the classes SourceGenSK*, these partials give them the Win2D base class.

namespace LiveChartsGeneratedCode;

/// <inheritdoc />
public abstract partial class SourceGenSKChart : InMemoryWin2DChart
{
    /// <summary>Initializes a new instance of the <see cref="SourceGenSKChart"/> class.</summary>
    public SourceGenSKChart(IChartView? chartView = null)
        : base(chartView)
    {
        EasingFunction = null;
        AutoUpdateEnabled = false;

        InitializeChartControl();
        InitializeObservedProperties();
        StartObserving();

        CoreChart?.Load();
    }

    /// <summary>Gets whether the chart is in designer mode.</summary>
    protected virtual bool IsDesignerMode => false;

    bool IChartView.DesignerMode => IsDesignerMode;
    bool IChartView.IsDarkMode => false;
    LvcColor IChartView.BackColor => Background;
    LvcSize IDrawnView.ControlSize => new() { Width = Width, Height = Height };

    void IChartView.InvokeOnUIThread(Action action) => action();

    /// <inheritdoc />
    protected override Chart GetCoreChart() => CoreChart;
}

/// <inheritdoc />
public partial class SourceGenSKCartesianChart(IChartView? chartView)
    : SourceGenSKChart(chartView), ICartesianChartView
{ }

/// <inheritdoc />
public partial class SourceGenSKPieChart(IChartView? chartView)
    : SourceGenSKChart(chartView), IPieChartView
{ }

/// <inheritdoc />
public partial class SourceGenSKPolarChart(IChartView? chartView)
    : SourceGenSKChart(chartView), IPolarChartView
{ }

/// <inheritdoc />
public partial class SourceGenSKSankeyChart(IChartView? chartView)
    : SourceGenSKChart(chartView), ISankeyChartView
{ }

/// <inheritdoc />
public partial class SourceGenSKTreemapChart(IChartView? chartView)
    : SourceGenSKChart(chartView), ITreemapChartView
{ }

/// <inheritdoc cref="IGeoMapView" />
public partial class SourceGenSKMapChart : InMemoryWin2DChart, IGeoMapView
{
    /// <summary>Initializes a new instance of the <see cref="SourceGenSKMapChart"/> class.</summary>
    public SourceGenSKMapChart(IGeoMapView? mapView = null)
        : base(mapView)
    {
        AutoUpdateEnabled = false;

        InitializeChartControl();
    }

    bool IChartView.DesignerMode => false;
    bool IChartView.IsDarkMode => false;
    LvcSize IDrawnView.ControlSize => new() { Width = Width, Height = Height };

    void IChartView.InvokeOnUIThread(Action action) => action();

    /// <inheritdoc />
    public override void DrawOnCanvas(CanvasDrawingSession session)
    {
        var bg = Background == LvcColor.Empty
            ? CoreChart.GetTheme().VirtualBackroundColor
            : Background;

        CoreCanvas.DisableAnimations = true;
        CoreChart.Measure();
        CoreCanvas.DrawFrame(new Win2DDrawingContext(CoreCanvas, session, new Size(Width, Height), bg.AsWinColor()));

        // as SourceGenSKMapChart in SkiaSharp: a caller that manages the lifecycle
        // (ExplicitDisposing) keeps the chart loaded between frames.
        if (!ExplicitDisposing)
            CoreChart.Unload();
    }

    /// <inheritdoc />
    protected override Chart GetCoreChart() => CoreChart;
}
