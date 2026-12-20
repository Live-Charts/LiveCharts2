using System;
using System.Collections.Generic;
using System.Linq;
using CoreTests.CoreObjectsTests;
using LiveChartsCore;
using LiveChartsCore.Kernel;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Drawing.Geometries;
using LiveChartsCore.SkiaSharpView.SKCharts;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CoreTests.OtherTests;

[TestClass]
public class DataSourceBoxingTests
{
#if NET5_0_OR_GREATER // GC.GetAllocatedBytesForCurrentThread is not in .NET Framework
    // The data factory sets every point's DataSource on every fetch; for value type items (a double[]) that boxed
    // each value, once per point per fetch. A measure of 10,000 doubles must not allocate a box per point.
    [TestMethod]
    public void AMeasureOfValueTypeItemsDoesNotBoxThem()
    {
        const int count = 10_000;
        var values = new double[count];
        for (var i = 0; i < count; i++) values[i] = Math.Sin(i * 0.05);

        var series = new LineSeries<double> { Values = values, GeometrySize = 0 };
        var chart = NewChart(series);
        _ = ChangingPaintTasks.DrawChart(chart);

        // the first measure creates the points; the next ones reuse them
        chart.CoreChart.Measure();

        var before = GC.GetAllocatedBytesForCurrentThread();
        chart.CoreChart.Measure();
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        // a box per point is 24 bytes on 64 bit, about 240 KB per fetch of 10,000 points
        Assert.IsTrue(allocated < count * 24 / 4,
            $"a measure of {count} doubles allocated {allocated:N0} bytes");
    }
#endif

    [TestMethod]
    public void DataSourceReturnsAValueTypeItem()
    {
        var values = new double[] { 1, 2, 3 };
        var series = new LineSeries<double> { Values = values };
        var chart = NewChart(series);
        _ = ChangingPaintTasks.DrawChart(chart);

        CollectionAssert.AreEqual(
            new object[] { 1d, 2d, 3d },
            ((ISeries)series).Fetch(chart.CoreChart).Select(p => p.Context.DataSource).ToArray());

        // the next fetch sees the new value of a changed item
        values[1] = 20;
        _ = ChangingPaintTasks.DrawChart(chart);

        var points = ((ISeries)series).Fetch(chart.CoreChart).ToArray();
        CollectionAssert.AreEqual(new object[] { 1d, 20d, 3d }, points.Select(p => p.Context.DataSource).ToArray());
        Assert.AreEqual(20d, new ChartPoint<double, CircleGeometry, LabelGeometry>(points[1]).Model);
    }

    [TestMethod]
    public void DataSourceReturnsTheSameReferenceTypeItem()
    {
        var cities = new List<City> { new(10), new(20), new(30) };
        var series = new LineSeries<City> { Values = cities, Mapping = (city, index) => new(index, city.Population) };
        var chart = NewChart(series);
        var models = new List<City?>();
        series.PointMeasured += p => models.Add(p.Model);

        _ = ChangingPaintTasks.DrawChart(chart);

        var points = ((ISeries)series).Fetch(chart.CoreChart).ToArray();
        for (var i = 0; i < cities.Count; i++)
        {
            Assert.AreSame(cities[i], points[i].Context.DataSource);
            Assert.AreSame(cities[i], models[i]);
        }
    }

    private static SKCartesianChart NewChart(ISeries series) => new()
    {
        Width = 600,
        Height = 400,
        Series = [series],
        XAxes = [new Axis()],
        YAxes = [new Axis()],
    };

    private class City(double population)
    {
        public double Population { get; } = population;
    }
}
