using System.Linq;
using System.Threading.Tasks;
using CoreTests.CoreObjectsTests;
using LiveChartsCore;
using LiveChartsCore.Drawing;
using LiveChartsCore.Measure;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.SKCharts;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CoreTests.OtherTests;

[TestClass]
public class PanReleaseBounceTests
{
    // Panning past the start of the data and releasing bounces the view back to the data.
    // The last pan step (throttled) must not run after the bounce and move the view past
    // the data again.
    [TestMethod]
    [DataRow(0f, DisplayName = "release at the last move point")]
    [DataRow(10f, DisplayName = "release 10 px after the last move")]
    public async Task PanPastTheData_Release_EndsAtTheBouncedPosition(float extraPixels)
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
        var core = (CartesianChartEngine)chart.CoreChart;

        core.InvokePointerDown(new LvcPoint(300, 200), isSecondaryAction: false);
        core.InvokePointerMove(new LvcPoint(400, 200)); // drags the view left of the data
        await Task.Delay(150); // the pan throttler (30 ms) applies the move
        Assert.IsTrue(x.MinLimit < x.DataBounds.Min, "precondition: the view is past the data");

        core.InvokePointerUp(new LvcPoint(400 + extraPixels, 200), isSecondaryAction: false);
        var bouncedMin = x.MinLimit!.Value;
        await Task.Delay(150); // a pending pan step would run here

        Assert.AreEqual(bouncedMin, x.MinLimit!.Value, 1e-9,
            $"the bounce left the view at {bouncedMin}, a pan step moved it to {x.MinLimit} " +
            $"(data starts at {x.DataBounds.Min})");
    }
}
