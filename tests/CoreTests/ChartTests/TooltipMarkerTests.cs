// The MIT License(MIT)
//
// Copyright(c) 2021 Alberto Rodriguez Orozco & LiveCharts Contributors
//
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
//
// The above copyright notice and this permission notice shall be included in all
// copies or substantial portions of the Software.
//
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
// SOFTWARE.


using System;
using System.Linq;
using LiveChartsCore;
using LiveChartsCore.Defaults;
using LiveChartsCore.Drawing;
using LiveChartsCore.Kernel;
using LiveChartsCore.Kernel.Drawing;
using LiveChartsCore.Kernel.Sketches;
using LiveChartsCore.Measure;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using LiveChartsCore.SkiaSharpView.SKCharts;
using LiveChartsCore.VisualStates;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SkiaSharp;

namespace CoreTests.ChartTests;

// The arrow of a tooltip pointed at the top of a marker's box, the stroke and the hover scale were not counted, so
// it sat inside the ring of a hovered marker; a tooltip on the bottom, left or right covered the marker.
[TestClass]
public class TooltipMarkerTests
{
    // the default look of a line: a 12px marker, a 4px stroke, scaled to 1.35 while hovered.
    private const float Size = 12;
    private const float Stroke = 4;
    private const float HoverScale = 1.35f;
    private const float Edge = (Size + Stroke) * 0.5f * HoverScale; // 10.8px from the center

    [TestMethod]
    [DataRow("line", TooltipPosition.Top)]
    [DataRow("line", TooltipPosition.Bottom)]
    [DataRow("line", TooltipPosition.Left)]
    [DataRow("line", TooltipPosition.Right)]
    [DataRow("line", TooltipPosition.Auto)]
    [DataRow("step", TooltipPosition.Top)]
    [DataRow("step", TooltipPosition.Bottom)]
    [DataRow("step", TooltipPosition.Left)]
    [DataRow("step", TooltipPosition.Right)]
    [DataRow("scatter", TooltipPosition.Top)]
    [DataRow("scatter", TooltipPosition.Bottom)]
    [DataRow("scatter", TooltipPosition.Left)]
    [DataRow("scatter", TooltipPosition.Right)]
    [DataRow("polar", TooltipPosition.Top)]
    [DataRow("polar", TooltipPosition.Bottom)]
    [DataRow("polar", TooltipPosition.Left)]
    [DataRow("polar", TooltipPosition.Right)]
    public void TheArrowPointsAtTheEdgeOfTheHoveredMarker(string kind, TooltipPosition position)
    {
        var (chart, core, series, tooltip) = Build(kind, 2, position);

        var (center, tip, placement) = Hover(chart, core, series, tooltip);

        AssertTouchesTheEdge(center, tip, placement, kind, position);
    }

    [TestMethod]
    [DataRow(4d, TooltipPosition.Top)]    // no room above the highest point, the tooltip goes below it
    [DataRow(4d, TooltipPosition.Auto)]
    [DataRow(0d, TooltipPosition.Bottom)] // no room below the lowest point, the tooltip goes above it
    public void ATooltipThatDoesNotFitGoesPastTheMarker(double value, TooltipPosition position)
    {
        var (chart, core, series, tooltip) = Build("line", value, position);

        var (center, tip, placement) = Hover(chart, core, series, tooltip);

        Assert.AreNotEqual(
            position == TooltipPosition.Bottom ? PopUpPlacement.Bottom : PopUpPlacement.Top, placement,
            "the tooltip was expected on the other side");
        AssertTouchesTheEdge(center, tip, placement, "line", position);
    }

    [TestMethod]
    [DataRow(4d, 3.5d, TooltipPosition.Top)]    // no room above the markers, the tooltip goes below all of them
    [DataRow(0d, 0.5d, TooltipPosition.Bottom)] // no room below the markers, the tooltip goes above all of them
    public void ASharedTooltipThatDoesNotFitGoesPastEveryMarker(double first, double second, TooltipPosition position)
    {
        var tooltip = new SKDefaultTooltip { Easing = null };
        var hover = new (string, object)[] { ("ScaleTransform", new LvcPoint(HoverScale, HoverScale)) };

        LineSeries<double> Line(double value)
        {
            var line = new LineSeries<double>
            {
                Values = [2, 2, value, 2, 2],
                GeometrySize = Size,
                GeometryStroke = new SolidColorPaint(SKColors.Blue, Stroke),
                GeometryFill = null,
                Fill = null
            };
            _ = line.HasState("Hover", hover);
            return line;
        }

        var series = new[] { Line(first), Line(second) };
        var chart = new SKCartesianChart
        {
            Width = 300, Height = 300, Tooltip = tooltip, TooltipPosition = position, Series = series,
            XAxes = [new Axis { IsVisible = false, MinLimit = -1, MaxLimit = 5 }],
            YAxes = [new Axis { IsVisible = false, MinLimit = 0, MaxLimit = 4 }],
            ExplicitDisposing = true
        };
        var core = chart.CoreChart;

        _ = chart.GetImage();

        // both points share the tooltip, it is opened over the middle of them.
        var centers = series
            .Select(x => (RectangleHoverArea)((ISeries)x).Fetch(core).ElementAt(2).Context.HoverArea!)
            .Select(a => new LvcPoint(a.X + a.Width * 0.5f, a.Y + a.Height * 0.5f))
            .ToArray();

        core._isPointerIn = true;
        core._isToolTipOpen = true;
        core._pointerPosition = new LvcPoint(centers[0].X, (centers[0].Y + centers[1].Y) * 0.5f);
        _ = chart.GetImage();

        var size = tooltip.Measure();
        var placement = core.AutoToolTipsInfo.ToolTipPlacement;

        if (position == TooltipPosition.Top)
        {
            var lowestBottom = centers.Max(c => c.Y) + Edge;
            Assert.AreEqual(PopUpPlacement.Bottom, placement, "the tooltip was expected below the markers");
            Assert.AreEqual(lowestBottom, tooltip.Y, 0.5, "the tooltip covers a marker");
        }
        else
        {
            var highestTop = centers.Min(c => c.Y) - Edge;
            Assert.AreEqual(PopUpPlacement.Top, placement, "the tooltip was expected above the markers");
            Assert.AreEqual(highestTop, tooltip.Y + size.Height, 0.5, "the tooltip covers a marker");
        }
    }

    private static (InMemorySkiaSharpChart, Chart, ISeries, SKDefaultTooltip) Build(
        string kind, double value, TooltipPosition position)
    {
        var tooltip = new SKDefaultTooltip { Easing = null };
        var marker = new SolidColorPaint(SKColors.Blue, Stroke);
        var hover = new (string, object)[] { ("ScaleTransform", new LvcPoint(HoverScale, HoverScale)) };
        double[] values = [2, 2, value, 2, 2];

        if (kind == "polar")
        {
            var polar = new PolarLineSeries<double>
            {
                Values = values, GeometrySize = Size, GeometryStroke = marker, GeometryFill = null, Fill = null
            };
            _ = polar.HasState("Hover", hover);

            var polarChart = new SKPolarChart
            {
                Width = 300, Height = 300, Tooltip = tooltip, TooltipPosition = position, Series = [polar],
                AngleAxes = [new PolarAxis { IsVisible = false }],
                RadiusAxes = [new PolarAxis { IsVisible = false, MinLimit = 0, MaxLimit = 4 }],
                ExplicitDisposing = true
            };

            return (polarChart, polarChart.CoreChart, polar, tooltip);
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
        _ = series.HasState("Hover", hover);

        var chart = new SKCartesianChart
        {
            Width = 300, Height = 300, Tooltip = tooltip, TooltipPosition = position, Series = [series],
            XAxes = [new Axis { IsVisible = false, MinLimit = -1, MaxLimit = 5 }],
            YAxes = [new Axis { IsVisible = false, MinLimit = 0, MaxLimit = 4 }],
            ExplicitDisposing = true
        };

        return (chart, chart.CoreChart, series, tooltip);
    }

    // hovers the middle point, returns its center, the location of the arrow tip and the side of the tooltip.
    private static (LvcPoint, LvcPoint, PopUpPlacement) Hover(
        InMemorySkiaSharpChart chart, Chart core, ISeries series, SKDefaultTooltip tooltip)
    {
        _ = chart.GetImage();

        var area = (RectangleHoverArea)series.Fetch(core).ElementAt(2).Context.HoverArea!;
        var center = new LvcPoint(area.X + area.Width * 0.5f, area.Y + area.Height * 0.5f);

        core._isPointerIn = true;
        core._isToolTipOpen = true;
        core._pointerPosition = center;
        _ = chart.GetImage();

        var size = tooltip.Measure();
        var placement = core.AutoToolTipsInfo.ToolTipPlacement;
        var tip = placement switch
        {
            PopUpPlacement.Top => new LvcPoint(tooltip.X + size.Width * 0.5f, tooltip.Y + size.Height),
            PopUpPlacement.Bottom => new LvcPoint(tooltip.X + size.Width * 0.5f, tooltip.Y),
            PopUpPlacement.Left => new LvcPoint(tooltip.X + size.Width, tooltip.Y + size.Height * 0.5f),
            PopUpPlacement.Right => new LvcPoint(tooltip.X, tooltip.Y + size.Height * 0.5f),
            _ => throw new InvalidOperationException()
        };

        return (center, tip, placement);
    }

    private static void AssertTouchesTheEdge(
        LvcPoint center, LvcPoint tip, PopUpPlacement placement, string kind, TooltipPosition position)
    {
        // where the arrow tip should be: on the edge of the hovered marker, on the side of the tooltip.
        var expected = placement switch
        {
            PopUpPlacement.Top => new LvcPoint(center.X, center.Y - Edge),
            PopUpPlacement.Bottom => new LvcPoint(center.X, center.Y + Edge),
            PopUpPlacement.Left => new LvcPoint(center.X - Edge, center.Y),
            PopUpPlacement.Right => new LvcPoint(center.X + Edge, center.Y),
            _ => throw new InvalidOperationException()
        };

        Assert.IsTrue(
            Math.Abs(tip.X - expected.X) < 0.5 && Math.Abs(tip.Y - expected.Y) < 0.5,
            $"{kind}, {position}: the arrow of a tooltip on the {placement} is at ({tip.X:0.0}, {tip.Y:0.0}), " +
            $"the edge of the marker at ({expected.X:0.0}, {expected.Y:0.0}).");
    }
}
