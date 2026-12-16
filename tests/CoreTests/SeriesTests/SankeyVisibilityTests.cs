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

using LiveChartsCore.Defaults;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using LiveChartsCore.SkiaSharpView.SKCharts;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SkiaSharp;

namespace CoreTests.SeriesTests;

// A hidden sankey series draws no node, ribbon or label: the engine measures every series,
// so the series itself must read IsVisible.
[TestClass]
public class SankeyVisibilityTests
{
    [TestMethod]
    public void AHiddenSeriesIsNotDrawn()
    {
        var a = new SankeyNode("A");
        var b = new SankeyNode("B");
        var series = new SankeySeries<SankeyNode>
        {
            Values = [a, b],
            Links = [new(a, b, 5)],
            Fill = new SolidColorPaint(SKColors.Blue),
            IsVisible = false
        };

        var chart = new SKSankeyChart { Width = 400, Height = 400, Series = [series], Background = SKColors.White };

        using var image = chart.GetImage();
        using var bitmap = SKBitmap.FromImage(image);

        // the source node is on the left edge
        Assert.AreEqual(SKColors.White, bitmap.GetPixel(4, 200), "the hidden series is drawn");
    }

    [TestMethod]
    public void HidingASeriesAtRunTimeRemovesItsVisuals()
    {
        var a = new SankeyNode("A");
        var b = new SankeyNode("B");
        var series = new SankeySeries<SankeyNode>
        {
            Values = [a, b],
            Links = [new(a, b, 5)],
            Fill = new SolidColorPaint(SKColors.Blue)
        };

        var chart = new SKSankeyChart
        {
            Width = 400, Height = 400, Series = [series], Background = SKColors.White, ExplicitDisposing = true
        };

        using (var before = chart.GetImage())
        using (var bitmap = SKBitmap.FromImage(before))
            Assert.AreEqual(SKColors.Blue, bitmap.GetPixel(4, 200), "precondition: the source node is drawn");

        series.IsVisible = false;

        using var after = chart.GetImage();
        using var afterBitmap = SKBitmap.FromImage(after);

        Assert.AreEqual(SKColors.White, afterBitmap.GetPixel(4, 200), "the hidden series is drawn");
    }
}
