using System.Linq;
using LiveChartsCore.Defaults;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using LiveChartsCore.SkiaSharpView.SKCharts;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SkiaSharp;

namespace CoreTests.SeriesTests;

[TestClass]
public class FinancialSeriesInvertedAxisTests
{
    // a candle that closes above its open is bullish, whichever way the Y axis is drawn.

    [TestMethod]
    public void BullishCandle_UsesUpPaint() => AssertBullishCandleUsesUpPaint(isInverted: false);

    [TestMethod]
    public void BullishCandle_InvertedYAxis_UsesUpPaint() => AssertBullishCandleUsesUpPaint(isInverted: true);

    private static void AssertBullishCandleUsesUpPaint(bool isInverted)
    {
        var up = new SolidColorPaint(SKColors.Green);
        var down = new SolidColorPaint(SKColors.Red);

        var series = new CandlesticksSeries<FinancialPointI>
        {
            // high, open, close, low: opens at 20, closes at 40
            Values = [new(50, 20, 40, 10)],
            UpFill = up,
            UpStroke = null,
            DownFill = down,
            DownStroke = null
        };

        var chart = new SKCartesianChart
        {
            Width = 400,
            Height = 400,
            Series = [series],
            XAxes = [new Axis { MinLimit = -1, MaxLimit = 1 }],
            YAxes = [new Axis { MinLimit = 0, MaxLimit = 60, IsInverted = isInverted }],
            ExplicitDisposing = true
        };

        _ = chart.GetImage();

        var visual = ((LiveChartsCore.ISeries)series).Fetch(chart.CoreChart).Single().Context.Visual;

        Assert.IsTrue(up.GetGeometries(chart.CoreCanvas).Contains(visual), "the bullish candle should be in UpFill");
        Assert.IsFalse(down.GetGeometries(chart.CoreCanvas).Contains(visual), "the bullish candle should not be in DownFill");
    }
}
