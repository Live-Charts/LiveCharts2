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

    [TestMethod]
    public void RightToLeftLinesGoFromTopToBottom()
    {
        // two hebrew words per line
        var blobs = Blobs("\u05e9\u05dc\u05d5\u05dd \u05e2\u05d5\u05dc\u05dd\n\u05d0\u05d7\u05d3 \u05e9\u05ea\u05d9\u05d9\u05dd");
        var b = blobs.Blobs; // the third is the line break

        Assert.AreEqual(b[0].Position.Y, b[1].Position.Y);
        Assert.IsTrue(b[3].Position.Y > b[0].Position.Y, "the second line is below the first one");
        Assert.AreEqual(b[3].Position.Y, b[4].Position.Y);
        Assert.IsTrue(b[1].Position.X < b[0].Position.X);
        Assert.IsTrue(b[4].Position.X < b[3].Position.X);
    }

    [TestMethod]
    public void AWrappedWordBelongsToItsNewLine()
    {
        var width = Blobs("hello hello ").Blobs[0].Width;
        var blobs = Blobs("hello hello hello ", width * 2.5f).Blobs;

        CollectionAssert.AreEqual(new[] { 0, 0, 1 }, System.Array.ConvertAll(blobs, x => x.Line));
    }

    [TestMethod]
    public void RightToLeftTextWrapsFromItsFirstWord()
    {
        const string Word = "\u05e9\u05dc\u05d5\u05dd ";
        var width = Blobs(Word + Word).Blobs[0].Width;
        var blobs = Blobs(Word + Word + Word, width * 2.5f);
        var b = blobs.Blobs;

        Assert.AreEqual(2, blobs.LineWidths.Count);
        CollectionAssert.AreEqual(new[] { 0, 0, 1 }, System.Array.ConvertAll(b, x => x.Line));
        Assert.IsTrue(b[1].Position.X < b[0].Position.X);
        Assert.IsTrue(b[2].Position.Y > b[0].Position.Y, "the last word is in the last line");
    }

    [TestMethod]
    public void TheSpaceOfANumberIsNextToTheFollowingRightToLeftWord()
    {
        // the glyphs of "02" start after the space, the next word ends where the space starts
        var b = Blobs("02 \u05e9\u05dc\u05d5\u05dd").Blobs;
        Assert.IsTrue(b[1].Position.X < b[0].Position.X);

        using var paint = new SKPaint { Color = SKColors.Black };
        using var bitmap = new SKBitmap(200, 60);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        canvas.DrawText(b[0].Blob, 10, 40, paint);

        var firstInk = 0;
        while (firstInk < 200 && !HasInk(bitmap, firstInk)) firstInk++;

        // a space of a 20 px font is at least 4 px wide in the common fonts, a digit starts 1 or 2 px after its origin
        Assert.IsTrue(firstInk - 10 >= 4, $"the space is at the left of the number, ink starts at {firstInk - 10}");
    }

    [TestMethod]
    [DataRow("\u05e9\u05dc\u05d5\u05dd New York", new[] { 1, 2, 0 })]
    [DataRow("New York \u05e9\u05dc\u05d5\u05dd", new[] { 2, 0, 1 })]
    [DataRow("\u05e9\u05dc\u05d5\u05dd iPhone 15 \u05e2\u05d5\u05dc\u05dd", new[] { 3, 1, 2, 0 })] // the number goes with the name
    [DataRow("15 \u05e2\u05d5\u05dc\u05dd New York", new[] { 2, 3, 1, 0 })] // a number before any name does not
    [DataRow("New York - \u05e9\u05dc\u05d5\u05dd", new[] { 3, 2, 0, 1 })] // a sign at the end of a name does not
    [DataRow("10 20 \u05e9\u05dc\u05d5\u05dd", new[] { 2, 1, 0 })]
    public void LatinNamesKeepTheirOrderInRightToLeftTexts(string text, int[] fromLeftToRight)
    {
        var x = WordsX(text, out var isRTL);
        var order = new int[x.Length];
        for (var i = 0; i < order.Length; i++) order[i] = i;
        System.Array.Sort((float[])x.Clone(), order);

        Assert.IsTrue(isRTL);
        CollectionAssert.AreEqual(fromLeftToRight, order);
    }

    private static bool HasInk(SKBitmap bitmap, int x)
    {
        for (var y = 0; y < bitmap.Height; y++)
            if (bitmap.GetPixel(x, y).Red < 128) return true;

        return false;
    }

    private static DrawingTextExtensions.BlobArray Blobs(string text, float maxWidth = float.MaxValue) =>
        new LabelGeometry { Text = text, TextSize = 20, MaxWidth = maxWidth, Paint = new SolidColorPaint(SKColors.Black) }
            .AsBlobArray();

    private static float[] WordsX(string text, out bool isRTL)
    {
        var label = new LabelGeometry { Text = text, TextSize = 20, Paint = new SolidColorPaint(SKColors.Black) };
        var blobs = label.AsBlobArray();

        isRTL = blobs.IsRTL;
        Assert.IsTrue(blobs.Blobs.Length > 1);

        return System.Array.ConvertAll(blobs.Blobs, b => b.Position.X);
    }
}
