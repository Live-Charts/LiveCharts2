using System.Linq;
using LiveChartsCore;
using LiveChartsCore.Drawing.Segments;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.SKCharts;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CoreTests.SeriesTests;

[TestClass]
public class EmptySeriesBoundsTests
{
    // A series with no values (yet) must not change how the other series of the chart are drawn.
    [TestMethod]
    [DataRow("line")]
    [DataRow("scatter")]
    [DataRow("stepline")]
    [DataRow("stackedarea")]
    public void EmptySeries_DoesNotMoveTheOtherSeries(string emptyKind)
    {
        ISeries empty = emptyKind switch
        {
            "line" => new LineSeries<double> { Values = [] },
            "scatter" => new ScatterSeries<double> { Values = [] },
            "stepline" => new StepLineSeries<double> { Values = [] },
            _ => new StackedAreaSeries<double> { Values = [] },
        };

        var alone = new LineSeries<double> { Values = [3, 7, 2, 9, 4] };
        var withEmpty = new LineSeries<double> { Values = [3, 7, 2, 9, 4] };

        var expected = Positions(alone);
        var actual = Positions(withEmpty, empty);

        Assert.AreEqual(expected, actual, $"adding an empty {emptyKind} series moved the line's points");
    }

    private static string Positions(LineSeries<double> line, params ISeries[] others)
    {
        var chart = new SKCartesianChart
        {
            Width = 400,
            Height = 400,
            Series = [line, .. others],
            XAxes = [new Axis()],
            YAxes = [new Axis()],
            ExplicitDisposing = true
        };

        _ = chart.GetImage();

        return string.Join(" ", ((ISeries)line).Fetch(chart.CoreChart).Select(p =>
        {
            var s = ((CubicSegmentVisualPoint)p.Context.AdditionalVisuals!).Segment;
            return $"({s.Xj:0.#}, {s.Yj:0.#})";
        }));
    }
}
