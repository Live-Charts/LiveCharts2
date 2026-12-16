using System.Linq;
using CoreTests.CoreObjectsTests;
using LiveChartsCore;
using LiveChartsCore.Drawing;
using LiveChartsCore.Measure;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.SKCharts;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CoreTests.OtherTests;

[TestClass]
public class PinchZoomPivotTests
{
    // A pinch (what the MAUI, WinUI, Avalonia and Uno views call) must keep the data under
    // the fingers in place, as the mouse wheel does with the pointer, and scale the visible
    // length by the factor (1.5 -> half the length, 0.8 -> 1.2 times the length).
    [TestMethod]
    [DataRow(1.5, 10d, DisplayName = "pinch in")]
    [DataRow(0.8, 24d, DisplayName = "pinch out")]
    public void Pinch_KeepsTheValueUnderThePivot(double scaleFactor, double expectedLength)
    {
        var (x, core) = NewChart();

        var pivotX = (float)core.ScaleDataToPixels(new LvcPointD(5, 0)).X; // near the left edge
        core.Zoom(ZoomAndPanMode.ZoomX | ZoomAndPanMode.NoFit, new LvcPoint(pivotX, 200),
            ZoomDirection.DefinedByScaleFactor, scaleFactor);

        var valueUnderPivot = core.ScalePixelsToData(new LvcPointD(pivotX, 200)).X;
        Assert.AreEqual(5, valueUnderPivot, 0.05,
            $"the pinch moved the data under the fingers from 5 to {valueUnderPivot}");
        Assert.AreEqual(expectedLength, x.MaxLimit!.Value - x.MinLimit!.Value, 1e-6);
    }

    [TestMethod]
    public void Wheel_KeepsTheValueUnderThePivot()
    {
        // the wheel path, the reference for the pinch above
        var (_, core) = NewChart();

        var pivotX = (float)core.ScaleDataToPixels(new LvcPointD(5, 0)).X;
        core.Zoom(ZoomAndPanMode.ZoomX | ZoomAndPanMode.NoFit, new LvcPoint(pivotX, 200), ZoomDirection.ZoomIn);

        Assert.AreEqual(5, core.ScalePixelsToData(new LvcPointD(pivotX, 200)).X, 0.05);
    }

    private static (Axis x, CartesianChartEngine core) NewChart()
    {
        var x = new Axis { MinLimit = 0, MaxLimit = 20 };
        var chart = new SKCartesianChart
        {
            Width = 600,
            Height = 400,
            ZoomMode = ZoomAndPanMode.X,
            XAxes = [x],
            YAxes = [new Axis()],
            Series = [new LineSeries<double> { Values = [.. Enumerable.Range(0, 100).Select(i => (double)i)] }]
        };

        _ = ChangingPaintTasks.DrawChart(chart);

        return (x, (CartesianChartEngine)chart.CoreChart);
    }
}
