using System;
using System.Linq;
using LiveChartsCore;
using LiveChartsCore.Defaults;
using LiveChartsCore.Drawing;
using LiveChartsCore.Kernel;
using LiveChartsCore.Kernel.Drawing;
using LiveChartsCore.Kernel.Sketches;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using LiveChartsCore.SkiaSharpView.SKCharts;
using LiveChartsCore.VisualStates;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SkiaSharp;

namespace CoreTests.ChartTests;

// A series reads the scale its "Hover" state gives its markers once per measure: every point's hover area must
// still use it, and a scale changed between two measures must reach every point on the next one.
[TestClass]
public class MarkerHoverScaleTests
{
    private const float Size = 12;
    private const float Stroke = 4;

    [TestMethod]
    [DataRow("line")]
    [DataRow("step")]
    [DataRow("scatter")]
    [DataRow("polar")]
    public void EveryMarkerUsesTheSeriesHoverScale(string kind)
    {
        var (chart, core, series) = Build(kind);
        _ = series.HasState("Hover", Scale(1.35f, 1.8f));

        _ = chart.GetImage();

        AssertEveryRadius(core, series, 1.35f, 1.8f, kind);
    }

    [TestMethod]
    [DataRow("line")]
    [DataRow("step")]
    [DataRow("scatter")]
    [DataRow("polar")]
    public void AHoverScaleChangedBetweenMeasuresReachesEveryMarker(string kind)
    {
        var (chart, core, series) = Build(kind);
        _ = series.HasState("Hover", Scale(1.35f, 1.35f));
        _ = chart.GetImage();

        _ = series.HasState("Hover", Scale(2f, 0.5f));
        _ = chart.GetImage();

        AssertEveryRadius(core, series, 2f, 0.5f, kind);
    }

    private static (string, object)[] Scale(float x, float y) =>
        [("ScaleTransform", new LvcPoint(x, y))];

    private static void AssertEveryRadius(Chart core, ISeries series, float scaleX, float scaleY, string kind)
    {
        var areas = series.Fetch(core).Select(p => (MarkerHoverArea)p.Context.HoverArea!).ToArray();
        var expectedX = (Size + Stroke) * 0.5f * scaleX;
        var expectedY = (Size + Stroke) * 0.5f * scaleY;

        Assert.AreEqual(5, areas.Length);
        foreach (var area in areas)
        {
            Assert.AreEqual(expectedX, area.RadiusX, 0.01, $"{kind}: RadiusX");
            Assert.AreEqual(expectedY, area.RadiusY, 0.01, $"{kind}: RadiusY");
        }
    }

    private static (InMemorySkiaSharpChart, Chart, ISeries) Build(string kind)
    {
        var marker = new SolidColorPaint(SKColors.Blue, Stroke);
        double[] values = [2, 1, 3, 2, 1];

        if (kind == "polar")
        {
            var polar = new PolarLineSeries<double>
            {
                Values = values, GeometrySize = Size, GeometryStroke = marker, GeometryFill = null, Fill = null
            };
            var polarChart = new SKPolarChart
            {
                Width = 300, Height = 300, Series = [polar],
                AngleAxes = [new PolarAxis { IsVisible = false }],
                RadiusAxes = [new PolarAxis { IsVisible = false, MinLimit = 0, MaxLimit = 4 }],
                ExplicitDisposing = true
            };

            return (polarChart, polarChart.CoreChart, polar);
        }

        ISeries series = kind switch
        {
            "line" => new LineSeries<double>
            {
                Values = values, GeometrySize = Size, GeometryStroke = marker, GeometryFill = null, Fill = null
            },
            "step" => new StepLineSeries<double>
            {
                Values = values, GeometrySize = Size, GeometryStroke = marker, GeometryFill = null, Fill = null
            },
            "scatter" => new ScatterSeries<ObservablePoint>
            {
                Values = values.Select((v, i) => new ObservablePoint(i, v)).ToArray(),
                GeometrySize = Size, Stroke = marker, Fill = null
            },
            _ => throw new ArgumentException(kind)
        };

        var chart = new SKCartesianChart
        {
            Width = 300, Height = 300, Series = [series],
            XAxes = [new Axis { IsVisible = false, MinLimit = -1, MaxLimit = 5 }],
            YAxes = [new Axis { IsVisible = false, MinLimit = 0, MaxLimit = 4 }],
            ExplicitDisposing = true
        };

        return (chart, chart.CoreChart, series);
    }
}
