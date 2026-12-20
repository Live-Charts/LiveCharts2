using System.Linq;
using CoreTests.CoreObjectsTests;
using LiveChartsCore;
using LiveChartsCore.Defaults;
using LiveChartsCore.Kernel;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Drawing.Geometries;
using LiveChartsCore.SkiaSharpView.Painting;
using LiveChartsCore.SkiaSharpView.SKCharts;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SkiaSharp;

namespace CoreTests.OtherTests;

[TestClass]
public class MeasureFetchTests
{
    // The bounds pass and the series' Invalidate both fetch the points of a measure; the values are mapped once.
    [TestMethod]
    public void AMeasureMapsEachValueOnce()
    {
        var mapped = 0;
        var series = new LineSeries<double>
        {
            Values = [1, 2, 3, 4, 5],
            Mapping = (value, index) =>
            {
                mapped++;
                return new Coordinate(index, value);
            }
        };
        var chart = NewChart(series);

        Measure(chart);
        Assert.AreEqual(5, mapped, "the first measure");

        mapped = 0;
        Measure(chart);
        Assert.AreEqual(5, mapped, "the next measure");
    }

    // A fetch outside a measure maps the values again, so a value changed after the measure is read.
    [TestMethod]
    public void AFetchAfterTheMeasureReadsTheCurrentValues()
    {
        double[] values = [1, 2, 3];
        var series = new LineSeries<double> { Values = values };
        var chart = NewChart(series);

        Measure(chart);
        values[1] = 100;

        var points = Fetch(series, chart);
        Assert.AreEqual(100, points[1].Coordinate.PrimaryValue);
    }

    // The points the series draws come from the values of the current measure.
    [TestMethod]
    public void AValueChangedBetweenMeasuresIsDrawn()
    {
        double[] values = [1, 2, 3];
        var series = new LineSeries<double> { Values = values };
        var chart = NewChart(series);

        _ = ChangingPaintTasks.DrawChart(chart);
        var before = Visual(series, chart, 1).Y;

        values[1] = 100;
        _ = ChangingPaintTasks.DrawChart(chart);
        var after = Visual(series, chart, 1).Y;

        Assert.IsTrue(after < before, $"the point should move up: {before} -> {after}");
    }

    // Two charts with the same values each get the points of their own view.
    [TestMethod]
    public void TwoChartsWithTheSameValuesGetTheirOwnPoints()
    {
        ObservableValue[] values = [new(1), new(2), new(3)];
        var a = new LineSeries<ObservableValue> { Values = values };
        var b = new LineSeries<ObservableValue> { Values = values };
        var chartA = NewChart(a);
        var chartB = NewChart(b);

        Measure(chartA);
        Measure(chartB);

        var pointsA = Fetch(a, chartA);
        var pointsB = Fetch(b, chartB);
        Assert.IsTrue(pointsA.All(p => p.Context.Chart == chartA));
        Assert.IsTrue(pointsB.All(p => p.Context.Chart == chartB));
        Assert.IsTrue(pointsA.All(p => p.Context.Visual is not null));
        Assert.IsTrue(pointsB.All(p => p.Context.Visual is not null));
    }

    // An entity used by two series of one chart moves its point to the series that fetched it last; each series
    // still draws its own marker for every value.
    [TestMethod]
    public void TwoSeriesThatShareEntitiesDrawAllTheirMarkers()
    {
        ObservableValue[] values = [new(1), new(2), new(3)];
        var strokeA = new SolidColorPaint(SKColors.Red);
        var strokeB = new SolidColorPaint(SKColors.Blue);
        var a = new LineSeries<ObservableValue> { Values = values, GeometryStroke = strokeA };
        var b = new LineSeries<ObservableValue> { Values = values, GeometryStroke = strokeB };
        var chart = new SKCartesianChart
        {
            Series = [a, b],
            XAxes = [new Axis()],
            YAxes = [new Axis()],
        };

        Measure(chart);

        var canvas = chart.CoreChart.Canvas;
        var markersA = strokeA.GetGeometries(canvas).ToArray();
        var markersB = strokeB.GetGeometries(canvas).ToArray();
        Assert.AreEqual(3, markersA.Length, "the first series' markers");
        Assert.AreEqual(3, markersB.Length, "the second series' markers");
        Assert.IsFalse(markersA.Intersect(markersB).Any(), "the two series share marker geometries");
    }

    private static void Measure(SKCartesianChart chart)
    {
        chart.CoreChart.IsLoaded = true;
        chart.CoreChart.Measure();
    }

    private static ChartPoint[] Fetch(ISeries series, SKCartesianChart chart) => [.. series.Fetch(chart.CoreChart)];

    private static CircleGeometry Visual(ISeries series, SKCartesianChart chart, int index) =>
        (CircleGeometry)Fetch(series, chart)[index].Context.Visual!;

    private static SKCartesianChart NewChart(ISeries series) => new()
    {
        Series = [series],
        XAxes = [new Axis()],
        YAxes = [new Axis()],
    };
}
