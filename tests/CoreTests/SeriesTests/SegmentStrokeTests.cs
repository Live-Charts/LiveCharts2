using System;
using System.Collections.Generic;
using LiveChartsCore;
using LiveChartsCore.Drawing.Segments;
using LiveChartsCore.Kernel;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using LiveChartsCore.SkiaSharpView.SKCharts;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SkiaSharp;

namespace CoreTests.SeriesTests;

// #1869: the stroke of each line segment can be set from PointMeasured, to color the line
// between two points by their values.
[TestClass]
public class SegmentStrokeTests
{
    private static readonly SKColor s_seriesColor = new(0, 0, 255);
    private static readonly SKColor s_segmentColor = new(255, 0, 0);
    private static readonly double[] s_values = [1, 5, 2, 6, 3];

    [TestMethod]
    public void LineSegment_TakesItsOwnStroke()
    {
        var series = NewLine();
        var segments = ColorRisingSegments(series);

        using var bitmap = Render(series);

        AssertSegmentColors(bitmap, segments);
    }

    [TestMethod]
    public void StepLineSegment_TakesItsOwnStroke()
    {
        var series = new StepLineSeries<double>
        {
            Values = s_values,
            Stroke = new SolidColorPaint(s_seriesColor) { StrokeThickness = 10 },
            Fill = null,
            GeometryFill = null,
            GeometryStroke = null,
            GeometrySize = 0
        };
        var rising = new SolidColorPaint(s_segmentColor) { StrokeThickness = 10 };
        var ends = new List<(Segment Segment, bool IsRising)>();

        series.PointMeasured += point =>
        {
            var segment = point.Context.Segment!;
            var i = point.Index;
            var isRising = i > 0 && s_values[i] > s_values[i - 1];
            segment.Stroke = isRising ? rising : null;
            ends.Add((segment, isRising));
        };

        using var bitmap = Render(series);

        // a step goes horizontal at the previous value, then vertical to the new one: the vertical
        // part of each step is drawn by the segment of the point it ends at.
        // the last step sits on the edge of the draw margin, where the clip cuts its stroke
        for (var i = 1; i < ends.Count - 1; i++)
        {
            var (segment, isRising) = ends[i];
            var x = segment.Xj;
            var y = (segment.Yi + segment.Yj) / 2f;
            AssertColorAt(bitmap, x, y, isRising ? s_segmentColor : s_seriesColor, $"vertical step at point {i}");
        }
    }

    [TestMethod]
    public void SegmentWithoutStroke_UsesTheSeriesStroke()
    {
        var series = NewLine();

        using var bitmap = Render(series);

        Assert.AreEqual(0, Count(bitmap, s_segmentColor));
        Assert.IsTrue(Count(bitmap, s_seriesColor) > 0, "the series stroke draws the line");
    }

    [TestMethod]
    public void ClearingTheSegmentStroke_RestoresTheSeriesStroke()
    {
        var series = NewLine();
        var isColored = true;
        var paint = new SolidColorPaint(s_segmentColor) { StrokeThickness = 10 };
        series.PointMeasured += point => point.Context.Segment!.Stroke = isColored ? paint : null;

        var chart = NewChart(series);
        using (var first = Bitmap(chart))
            Assert.IsTrue(Count(first, s_segmentColor) > 0, "the segments draw with their own stroke");

        isColored = false;
        using var second = Bitmap(chart);

        Assert.AreEqual(0, Count(second, s_segmentColor), "the segments draw with the series stroke again");
        Assert.IsTrue(Count(second, s_seriesColor) > 0);
    }

    [TestMethod]
    public void HiddenSeries_DoesNotDrawTheSegmentStroke()
    {
        var series = NewLine();
        _ = ColorRisingSegments(series);
        series.IsVisible = false;

        using var bitmap = Render(series);

        Assert.AreEqual(0, Count(bitmap, s_segmentColor));
    }

    [TestMethod]
    public void SegmentStroke_DoesNotChangeTheFill()
    {
        var fillColor = new SKColor(0, 200, 0);
        var series = NewLine();
        series.Stroke = null;
        series.Fill = new SolidColorPaint(fillColor);
        int reference;
        using (var withoutSegments = Render(NewFillOnly(fillColor)))
            reference = Count(withoutSegments, fillColor);

        _ = ColorRisingSegments(series);
        using var bitmap = Render(series);

        Assert.AreEqual(0, Count(bitmap, s_segmentColor), "a segment stroke never draws when the series has no stroke");
        Assert.AreEqual(reference, Count(bitmap, fillColor), "the area is the same as without segment strokes");
    }

    [TestMethod]
    public void Segment_IsNullForSeriesWithoutLines()
    {
        Segment? segment = null;
        var measured = false;
        var series = new ColumnSeries<double> { Values = s_values };
        series.PointMeasured += point =>
        {
            measured = true;
            segment = point.Context.Segment;
        };

        using var bitmap = Render(series);

        Assert.IsTrue(measured);
        Assert.IsNull(segment);
    }

    private static LineSeries<double> NewLine() =>
        new()
        {
            Values = s_values,
            LineSmoothness = 0,
            Stroke = new SolidColorPaint(s_seriesColor) { StrokeThickness = 10 },
            Fill = null,
            GeometryFill = null,
            GeometryStroke = null,
            GeometrySize = 0
        };

    private static LineSeries<double> NewFillOnly(SKColor color) =>
        new()
        {
            Values = s_values,
            LineSmoothness = 0,
            Stroke = null,
            Fill = new SolidColorPaint(color),
            GeometryFill = null,
            GeometryStroke = null,
            GeometrySize = 0
        };

    // colors the segments that go up, the segment of a point is the line from the previous point to it
    private static List<(Segment Segment, bool IsRising)> ColorRisingSegments(LineSeries<double> series)
    {
        var rising = new SolidColorPaint(s_segmentColor) { StrokeThickness = 10 };
        var segments = new List<(Segment, bool)>();

        series.PointMeasured += point =>
        {
            var segment = point.Context.Segment!;
            var i = point.Index;
            var isRising = i > 0 && s_values[i] > s_values[i - 1];
            segment.Stroke = isRising ? rising : null;
            segments.Add((segment, isRising));
        };

        return segments;
    }

    private static void AssertSegmentColors(SKBitmap bitmap, List<(Segment Segment, bool IsRising)> segments)
    {
        Assert.AreEqual(s_values.Length, segments.Count);

        for (var i = 1; i < segments.Count; i++)
        {
            var start = segments[i - 1].Segment;
            var (end, isRising) = segments[i];
            var x = (start.Xj + end.Xj) / 2f;
            var y = (start.Yj + end.Yj) / 2f;
            AssertColorAt(bitmap, x, y, isRising ? s_segmentColor : s_seriesColor, $"segment {i - 1} -> {i}");
        }
    }

    private static void AssertColorAt(SKBitmap bitmap, float x, float y, SKColor expected, string what)
    {
        var actual = bitmap.GetPixel((int)Math.Round(x), (int)Math.Round(y));
        Assert.AreEqual(expected, actual, $"{what} at ({x:N1}, {y:N1})");
    }

    private static SKCartesianChart NewChart(ISeries series) =>
        new()
        {
            Width = 600,
            Height = 400,
            Series = [series],
            XAxes = [new Axis { LabelsPaint = null, SeparatorsPaint = null }],
            YAxes = [new Axis { LabelsPaint = null, SeparatorsPaint = null }]
        };

    private static SKBitmap Render(ISeries series) => Bitmap(NewChart(series));

    private static SKBitmap Bitmap(SKCartesianChart chart)
    {
        using var image = chart.GetImage();
        return SKBitmap.FromImage(image);
    }

    private static int Count(SKBitmap bitmap, SKColor color)
    {
        var count = 0;
        for (var x = 0; x < bitmap.Width; x++)
            for (var y = 0; y < bitmap.Height; y++)
                if (bitmap.GetPixel(x, y) == color) count++;
        return count;
    }
}
