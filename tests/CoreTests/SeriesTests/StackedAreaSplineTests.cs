using System;
using System.Linq;
using LiveChartsCore.Drawing.Segments;
using LiveChartsCore.Measure;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.SKCharts;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CoreTests.SeriesTests;

[TestClass]
public class StackedAreaSplineTests
{
    // A stacked area is drawn at the cumulative values, so its curve must be the same curve a plain line series
    // draws through those cumulative values.
    [TestMethod]
    public void SmoothedTopEdge_IsTheLineThroughTheCumulativeValues()
    {
        double[] bottom = [5, 1, 8, 2, 6];
        double[] top = [1, 4, 2, 5, 3];
        var cumulative = bottom.Zip(top, (a, b) => a + b).ToArray();

        var bottomSeries = new StackedAreaSeries<double> { Values = bottom, LineSmoothness = 1 };
        var topSeries = new StackedAreaSeries<double> { Values = top, LineSmoothness = 1 };
        var stackedChart = BuildChart(bottomSeries, topSeries);

        var lineSeries = new LineSeries<double> { Values = cumulative, LineSmoothness = 1 };
        var lineChart = BuildChart(lineSeries);

        _ = stackedChart.GetImage();
        _ = lineChart.GetImage();

        var stackedPoints = ((LiveChartsCore.ISeries)topSeries).Fetch(stackedChart.CoreChart).ToArray();
        var linePoints = ((LiveChartsCore.ISeries)lineSeries).Fetch(lineChart.CoreChart).ToArray();

        for (var i = 0; i < stackedPoints.Length; i++)
        {
            var s = ((CubicSegmentVisualPoint)stackedPoints[i].Context.AdditionalVisuals!).Segment;
            var l = ((CubicSegmentVisualPoint)linePoints[i].Context.AdditionalVisuals!).Segment;

            // the end point matches already, the control points do not.
            Assert.AreEqual(l.Yj, s.Yj, 0.01, $"end point of segment {i}");
            Assert.AreEqual(l.Xi, s.Xi, 0.01, $"first control point X of segment {i}");
            Assert.AreEqual(l.Yi, s.Yi, 0.01, $"first control point Y of segment {i}");
            Assert.AreEqual(l.Xm, s.Xm, 0.01, $"second control point X of segment {i}");
            Assert.AreEqual(l.Ym, s.Ym, 0.01, $"second control point Y of segment {i}");
        }
    }

    private static SKCartesianChart BuildChart(params LiveChartsCore.ISeries[] series) =>
        new()
        {
            Width = 600,
            Height = 400,
            DrawMargin = new Margin(40),
            Series = series,
            XAxes = [new Axis { MinLimit = -1, MaxLimit = 5 }],
            YAxes = [new Axis { MinLimit = 0, MaxLimit = 20 }],
            ExplicitDisposing = true
        };
}
