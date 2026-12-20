using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using LiveChartsCore.Motion;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.SKCharts;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CoreTests.CoreObjectsTests;

[TestClass]
public class MeasureClockTests
{
    // A measure sets the animated properties of every point, and each set starts a transition at
    // the current time; the measure reads the clock once, so every read inside it sees the time
    // when the measure started, and outside a measure the clock keeps running.
    [TestMethod]
    public void EveryReadInAMeasureSeesTheMeasureStartTime()
    {
        var series = new ColumnSeries<int> { Values = [10, 20, 30] };
        var chart = NewChart(series);
        var times = new List<long>();
        series.PointMeasured += _ =>
        {
            times.Add(CoreMotionCanvas.ElapsedMilliseconds);
            Thread.Sleep(25);
        };

        try
        {
            CoreMotionCanvas.DebugElapsedMilliseconds = -1;

            var beforeMeasure = CoreMotionCanvas.ElapsedMilliseconds;
            chart.CoreChart.IsLoaded = true;
            chart.CoreChart.Measure();
            var afterMeasure = CoreMotionCanvas.ElapsedMilliseconds;

            Assert.AreEqual(3, times.Count);
            Assert.IsTrue(times.All(t => t == times[0]),
                $"the reads of one measure saw different times: {string.Join(", ", times)}");
            Assert.IsTrue(times[0] >= beforeMeasure);
            Assert.IsTrue(afterMeasure >= times[0] + 70, "outside a measure the clock must keep running");
        }
        finally
        {
            CoreMotionCanvas.DebugElapsedMilliseconds = -1;
        }
    }

    // A measure that throws must not leave the clock frozen for the rest of the thread.
    [TestMethod]
    public void AMeasureThatThrowsLetsTheClockRunAgain()
    {
        var series = new ColumnSeries<int> { Values = [10] };
        var chart = NewChart(series);
        series.PointMeasured += _ => throw new InvalidOperationException("measure failed");

        try
        {
            CoreMotionCanvas.DebugElapsedMilliseconds = -1;
            chart.CoreChart.IsLoaded = true;

            _ = Assert.ThrowsExactly<InvalidOperationException>(chart.CoreChart.Measure);

            var first = CoreMotionCanvas.ElapsedMilliseconds;
            Thread.Sleep(25);
            Assert.IsTrue(CoreMotionCanvas.ElapsedMilliseconds >= first + 20, "the clock stayed frozen");
        }
        finally
        {
            CoreMotionCanvas.DebugElapsedMilliseconds = -1;
        }
    }

    private static SKCartesianChart NewChart(ColumnSeries<int> series) => new()
    {
        Series = [series],
        XAxes = [new Axis()],
        YAxes = [new Axis()],
    };
}
