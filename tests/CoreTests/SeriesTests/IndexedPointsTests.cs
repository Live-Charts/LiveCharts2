using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using CoreTests.CoreObjectsTests;
using LiveChartsCore;
using LiveChartsCore.Kernel;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.SKCharts;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CoreTests.SeriesTests;

// The points of a series whose items are not chart entities (a double[], models with a mapping) are kept by
// index, per view: they must follow the values through every change, and the same point (and so the same
// visual and its animations) must be reused while its index exists.
[TestClass]
public class IndexedPointsTests
{
    [TestMethod]
    public void PointsKeepTheirIdentityAcrossMeasures()
    {
        var series = new LineSeries<double> { Values = [1, 2, 3] };
        var chart = NewChart(series);

        _ = ChangingPaintTasks.DrawChart(chart);
        var first = Points(series, chart);
        _ = ChangingPaintTasks.DrawChart(chart);
        var second = Points(series, chart);

        AssertFollows(second, [1, 2, 3]);
        for (var i = 0; i < first.Length; i++)
            Assert.AreSame(first[i], second[i], $"the point at {i} was recreated");
        Assert.IsTrue(second.All(p => p.Context.Visual is not null));
    }

    [TestMethod]
    public void PointsFollowInsertsRemovesAndReplacements()
    {
        var values = new ObservableCollection<double> { 1, 2, 3 };
        var series = new LineSeries<double> { Values = values };
        var chart = NewChart(series);

        _ = ChangingPaintTasks.DrawChart(chart);
        AssertFollows(Points(series, chart), [1, 2, 3]);

        values.Insert(0, 10);
        _ = ChangingPaintTasks.DrawChart(chart);
        AssertFollows(Points(series, chart), [10, 1, 2, 3]);

        values.RemoveAt(2);
        _ = ChangingPaintTasks.DrawChart(chart);
        AssertFollows(Points(series, chart), [10, 1, 3]);

        values[1] = 20;
        _ = ChangingPaintTasks.DrawChart(chart);
        AssertFollows(Points(series, chart), [10, 20, 3]);

        values.Clear();
        _ = ChangingPaintTasks.DrawChart(chart);
        Assert.AreEqual(0, Points(series, chart).Length);

        values.Add(5);
        values.Add(6);
        _ = ChangingPaintTasks.DrawChart(chart);
        AssertFollows(Points(series, chart), [5, 6]);
    }

    [TestMethod]
    public void ReassignedValuesAreFetched()
    {
        var series = new LineSeries<double> { Values = new List<double> { 1, 2, 3 } };
        var chart = NewChart(series);
        _ = ChangingPaintTasks.DrawChart(chart);

        series.Values = new double[] { 7, 8 };
        _ = ChangingPaintTasks.DrawChart(chart);

        AssertFollows(Points(series, chart), [7, 8]);
    }

    [TestMethod]
    public void NullValuesAreGaps()
    {
        var values = new ObservableCollection<double?> { 1, null, 3 };
        var series = new LineSeries<double?> { Values = values };
        var chart = NewChart(series);

        _ = ChangingPaintTasks.DrawChart(chart);
        var points = Points(series, chart);
        Assert.AreEqual(3, points.Length);
        Assert.IsTrue(points[1].IsEmpty);
        Assert.AreEqual(3, points[2].Coordinate.PrimaryValue);
        Assert.AreEqual(2, points[2].Index);

        values[1] = 2;
        _ = ChangingPaintTasks.DrawChart(chart);
        AssertFollows(Points(series, chart), [1, 2, 3]);
    }

    [TestMethod]
    public void MappedModelsFollowTheirValues()
    {
        var values = new ObservableCollection<Model> { new(1), new(2) };
        var series = new LineSeries<Model> { Values = values, Mapping = (m, i) => new(i, m.Value) };
        var chart = NewChart(series);

        _ = ChangingPaintTasks.DrawChart(chart);
        var points = Points(series, chart);
        AssertFollows(points, [1, 2]);
        Assert.AreSame(values[1], points[1].Context.DataSource);

        values.Insert(1, new(5));
        _ = ChangingPaintTasks.DrawChart(chart);
        points = Points(series, chart);
        AssertFollows(points, [1, 5, 2]);
        Assert.AreSame(values[1], points[1].Context.DataSource);
    }

    // Several charts can show the same series instance, and the docs recommend giving charts the object their
    // data changes lock as SyncContext, so charts can share one: each chart still gets its own points.
    [TestMethod]
    public void ChartsSharingASeriesAndASyncContextGetTheirOwnPoints()
    {
        var sync = new object();
        var series = new LineSeries<double> { Values = [1, 2, 3] };
        var a = NewChart(series);
        var b = NewChart(series);
        a.SyncContext = sync;
        b.SyncContext = sync;

        _ = ChangingPaintTasks.DrawChart(a);
        _ = ChangingPaintTasks.DrawChart(b);
        var pointsA = Points(series, a);
        var pointsB = Points(series, b);

        AssertFollows(pointsA, [1, 2, 3]);
        AssertFollows(pointsB, [1, 2, 3]);
        Assert.IsTrue(pointsA.All(p => p.Context.Chart == a));
        Assert.IsTrue(pointsB.All(p => p.Context.Chart == b));
        for (var i = 0; i < pointsA.Length; i++)
            Assert.AreNotSame(pointsA[i].Context.Visual, pointsB[i].Context.Visual);
    }

    // The points belong to the chart, not to its SyncContext: changing it must not recreate every point (which
    // restarted their animations and left the old points behind).
    [TestMethod]
    public void ChangingTheSyncContextKeepsThePoints()
    {
        var series = new LineSeries<double> { Values = [1, 2, 3] };
        var chart = NewChart(series);
        _ = ChangingPaintTasks.DrawChart(chart);
        var before = Points(series, chart);

        chart.SyncContext = new object();
        _ = ChangingPaintTasks.DrawChart(chart);
        var after = Points(series, chart);

        AssertFollows(after, [1, 2, 3]);
        for (var i = 0; i < before.Length; i++)
            Assert.AreSame(before[i], after[i], $"the point at {i} was recreated");
    }

    private static ChartPoint[] Points(ISeries series, SKCartesianChart chart) =>
        [.. series.Fetch(chart.CoreChart)];

    private static void AssertFollows(ChartPoint[] points, double[] expected)
    {
        Assert.AreEqual(expected.Length, points.Length);
        for (var i = 0; i < expected.Length; i++)
        {
            Assert.AreEqual(i, points[i].Index, $"index of the point at {i}");
            Assert.AreEqual(i, points[i].Coordinate.SecondaryValue, $"x of the point at {i}");
            Assert.AreEqual(expected[i], points[i].Coordinate.PrimaryValue, $"y of the point at {i}");
        }
    }

    private static SKCartesianChart NewChart(ISeries series) => new()
    {
        Series = [series],
        XAxes = [new Axis()],
        YAxes = [new Axis()],
    };

    private class Model(double value)
    {
        public double Value { get; } = value;
    }
}
