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


using System.Globalization;
using System.Linq;
using CoreTests.CoreObjectsTests;
using LiveChartsCore;
using LiveChartsCore.Drawing;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Drawing.Geometries;
using LiveChartsCore.SkiaSharpView.Painting;
using LiveChartsCore.SkiaSharpView.SKCharts;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SkiaSharp;

namespace CoreTests.ChartTests;

// An axis that holds slots, one bar, box or name per unit, steps by whole slots: nothing exists between two of them.
// Before, a name was counted with the padding around it, so names that fit were skipped, and an axis without names
// labeled positions such as 0.5 under the bars.
[TestClass]
public class SlotAxisTests
{
    [TestMethod]
    public void TheNamesThatFitAreAllDrawn()
    {
        // 6 rows in about 180px, 30px a row, a name is about 16px (21px on Windows) tall
        string[] names = ["Laptops", "Phones", "Tablets", "Monitors", "Cameras", "Headsets"];
        var y = NewAxis();
        y.Labels = names;

        var chart = new SKCartesianChart
        {
            Width = 310,
            Height = 240,
            Series = [new RowSeries<int> { Values = [120, 98, 75, 62, 40, 31] }],
            XAxes = [NewAxis()],
            YAxes = [y]
        };

        _ = ChangingPaintTasks.DrawChart(chart);

        var drawn = Labels(chart, y).Select(l => l.Text).Distinct().OrderBy(t => t).ToArray();
        CollectionAssert.AreEqual(names.OrderBy(t => t).ToArray(), drawn, $"drawn: {string.Join(", ", drawn)}");
    }

    [TestMethod]
    [DataRow(380, "columns")]
    [DataRow(600, "columns")]
    [DataRow(900, "columns")]
    [DataRow(900, "boxes")]
    [DataRow(900, "columns and a line")]
    [DataRow(900, "heat cells")]
    public void BarsWithoutNamesAreLabeledOnWholeSlots(int width, string kind)
    {
        var x = NewAxis();
        x.Labeler = value => value.ToString("0.##", CultureInfo.InvariantCulture);

        ISeries[] series = kind switch
        {
            "boxes" => [new BoxSeries<LiveChartsCore.Defaults.BoxValue>
            {
                Values = [new(9, 7, 6, 4, 5), new(8, 6, 5, 3, 4), new(10, 8, 7, 5, 6), new(7, 5, 4, 2, 3)]
            }],
            "heat cells" => [new HeatSeries<LiveChartsCore.Defaults.WeightedPoint>
            {
                Values = [new(0, 0, 1), new(1, 0, 2), new(2, 0, 3), new(0, 1, 4), new(1, 1, 5), new(2, 1, 6)]
            }],
            "columns and a line" => [
                new ColumnSeries<int> { Values = [4, 6, 5, 3] },
                new LineSeries<int> { Values = [3, 5, 6, 4] }],
            _ => [new ColumnSeries<int> { Values = [4, 6, 5, 3] }]
        };

        var chart = new SKCartesianChart
        {
            Width = width,
            Height = 300,
            Series = series,
            XAxes = [x],
            YAxes = [NewAxis()]
        };

        _ = ChangingPaintTasks.DrawChart(chart);

        var values = Labels(chart, x).Select(l => double.Parse(l.Text, CultureInfo.InvariantCulture)).ToArray();

        Assert.IsTrue(values.Length >= 2, $"{kind} at {width}px: the axis draws labels");
        Assert.IsTrue(values.All(v => v == System.Math.Round(v)), $"{kind} at {width}px: {string.Join(", ", values)}");
    }

    [TestMethod]
    public void TheMinStepOfANamedAxisIsKept()
    {
        // the names used to set MinStep to 1 behind the user's back
        var x = NewAxis();
        x.Labels = ["A", "B", "C", "D", "E", "F"];
        x.MinStep = 2;

        var chart = new SKCartesianChart
        {
            Width = 600,
            Height = 300,
            Series = [new ColumnSeries<int> { Values = [4, 6, 5, 3, 2, 4] }],
            XAxes = [x],
            YAxes = [NewAxis()]
        };

        _ = ChangingPaintTasks.DrawChart(chart);

        var drawn = Labels(chart, x).Select(l => l.Text).Distinct().OrderBy(t => t).ToArray();
        CollectionAssert.AreEqual(new[] { "A", "C", "E" }, drawn, $"drawn: {string.Join(", ", drawn)}");
        Assert.AreEqual(2, x.MinStep);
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
}
