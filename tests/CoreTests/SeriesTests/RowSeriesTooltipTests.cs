using System.Linq;
using LiveChartsCore;
using LiveChartsCore.Kernel.Sketches;
using LiveChartsCore.Motion;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.SKCharts;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CoreTests.SeriesTests;

// In a row series the values are on the X axis and the categories on the Y axis, so the default
// tooltip must read the value from the X axis and the title from the Y axis.
[TestClass]
public class RowSeriesTooltipTests
{
    private static readonly string[] s_months = ["Jan", "Feb", "Mar"];

    private static (string? title, string? value) GetTooltip(ICartesianSeries series, Axis xAxis, Axis yAxis)
    {
        var chart = new SKCartesianChart
        {
            Width = 200,
            Height = 200,
            Series = [series],
            XAxes = [xAxis],
            YAxes = [yAxis],
        };

        var core = (CartesianChartEngine)chart.CoreChart;
        CoreMotionCanvas.DebugElapsedMilliseconds = 0;
        core.IsLoaded = true;
        core._isFirstDraw = true;
        core.Measure();

        var point = series.Fetch(core).ElementAt(1);
        return (series.GetSecondaryToolTipText(point), series.GetPrimaryToolTipText(point));
    }

    private static Axis Dollars() => new() { Labeler = v => $"${v}" };

    [TestMethod]
    public void Row_ReadsTheValueFromXAndTheTitleFromY() =>
        Assert.AreEqual(
            ("Feb", "$15"),
            GetTooltip(new RowSeries<double> { Values = [2, 15, 4] }, Dollars(), new Axis { Labels = s_months }));

    [TestMethod]
    public void StackedRow_ReadsTheValueFromXAndTheTitleFromY() =>
        Assert.AreEqual(
            ("Feb", "$15"),
            GetTooltip(new StackedRowSeries<double> { Values = [2, 15, 4] }, Dollars(), new Axis { Labels = s_months }));

    [TestMethod]
    public void Row_UsesTheLabelerOfTheYAxisInTheTitle() =>
        Assert.AreEqual(
            ("month 1", "15"),
            GetTooltip(new RowSeries<double> { Values = [2, 15, 4] }, new Axis(), new Axis { Labeler = v => $"month {v}" }));

    [TestMethod]
    public void Row_HasNoTitleWhenTheYAxisHasNoLabels() =>
        Assert.AreEqual(
            (LiveCharts.IgnoreToolTipLabel, "$15"),
            GetTooltip(new RowSeries<double> { Values = [2, 15, 4] }, Dollars(), new Axis()));

    [TestMethod]
    public void Row_FormattersTakePrecedence() =>
        Assert.AreEqual(
            ("title 1", "15 units"),
            GetTooltip(
                new RowSeries<double>
                {
                    Values = [2, 15, 4],
                    XToolTipLabelFormatter = p => $"title {p.Index}",
                    YToolTipLabelFormatter = p => $"{p.Coordinate.PrimaryValue} units"
                },
                Dollars(),
                new Axis { Labels = s_months }));

    [TestMethod]
    public void Column_ReadsTheValueFromYAndTheTitleFromX() =>
        Assert.AreEqual(
            ("Feb", "$15"),
            GetTooltip(new ColumnSeries<double> { Values = [2, 15, 4] }, new Axis { Labels = s_months }, Dollars()));
}
