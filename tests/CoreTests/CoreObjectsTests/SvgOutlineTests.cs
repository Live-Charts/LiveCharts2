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

using LiveChartsCore.Drawing;
using LiveChartsCore.Motion;
using LiveChartsCore.SkiaSharpView.Drawing;
using LiveChartsCore.SkiaSharpView.Drawing.Geometries;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SkiaSharp;

namespace CoreTests.CoreObjectsTests;

// A svg path is scaled to the size of its geometry, its outline is not: the thickness of the stroke does not depend
// on the units the path is written in, and it is centered on the edge of the shape, as in any other geometry.
[TestClass]
public class SvgOutlineTests
{
    private const int CanvasSize = 100;

    [TestMethod]
    [DataRow(1, false)]
    [DataRow(20, false)]
    [DataRow(40, false)]
    [DataRow(1000, false)]
    [DataRow(1, true)]
    [DataRow(1000, true)]
    public void TheOutlineDoesNotDependOnTheUnitsOfThePath(int units, bool fitToSize)
    {
        using var paint = Stroke();
        var expected = Draw(new RectangleGeometry { X = 30, Y = 30, Width = 40, Height = 40 }, paint);

        using var path = SKPath.ParseSvgPathData($"M0 0H{units}V{units}H0Z");
        var actual = Draw(
            new BaseSVGPathGeometry(path) { X = 30, Y = 30, Width = 40, Height = 40, FitToSize = fitToSize }, paint);

        AssertSame(expected, actual);
    }

    [TestMethod]
    public void AStretchedPathKeepsTheOutline()
    {
        using var paint = Stroke();
        var expected = Draw(new RectangleGeometry { X = 10, Y = 40, Width = 80, Height = 20 }, paint);

        using var path = SKPath.ParseSvgPathData("M0 0H10V10H0Z");
        var actual = Draw(new BaseSVGPathGeometry(path) { X = 10, Y = 40, Width = 80, Height = 20 }, paint);

        AssertSame(expected, actual);
    }

    [TestMethod]
    public void AFilledPathCoversItsWholeSize()
    {
        // the paint of a fill has a stroke width too, it used to shrink the shape.
        using var paint = new SKPaint { Color = SKColors.Black, Style = SKPaintStyle.Fill, StrokeWidth = 4 };
        var expected = Draw(new RectangleGeometry { X = 30, Y = 30, Width = 40, Height = 40 }, paint);

        using var path = SKPath.ParseSvgPathData("M0 0H10V10H0Z");
        var actual = Draw(new BaseSVGPathGeometry(path) { X = 30, Y = 30, Width = 40, Height = 40 }, paint);

        AssertSame(expected, actual);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void APathWithoutHeightIsDrawn(bool fitToSize)
    {
        using var paint = Stroke();
        using var path = SKPath.ParseSvgPathData("M0 0H10");
        var pixels = Draw(
            new BaseSVGPathGeometry(path) { X = 30, Y = 30, Width = 40, Height = 40, FitToSize = fitToSize }, paint);

        Assert.AreEqual(40 * 4, CountPainted(pixels));
    }

    private static SKPaint Stroke() =>
        new() { Color = SKColors.Black, Style = SKPaintStyle.Stroke, StrokeWidth = 4 };

    private static SKColor[] Draw(IDrawnElement<SkiaSharpDrawingContext> geometry, SKPaint paint)
    {
        using var surface = SKSurface.Create(new SKImageInfo(CanvasSize, CanvasSize));
        var context = new SkiaSharpDrawingContext(new CoreMotionCanvas(), surface.Canvas, SKColors.White)
        {
            ActiveSkiaPaint = paint
        };
        surface.Canvas.Clear(SKColors.White);
        geometry.Draw(context);

        using var image = surface.Snapshot();
        using var bitmap = SKBitmap.FromImage(image);
        return bitmap.Pixels;
    }

    private static int CountPainted(SKColor[] pixels)
    {
        var painted = 0;
        foreach (var pixel in pixels) if (pixel.Red < 128) painted++;
        return painted;
    }

    private static void AssertSame(SKColor[] expected, SKColor[] actual)
    {
        var different = 0;
        for (var i = 0; i < expected.Length; i++)
            if ((expected[i].Red < 128) != (actual[i].Red < 128)) different++;

        Assert.IsTrue(CountPainted(expected) > 0);
        Assert.AreEqual(0, different, $"{CountPainted(expected)} pixels expected, {CountPainted(actual)} painted");
    }
}
