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

// A hidden treemap series draws no tile, and the visible series share the whole draw margin. The engine
// gives a hidden series an empty rectangle, which the series used to read as "no assignment", laying
// itself out over the whole draw margin, on top of the visible series.
[TestClass]
public class TreemapVisibilityTests
{
    [TestMethod]
    public void AHiddenSeriesIsNotDrawn()
    {
        var red = new TreemapSeries<TreemapNode> { Values = [new(1, "a")], Fill = new SolidColorPaint(SKColors.Red) };
        var blue = new TreemapSeries<TreemapNode> { Values = [new(1, "b")], Fill = new SolidColorPaint(SKColors.Blue), IsVisible = false };

        var chart = new SKTreemapChart { Width = 400, Height = 400, Series = [red, blue] };

        using var image = chart.GetImage();
        using var bitmap = SKBitmap.FromImage(image);

        // the only visible series takes the whole draw margin
        Assert.AreEqual(SKColors.Red, bitmap.GetPixel(200, 200), "the hidden series covers the visible one");
    }

    [TestMethod]
    public void HidingASeriesAtRunTimeRemovesItsTiles()
    {
        var red = new TreemapSeries<TreemapNode> { Values = [new(1, "a")], Fill = new SolidColorPaint(SKColors.Red) };
        var blue = new TreemapSeries<TreemapNode> { Values = [new(1, "b")], Fill = new SolidColorPaint(SKColors.Blue) };

        var chart = new SKTreemapChart { Width = 400, Height = 400, Series = [red, blue], ExplicitDisposing = true };

        using (var before = chart.GetImage())
        using (var bitmap = SKBitmap.FromImage(before))
        {
            Assert.AreEqual(SKColors.Red, bitmap.GetPixel(100, 200), "precondition: red on the left");
            Assert.AreEqual(SKColors.Blue, bitmap.GetPixel(300, 200), "precondition: blue on the right");
        }

        blue.IsVisible = false;

        using var after = chart.GetImage();
        using var afterBitmap = SKBitmap.FromImage(after);

        Assert.AreEqual(SKColors.Red, afterBitmap.GetPixel(100, 200), "the hidden series covers the visible one");
        Assert.AreEqual(SKColors.Red, afterBitmap.GetPixel(300, 200), "the visible series takes the space the hidden one left");
    }
}
