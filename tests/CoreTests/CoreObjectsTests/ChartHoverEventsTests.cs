using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LiveChartsCore;
using LiveChartsCore.Drawing;
using LiveChartsCore.Kernel;
using LiveChartsCore.Kernel.Drawing;
using LiveChartsCore.Kernel.Sketches;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Drawing.Geometries;
using LiveChartsCore.SkiaSharpView.SKCharts;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CoreTests.CoreObjectsTests;

[TestClass]
public class ChartHoverEventsTests
{
    [TestMethod]
    public async Task HoveredPointsChangedFiresOnPointerMoveOverPoint()
    {
        var series = new ColumnSeries<int> { Values = [10, 20, 30] };
        var chart = NewChartWithTooltip(series);
        IEnumerable<ChartPoint>? newPoints = null;
        IEnumerable<ChartPoint>? oldPoints = null;
        chart.HoveredPointsChanged += (_, n, o) => { newPoints = n; oldPoints = o; };

        _ = ChangingPaintTasks.DrawChart(chart);
        chart.CoreChart.InvokePointerMove(FirstPointCenter(series, chart));
        await chart.CoreChart.TooltipThrottlerUnlocked();

        Assert.IsNotNull(newPoints);
        Assert.IsTrue(newPoints!.Any(), "expected at least one new hovered point");
        Assert.IsTrue(oldPoints is null || !oldPoints.Any());
    }

    [TestMethod]
    public async Task SeriesChartPointPointerHoverFiresOnPointerEnter()
    {
        var series = new ColumnSeries<int> { Values = [10, 20, 30] };
        var chart = NewChartWithTooltip(series);
        ChartPoint<int, RoundedRectangleGeometry, LabelGeometry>? hovered = null;
        series.ChartPointPointerHover += (_, p) => hovered = p;

        _ = ChangingPaintTasks.DrawChart(chart);
        chart.CoreChart.InvokePointerMove(FirstPointCenter(series, chart));
        await chart.CoreChart.TooltipThrottlerUnlocked();

        Assert.IsNotNull(hovered);
    }

    [TestMethod]
    public async Task SeriesChartPointPointerHoverDoesNotRefireWhileStillOverSamePoint()
    {
        // The hover event must be idempotent across repeated tooltip updates
        // at the same position — only a new point should re-fire it.
        var series = new ColumnSeries<int> { Values = [10, 20, 30] };
        var chart = NewChartWithTooltip(series);
        var count = 0;
        series.ChartPointPointerHover += (_, _) => count++;

        _ = ChangingPaintTasks.DrawChart(chart);
        chart.CoreChart.InvokePointerMove(FirstPointCenter(series, chart));
        await chart.CoreChart.TooltipThrottlerUnlocked();
        await chart.CoreChart.TooltipThrottlerUnlocked();

        Assert.AreEqual(1, count);
    }

    [TestMethod]
    public async Task SeriesChartPointPointerHoverLostFiresOnPointerLeft()
    {
        // OnPointerLeft is gated by point.IsPointerOver, which is only flipped
        // by OnPointerEnter when ChartPointPointerHover has a subscriber — both
        // events must be subscribed for the engine to track the over/leave pair.
        var series = new ColumnSeries<int> { Values = [10, 20, 30] };
        var chart = NewChartWithTooltip(series);
        ChartPoint<int, RoundedRectangleGeometry, LabelGeometry>? lost = null;
        series.ChartPointPointerHover += (_, _) => { };
        series.ChartPointPointerHoverLost += (_, p) => lost = p;

        _ = ChangingPaintTasks.DrawChart(chart);
        chart.CoreChart.InvokePointerMove(FirstPointCenter(series, chart));
        await chart.CoreChart.TooltipThrottlerUnlocked();
        chart.CoreChart.InvokePointerLeft();

        Assert.IsNotNull(lost);
    }

    [TestMethod]
    public async Task HoveredPointsChangedFiresOnPointerLeftWithOldPoints()
    {
        // After a real hover has built the active points, InvokePointerLeft must
        // surface them as the oldPoints argument, in a collection the handler can
        // keep: a handler that reads it later (an MVVM command, a log) must still
        // find the points that left.
        var series = new ColumnSeries<int> { Values = [10, 20, 30] };
        var chart = NewChartWithTooltip(series);
        IEnumerable<ChartPoint>? newPointsOnLeave = new[] { default(ChartPoint)! };
        IEnumerable<ChartPoint>? oldPointsOnLeave = null;

        _ = ChangingPaintTasks.DrawChart(chart);
        chart.CoreChart.InvokePointerMove(FirstPointCenter(series, chart));
        await chart.CoreChart.TooltipThrottlerUnlocked();

        // subscribe AFTER the hover so we only capture the leave fire.
        chart.HoveredPointsChanged += (_, n, o) =>
        {
            newPointsOnLeave = n;
            oldPointsOnLeave = o;
        };
        chart.CoreChart.InvokePointerLeft();

        Assert.IsNull(newPointsOnLeave);
        Assert.IsNotNull(oldPointsOnLeave);
        Assert.AreEqual(1, oldPointsOnLeave!.Count(),
            "the oldPoints collection was emptied after the handler returned");
    }

    [TestMethod]
    public async Task UnloadEndsTheHoverOfTheHoveredPoints()
    {
        // A chart that leaves the visual tree (tab switch, navigation) is unloaded;
        // every ChartPointPointerHover must be paired with a ChartPointPointerHoverLost,
        // and when the chart comes back the point must not be entered again.
        var series = new ColumnSeries<int> { Values = [10, 20, 30] };
        var chart = NewChartWithTooltip(series);
        var entered = 0;
        var left = 0;
        series.ChartPointPointerHover += (_, _) => entered++;
        series.ChartPointPointerHoverLost += (_, _) => left++;

        _ = ChangingPaintTasks.DrawChart(chart);
        chart.CoreChart.InvokePointerMove(FirstPointCenter(series, chart));
        await chart.CoreChart.TooltipThrottlerUnlocked();
        Assert.AreEqual(1, entered, "precondition: one point hovered");

        chart.CoreChart.Unload();
        _ = ChangingPaintTasks.DrawChart(chart);

        Assert.AreEqual(1, left, "Unload dropped the hovered point without ChartPointPointerHoverLost");
        Assert.AreEqual(1, entered, "the reattach entered the hover state of a point that never left it");
    }

    [TestMethod]
    public async Task ReattachDoesNotReopenTheTooltipWithoutAPointer()
    {
        // Unload and load again with no pointer event in between: the chart must
        // come back with no tooltip until the pointer moves over it again.
        var series = new ColumnSeries<int> { Values = [10, 20, 30] };
        var chart = NewChartWithTooltip(series);

        _ = ChangingPaintTasks.DrawChart(chart);
        chart.CoreChart.InvokePointerMove(FirstPointCenter(series, chart));
        await chart.CoreChart.TooltipThrottlerUnlocked();
        Assert.IsTrue(chart.CoreChart._isToolTipOpen, "precondition: the hover opened the tooltip");

        var shownAfterReattach = 0;
        chart.HoveredPointsChanged += (_, added, _) => { if (added?.Any() == true) shownAfterReattach++; };

        chart.CoreChart.Unload();
        _ = ChangingPaintTasks.DrawChart(chart);

        Assert.AreEqual(0, shownAfterReattach,
            "the hover was rebuilt after the reattach at the stale pointer position");
        Assert.IsFalse(chart.CoreChart._isToolTipOpen,
            "the tooltip is open after the reattach although no pointer is over the chart");
    }

    [TestMethod]
    public async Task ImagesOfAnInMemoryChartKeepTheHover()
    {
        // An in-memory chart unloads after every image. That is not the chart leaving a
        // view: a chart drawn to several images keeps its pointer and tooltip in all of them.
        var series = new ColumnSeries<int> { Values = [10, 20, 30] };
        var chart = NewChartWithTooltip(series);

        _ = ChangingPaintTasks.DrawChart(chart);
        chart.CoreChart.InvokePointerMove(FirstPointCenter(series, chart));
        await chart.CoreChart.TooltipThrottlerUnlocked();
        Assert.IsTrue(chart.CoreChart._isToolTipOpen, "precondition: the hover opened the tooltip");

        using (chart.GetImage()) { }
        using (chart.GetImage()) { }

        Assert.IsTrue(chart.CoreChart._isPointerIn, "an image ended the hover");
        Assert.IsTrue(chart.CoreChart._isToolTipOpen, "an image closed the tooltip");
    }

    [TestMethod]
    public async Task TheCrosshairIsNotRedrawnAfterThePointerLeft()
    {
        // Every measure redraws the crosshair at the pointer; once the pointer left, a data
        // update must not bring it back at the last pointer position.
        var crosshair = new SolidColorPaint(SKColors.Red);
        var series = new ColumnSeries<int> { Values = [10, 20, 30] };
        var chart = NewChartWithTooltip(series);
        chart.XAxes = [new Axis { CrosshairPaint = crosshair }];

        _ = ChangingPaintTasks.DrawChart(chart);
        chart.CoreChart.InvokePointerMove(FirstPointCenter(series, chart));
        await chart.CoreChart.TooltipThrottlerUnlocked();
        _ = ChangingPaintTasks.DrawChart(chart);
        Assert.AreEqual(1, crosshair.GetGeometries(chart.CoreChart.Canvas).Count,
            "precondition: the hover drew the crosshair");

        chart.CoreChart.InvokePointerLeft();
        series.Values = [15, 25, 35];
        _ = ChangingPaintTasks.DrawChart(chart);

        Assert.AreEqual(0, crosshair.GetGeometries(chart.CoreChart.Canvas).Count,
            "the crosshair came back at the last pointer position after the pointer left");
    }

    [TestMethod]
    public async Task TheCrosshairIsNotRedrawnAfterAReattach()
    {
        var crosshair = new SolidColorPaint(SKColors.Red);
        var series = new ColumnSeries<int> { Values = [10, 20, 30] };
        var chart = NewChartWithTooltip(series);
        chart.XAxes = [new Axis { CrosshairPaint = crosshair }];

        _ = ChangingPaintTasks.DrawChart(chart);
        chart.CoreChart.InvokePointerMove(FirstPointCenter(series, chart));
        await chart.CoreChart.TooltipThrottlerUnlocked();
        _ = ChangingPaintTasks.DrawChart(chart);
        Assert.AreEqual(1, crosshair.GetGeometries(chart.CoreChart.Canvas).Count,
            "precondition: the hover drew the crosshair");

        chart.CoreChart.Unload();
        chart.CoreChart.Load();
        _ = ChangingPaintTasks.DrawChart(chart);

        Assert.AreEqual(0, crosshair.GetGeometries(chart.CoreChart.Canvas).Count,
            "the crosshair came back at the stale pointer position after the reattach");
    }

    private static SKCartesianChart NewChartWithTooltip(ColumnSeries<int> series) => new()
    {
        Series = [series],
        XAxes = [new Axis()],
        YAxes = [new Axis()],
        Tooltip = new SKDefaultTooltip(),
    };

    private static LvcPoint FirstPointCenter(ISeries series, SKCartesianChart chart)
    {
        var first = series.Fetch(chart.CoreChart).First();
        var area = (RectangleHoverArea)first.Context.HoverArea!;
        return new LvcPoint(area.X + area.Width / 2, area.Y + area.Height / 2);
    }
}
