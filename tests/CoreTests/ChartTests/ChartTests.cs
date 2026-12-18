using System.Threading;
using System.Threading.Tasks;
using CoreTests.CoreObjectsTests;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.SKCharts;
using LiveChartsCore.SkiaSharpView.VisualElements;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CoreTests.ChartTests;

[TestClass]
public class ChartTests
{
    // based on https://github.com/beto-rodriguez/LiveCharts2/issues/1422

    // in theory LiveCharts properties should never be null, but we can't control the user input
    // specially on this case where DataContext could be null

    [TestMethod]
    public void CartesianShouldHandleNullParams()
    {
        // we are testing the properties defined on LiveChartsCore/Kernel/Sketches/ICartesianChartView.cs

        var chart = new SKCartesianChart
        {
            Width = 1000,
            Height = 1000,
            XAxes = null,
            YAxes = null,
            Sections = null,
            Series = null,
            DrawMarginFrame = null,
            VisualElements = null
        };

        var image = chart.GetImage();

        Assert.IsTrue(image is not null);
    }

    [TestMethod]
    public void PieShouldHandleNullParams()
    {
        // we are testing the properties defined on LiveChartsCore/Kernel/Sketches/IPieChartView.cs

        var chart = new SKPieChart
        {
            Width = 1000,
            Height = 1000,
            Series = null,
            VisualElements = null
        };

        var image = chart.GetImage();

        Assert.IsTrue(image is not null);
    }

    [TestMethod]
    public void PieShouldResizeAngularTicks()
    {
        // https://github.com/Live-Charts/LiveCharts2/issues/2012

        var needle = new NeedleVisual { Value = 45 };
        var ticks = new AngularTicksVisual
        {
            Labeler = value => value.ToString("N1"),
            LabelsSize = 16,
            LabelsOuterOffset = 15,
            OuterOffset = 65,
            TicksLength = 20
        };

        var chart = new SKPieChart
        {
            Width = 1000,
            Height = 1000,
            MaxAngle = 270,
            MinValue = 0,
            MaxValue = 100,
            Series = [],
            VisualElements = [needle, ticks]
        };

        _ = chart.GetImage();
        chart.MaxValue = 10;
        _ = chart.GetImage();
    }

    [TestMethod]
    public void PolarShouldHandleNullParams()
    {
        // we are testing the properties defined on LiveChartsCore/Kernel/Sketches/IPolarChartView.cs

        var chart = new SKPolarChart
        {
            Width = 1000,
            Height = 1000,
            Series = null,
            AngleAxes = null,
            RadiusAxes = null,
            VisualElements = null
        };

        var image = chart.GetImage();

        Assert.IsTrue(image is not null);
    }

    [TestMethod]
    public void PolarWithoutAxesKeepsItsDefaultAxes()
    {
        // a polar chart without axes measures with default axes; a new pair per measure was themed again and
        // rebuilt its separators and labels, which then never animated.
        var chart = new SKPolarChart
        {
            Width = 600,
            Height = 600,
            Series = [new PolarLineSeries<int>([1, 2, 3])]
        };

        _ = ChangingPaintTasks.DrawChart(chart);
        var engine = (PolarChartEngine)chart.CoreChart;
        var angleAxis = engine.AngleAxes[0];
        var radiusAxis = engine.RadiusAxes[0];
        var labelsPaint = angleAxis.LabelsPaint;

        _ = ChangingPaintTasks.DrawChart(chart);

        Assert.AreSame(angleAxis, engine.AngleAxes[0]);
        Assert.AreSame(radiusAxis, engine.RadiusAxes[0]);
        Assert.AreSame(labelsPaint, engine.AngleAxes[0].LabelsPaint);
    }

    [TestMethod]
    public async Task PolarDefaultAxisChangeUpdatesTheChart()
    {
        // the default axes are kept between measures, a change to one must update the chart, as a change to a
        // cartesian default axis does
        var chart = new SKPolarChart
        {
            Width = 600,
            Height = 600,
            Series = [new PolarLineSeries<int>([1, 2, 3])]
        };

        _ = ChangingPaintTasks.DrawChart(chart);
        var engine = (PolarChartEngine)chart.CoreChart;

        // an in-memory chart does not update by itself, a chart in a view does
        chart.AutoUpdateEnabled = true;

        var measures = 0;
        engine.Measuring += _ => Interlocked.Increment(ref measures);

        // an update the first draw left pending is not the one this test waits for
        await Task.Delay(300);

        _ = Interlocked.Exchange(ref measures, 0);
        engine.AngleAxes[0].LabelsRotation = 30;
        Assert.IsTrue(await MeasuredWithin(() => measures, 2000), "changing the angle axis did not update the chart");

        _ = Interlocked.Exchange(ref measures, 0);
        engine.RadiusAxes[0].LabelsRotation = 30;
        Assert.IsTrue(await MeasuredWithin(() => measures, 2000), "changing the radius axis did not update the chart");
    }

    private static async Task<bool> MeasuredWithin(System.Func<int> measures, int milliseconds)
    {
        for (var waited = 0; waited < milliseconds; waited += 20)
        {
            if (measures() > 0) return true;
            await Task.Delay(20);
        }
        return measures() > 0;
    }

    [TestMethod]
    public void MapShouldHandleNullParams()
    {
        // we are testing the properties defined on LiveChartsCore/Kernel/Sketches/IGeoMapView.cs

        var chart = new SKGeoMap
        {
            Width = 1000,
            Height = 1000,
            Series = null,
        };

        var image = chart.GetImage();

        Assert.IsTrue(image is not null);
    }

    // https://github.com/Live-Charts/LiveCharts2/issues/2182
    // Chart.Load() must short-circuit when the host reports designer mode,
    // otherwise the theme initializer JIT-loads SkiaSharp paint types and the
    // .NET Framework WinForms designer host crashes on strong-name binding.
    [TestMethod]
    public void DesignerModeShortCircuitsLoad()
    {
        var chart = new DesignerSKCartesianChart();

        Assert.IsFalse(
            chart.CoreChart.IsLoaded,
            "Chart.Load() ran in designer mode — the theme initializer would " +
            "JIT-load SkiaSharp and crash the WinForms designer host (#2182).");
    }

    private sealed class DesignerSKCartesianChart : SKCartesianChart
    {
        protected override bool IsDesignerMode => true;
    }
}
