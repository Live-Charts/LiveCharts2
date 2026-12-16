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
using LiveChartsCore.Drawing;
using LiveChartsCore.Motion;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Drawing;
using LiveChartsCore.SkiaSharpView.SKCharts;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SkiaSharp;

namespace CoreTests.ChartTests;

// A polar separator that leaves the range is soft deleted: its line and label fade out and are removed.
// Without separator lines (ShowSeparatorLines = false or SeparatorsPaint = null) the separator has no
// geometry, and the label used to stay on the canvas, fully opaque, at its old position.
[TestClass]
public class PolarAxisSeparatorsTests
{
    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void LabelsOfRemovedSeparatorsAreRemoved(bool showSeparatorLines)
    {
        var radius = new PolarAxis { MinLimit = 0, MaxLimit = 100, ShowSeparatorLines = showSeparatorLines };
        var chart = new SKPolarChart
        {
            Width = 600,
            Height = 600,
            Series = [new PolarLineSeries<double> { Values = [10, 20, 30, 40, 50] }],
            RadiusAxes = [radius],
            AngleAxes = [new PolarAxis()]
        };

        var core = chart.CoreChart;
        using var surface = SKSurface.Create(new SKImageInfo(600, 600));

        void Frame(long time)
        {
            CoreMotionCanvas.DebugElapsedMilliseconds = time;
            chart.CoreCanvas.DrawFrame(new SkiaSharpDrawingContext(chart.CoreCanvas, surface.Canvas, SKColors.White));
        }

        try
        {
            CoreMotionCanvas.DebugElapsedMilliseconds = 0;
            core.IsLoaded = true;
            core._isFirstDraw = true;
            core.Measure();
            Frame(0);
            Frame(5000);

            Assert.IsTrue(
                VisibleLabelValues(radius, chart).Any(v => v > 50),
                "precondition: the axis shows labels above 50");

            radius.MaxLimit = 50;
            CoreMotionCanvas.DebugElapsedMilliseconds = 5000;
            core.Measure();
            Frame(5000);
            Frame(10000);
            Frame(10016);

            var stale = VisibleLabelValues(radius, chart).Where(v => v > 50).ToArray();

            Assert.AreEqual(0, stale.Length,
                $"labels outside the new range are still drawn: {string.Join(", ", stale)}");
        }
        finally
        {
            CoreMotionCanvas.DebugElapsedMilliseconds = -1;
        }
    }

    private static double[] VisibleLabelValues(PolarAxis axis, SKPolarChart chart) =>
        [.. axis.LabelsPaint!.GetGeometries(chart.CoreCanvas)
            .OfType<BaseLabelGeometry>()
            .Where(l => l.Opacity > 0 && double.TryParse(l.Text, NumberStyles.Any, CultureInfo.CurrentCulture, out _))
            .Select(l => double.Parse(l.Text, NumberStyles.Any, CultureInfo.CurrentCulture))];
}
