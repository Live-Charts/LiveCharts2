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
using CoreTests.CoreObjectsTests;
using LiveChartsCore.Defaults;
using LiveChartsCore.Drawing;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Drawing.Geometries;
using LiveChartsCore.SkiaSharpView.Painting;
using LiveChartsCore.SkiaSharpView.SKCharts;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SkiaSharp;

namespace CoreTests.ChartTests;

// MinSeparators divided the step until 3 separators showed, without checking that the labels fit, and drew them over
// each other (#2071). The axis still asks for 3 separators, only while the labels fit, and keeps a scale.
[TestClass]
public class AxisStepTests
{
    [TestMethod]
    [DataRow(400, 120, 0d, 105d)]
    [DataRow(400, 120, 0d, 11d)]
    [DataRow(400, 160, 0d, 105d)]
    [DataRow(400, 200, -1.2d, 1.2d)]
    [DataRow(400, 305, 0d, 0.008d)]
    public void TheValueLabelsDoNotOverlap(int width, int height, double min, double max)
    {
        var x = NewAxis();
        var y = NewAxis();
        var chart = new SKCartesianChart
        {
            Width = width,
            Height = height,
            Series = [new LineSeries<double> { Values = [min, max, min + (max - min) / 3] }],
            XAxes = [x],
            YAxes = [y]
        };

        _ = ChangingPaintTasks.DrawChart(chart);

        AssertNoOverlap(chart, y, $"Y at {width}x{height}, {min}..{max}");
        AssertNoOverlap(chart, x, $"X at {width}x{height}, {min}..{max}");
    }

    // the axis measured its labels before it had a range, over 0 to 10, and stepped an axis up to a million as if
    // its labels were as wide as "10".
    [TestMethod]
    [DataRow(600, 1_000_000d)]
    [DataRow(600, 12_345_678d)]
    [DataRow(400, 250_000d)]
    public void TheLabelsOfLargeValuesDoNotOverlap(int width, double max)
    {
        var x = NewAxis();
        var chart = new SKCartesianChart
        {
            Width = width,
            Height = 300,
            Series = [new LineSeries<ObservablePoint> { Values = [new(0, 1), new(max / 2, 3), new(max, 2)] }],
            XAxes = [x],
            YAxes = [NewAxis()]
        };

        _ = ChangingPaintTasks.DrawChart(chart);

        AssertNoOverlap(chart, x, $"X up to {max} in {width}px");
    }

    // the floor of 3 separators stepped 0..140 down to 20 while the texts did not touch, 3px apart at 13px; it
    // keeps the gap names keep, half the text size.
    [TestMethod]
    [DataRow(11)]
    [DataRow(13)]
    [DataRow(14)]
    public void SmallerStepsKeepAGapBetweenTheLabels(int textSize)
    {
        var x = NewAxis();
        x.TextSize = textSize;
        x.MinLimit = 0;
        var y = NewAxis();
        y.TextSize = textSize;
        y.Labels = ["Trail shoes", "Rain jacket", "Wool socks", "Day pack", "Water bottle", "Cap"];

        var chart = new SKCartesianChart
        {
            Width = 310,
            Height = 240,
            Series = [new RowSeries<int> { Values = [128, 112, 97, 76, 58, 41] }],
            XAxes = [x],
            YAxes = [y]
        };

        _ = ChangingPaintTasks.DrawChart(chart);

        AssertNoOverlap(chart, x, $"X at {textSize}px", 0.5f * textSize);
    }

    [TestMethod]
    public void TheNamesDoNotOverlap()
    {
        // 5 weeks in 300px, about 50px per week, "Week 1" is about 50px wide
        var x = NewAxis();
        x.Labels = ["Week 1", "Week 2", "Week 3", "Week 4", "Week 5"];

        var chart = new SKCartesianChart
        {
            Width = 300,
            Height = 200,
            Series = [new ColumnSeries<int> { Values = [420, 380, 510, 460, 530] }],
            XAxes = [x],
            YAxes = [NewAxis()]
        };

        _ = ChangingPaintTasks.DrawChart(chart);

        AssertNoOverlap(chart, x, "Week names");
    }

    private static Axis NewAxis() =>
        new()
        {
            LabelsPaint = new SolidColorPaint(SKColors.Black),
            TextSize = 16,
            Padding = new Padding(12)
        };

    private static LabelGeometry[] Labels(SKCartesianChart chart, Axis axis) =>
        axis.LabelsPaint!.GetGeometries(chart.CoreCanvas)
            .Cast<LabelGeometry>()
            .Where(l => l.Opacity > 0 && !string.IsNullOrEmpty(l.Text))
            .ToArray();

    private static void AssertNoOverlap(SKCartesianChart chart, Axis axis, string name, float gap = 0)
    {
        // the text of each label, centered on its position, without its padding
        var boxes = Labels(chart, axis)
            .Select(l =>
            {
                var size = l.Measure();
                var w = size.Width - (float)(l.Padding.Left + l.Padding.Right);
                var h = size.Height - (float)(l.Padding.Top + l.Padding.Bottom);
                // half the gap on each side: two boxes that do not intersect are at least the gap apart
                return SKRect.Create(l.X - w / 2 - gap / 2, l.Y - h / 2 - gap / 2, w + gap, h + gap);
            })
            .ToArray();

        Assert.IsTrue(boxes.Length >= 2, $"{name}: the axis draws labels");

        for (var i = 0; i < boxes.Length; i++)
            for (var j = i + 1; j < boxes.Length; j++)
                Assert.IsFalse(boxes[i].IntersectsWith(boxes[j]), $"{name}: labels {i} and {j} overlap, {boxes[i]} and {boxes[j]}");
    }
}
