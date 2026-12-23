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

using System.Linq;
using LiveChartsCore.Defaults;
using LiveChartsCore.Drawing;
using LiveChartsCore.Kernel;
using LiveChartsCore.Kernel.Drawing;
using LiveChartsCore.Kernel.Events;
using LiveChartsCore.Measure;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.SKCharts;
using LiveChartsCore.VisualElements;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CoreTests.CoreObjectsTests;

// When two points are at the same distance the first one wins, so the tooltip and the pointer events
// do not depend on how the closest point is searched.
[TestClass]
public class ClosestPointTests
{
    [TestMethod]
    public void TheClosestPointIsFound()
    {
        ChartPoint[] points = [PointAt(5), PointAt(2), PointAt(9)];
        Assert.AreSame(points[1], points.FindClosestTo(new LvcPoint(0, 0)));
    }

    [TestMethod]
    public void OnATieTheFirstPointWins()
    {
        ChartPoint[] points = [PointAt(5), PointAt(2), PointAt(2), PointAt(2)];
        Assert.AreSame(points[1], points.FindClosestTo(new LvcPoint(0, 0)));
    }

    [TestMethod]
    public void WithoutPointsThereIsNoClosest() =>
        Assert.IsNull(Enumerable.Empty<ChartPoint>().FindClosestTo(new LvcPoint(0, 0)));

    [TestMethod]
    [DataRow("line", FindingStrategy.ExactMatchTakeClosest)]
    [DataRow("line", FindingStrategy.CompareAllTakeClosest)]
    [DataRow("step", FindingStrategy.ExactMatchTakeClosest)]
    [DataRow("step", FindingStrategy.CompareOnlyXTakeClosest)]
    [DataRow("scatter", FindingStrategy.CompareAllTakeClosest)]
    public void OnATieTheSeriesReturnsItsFirstPoint(string kind, FindingStrategy strategy)
    {
        // the first two points are at the same place
        ObservablePoint[] values = [new(1, 1), new(1, 1), new(2, 2)];

        ISeriesWithPoints(kind, values, out var chart, out var center);

        var hits = chart.GetPointsAt(new(center.X, center.Y), strategy).ToArray();

        Assert.AreEqual(1, hits.Length);
        Assert.AreSame(values[0], hits[0].Context.DataSource);
    }

    [TestMethod]
    public void OnATieTheFirstVisualElementWins()
    {
        IInteractable[] visuals = [new Box(50), new Box(10), new Box(10)];
        var args = new VisualElementsEventArgs(null!, visuals, new LvcPoint(0, 0));

        Assert.AreSame(visuals[1], args.ClosestToPointerVisualElement);
    }

    private static void ISeriesWithPoints(
        string kind, ObservablePoint[] values, out SKCartesianChart chart, out LvcPoint center)
    {
        LiveChartsCore.ISeries series = kind switch
        {
            "line" => new LineSeries<ObservablePoint> { Values = values, GeometrySize = 30 },
            "step" => new StepLineSeries<ObservablePoint> { Values = values, GeometrySize = 30 },
            _ => new ScatterSeries<ObservablePoint> { Values = values, GeometrySize = 30 }
        };

        chart = new SKCartesianChart { Width = 400, Height = 400, Series = [series] };
        _ = chart.GetImage();

        var area = (RectangleHoverArea)series.Fetch(chart.CoreChart).First().Context.HoverArea!;
        center = new LvcPoint(area.X + area.Width * 0.5f, area.Y + area.Height * 0.5f);
    }

    private static ChartPoint PointAt(double distance) => new(null!, new object(), new FixedDistance(distance));

    private class FixedDistance(double distance) : HoverArea
    {
        public override double DistanceTo(LvcPoint point, FindingStrategy strategy) => distance;
        public override bool IsPointerOver(LvcPoint pointerLocation, FindingStrategy strategy) => true;
        public override void SuggestTooltipPlacement(TooltipPlacementContext context, LvcSize tooltipSize) { }
    }

    private class Box(float x) : IInteractable
    {
        public event VisualElementHandler? PointerDown { add { } remove { } }
        public LvcRectangle GetHitBox() => new(new(x, 0), new(10, 10));
    }
}
