using System;
using CommunityToolkit.Mvvm.Input;
using LiveChartsCore;
using LiveChartsCore.Drawing;
using LiveChartsCore.Generators;
using LiveChartsCore.Kernel;
using LiveChartsCore.Kernel.Events;
using LiveChartsCore.Kernel.Sketches;
using LiveChartsCore.Win2D.Drawing;
using LiveChartsCore.Win2D.Painting;
using Microsoft.UI;

namespace ViewModelsSamples.General.DrawOnCanvas;

// in this example, we use the UpdateStartedCommand to add our custom // mark
// geometry to the chart, then we use the PointerPressedCommand to change the //mark
// size of the geometry when the user clicks on it. // mark

public partial class ViewModel
{
    private bool _isBig;
    private readonly MotionGeometry _geometry = new()
    {
        Diameter = 20,
        Fill = new SolidColorPaint(LvcColor.FromArgb(100, Colors.Blue.AsLvcColor())),
        Stroke = new SolidColorPaint(Colors.Blue.AsLvcColor(), strokeWidth: 3)
    };

    [RelayCommand]
    public void ChartUpdated(ChartCommandArgs args)
    {
        var chartView = (ICartesianChartView)args.Chart;

        // lets place the geometry at (5, 5) in the chart values scale
        var locationInChartValues = new LvcPointD(5, 5);
        var locationInPixels = chartView.ScaleDataToPixels(locationInChartValues);

        _geometry.X = (float)locationInPixels.X;
        _geometry.Y = (float)locationInPixels.Y;

        _geometry.Initialize(args);
    }

    [RelayCommand]
    public void ChartPressed(PointerCommandArgs args)
    {
        _geometry.Diameter = _isBig ? 20 : 70;
        _isBig = !_isBig;
        args.Chart.Invalidate();
    }
}

public partial class MotionGeometry : BoundedDrawnGeometry, IDrawnElement<Win2DDrawingContext>
{
    private bool _isInitialized;

    // The MotionProperty attribute makes the property animatable, // mark
    // both the property and the class must be marked as partial // mark
    // partial properties were introduced in C# 13 // mark
    // A motion property will animate any change in the property // mark
    // according to the Animation defined in the Animate method. // mark

    [MotionProperty]
    public partial float Diameter { get; set; }

    public void Draw(Win2DDrawingContext context)
    {
        // we can use Win2D here to draw anything we need, the context has the active // mark
        // paint, and context.DrawingSession is the Win2D CanvasDrawingSession // mark
        // https://microsoft.github.io/Win2D/WinUI3/html/Introduction.htm // mark

        // because we inherited from BoundedDrawnGeometry, this class already contains the X, Y
        // and some other motion properties that we can use.

        context.DrawEllipse(X, Y, Diameter, Diameter);
    }

    public void Initialize(ChartCommandArgs args)
    {
        if (_isInitialized) return;

        args.Chart.CoreChart.Canvas.AddGeometry(this);

        var animation = new Animation(
            easingFunction: EasingFunctions.BounceOut,
            duration: TimeSpan.FromMilliseconds(800));

        this.Animate(animation);

        _isInitialized = true;
    }
}

