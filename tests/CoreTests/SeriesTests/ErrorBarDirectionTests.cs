using System;
using System.Linq;
using LiveChartsCore;
using LiveChartsCore.Defaults;
using LiveChartsCore.Drawing.Segments;
using LiveChartsCore.Measure;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Drawing.Geometries;
using LiveChartsCore.SkiaSharpView.Painting;
using LiveChartsCore.SkiaSharpView.SKCharts;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SkiaSharp;

namespace CoreTests.SeriesTests;

[TestClass]
public class ErrorBarDirectionTests
{
    // new ErrorValue(70, 15, 4): 15 is the top (Y+) error, 4 the bottom (Y-) error, as in the Error/Basic sample.
    // A line series draws it from 66 to 85, columns and scatter points must do the same.

    [TestMethod]
    public void Line_TopError_IsAboveThePoint() =>
        AssertErrorBar(new LineSeries<ErrorValue> { Values = [new(70, 15, 4)], ErrorPaint = Paint() });

    [TestMethod]
    public void Column_TopError_IsAboveThePoint() =>
        AssertErrorBar(new ColumnSeries<ErrorValue> { Values = [new(70, 15, 4)], ErrorPaint = Paint() });

    [TestMethod]
    public void Scatter_TopError_IsAboveThePoint() =>
        AssertErrorBar(new ScatterSeries<ErrorPoint> { Values = [new(0, 70, 0, 0, 15, 4)], ErrorPaint = Paint() });

    private static SolidColorPaint Paint() => new(SKColors.Black, 2);

    private static void AssertErrorBar(ISeries series)
    {
        var chart = new SKCartesianChart
        {
            Width = 400,
            Height = 400,
            DrawMargin = new Margin(20),
            Series = [series],
            XAxes = [new Axis { MinLimit = -1, MaxLimit = 1 }],
            YAxes = [new Axis { MinLimit = 0, MaxLimit = 100 }],
            ExplicitDisposing = true
        };

        _ = chart.GetImage();

        var point = ((LiveChartsCore.ISeries)series).Fetch(chart.CoreChart).Single();
        var yError = point.Context.AdditionalVisuals switch
        {
            ErrorVisual<LineGeometry> e => e.YError,
            CubicSegmentVisualPoint v => (LineGeometry)v.YError!,
            _ => throw new InvalidOperationException("no error visual")
        };

        var core = chart.CoreChart;
        float ToPixels(double v) =>
            core.DrawMarginLocation.Y + (float)(1 - v / 100d) * core.DrawMarginSize.Height;

        var top = Math.Min(yError.Y, yError.Y1);
        var bottom = Math.Max(yError.Y, yError.Y1);

        Assert.AreEqual(ToPixels(85), top, 0.5, "the error bar should reach 70 + 15 = 85");
        Assert.AreEqual(ToPixels(66), bottom, 0.5, "the error bar should reach 70 - 4 = 66");
    }
}
