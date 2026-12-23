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

using LiveChartsCore.SkiaSharpView.Drawing;
using LiveChartsCore.SkiaSharpView.Drawing.Geometries;
using LiveChartsCore.SkiaSharpView.Painting;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SkiaSharp;

namespace CoreTests.OtherTests;

[TestClass]
public class RightToLeftTextTests
{
    [TestMethod]
    public void RightToLeftWordsGoFromRightToLeft()
    {
        // two hebrew words
        var x = WordsX("\u05e9\u05dc\u05d5\u05dd \u05e2\u05d5\u05dc\u05dd", out var isRTL);

        Assert.IsTrue(isRTL);
        for (var i = 1; i < x.Length; i++) Assert.IsTrue(x[i] < x[i - 1], $"word {i} is at the left of the previous one");
    }

    [TestMethod]
    public void LeftToRightWordsGoFromLeftToRight()
    {
        var x = WordsX("hello world", out var isRTL);

        Assert.IsFalse(isRTL);
        for (var i = 1; i < x.Length; i++) Assert.IsTrue(x[i] > x[i - 1], $"word {i} is at the right of the previous one");
    }

    private static float[] WordsX(string text, out bool isRTL)
    {
        var label = new LabelGeometry { Text = text, TextSize = 20, Paint = new SolidColorPaint(SKColors.Black) };
        var blobs = label.AsBlobArray();

        isRTL = blobs.IsRTL;
        Assert.IsTrue(blobs.Blobs.Length > 1);

        return System.Array.ConvertAll(blobs.Blobs, b => b.Position.X);
    }
}
