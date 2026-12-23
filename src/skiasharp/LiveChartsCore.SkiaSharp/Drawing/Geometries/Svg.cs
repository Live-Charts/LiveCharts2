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

using SkiaSharp;

namespace LiveChartsCore.SkiaSharpView.Drawing.Geometries;

/// <summary>
/// Provides a set of methods to draw SVG paths.
/// </summary>
public static class Svg
{
    /// <summary>
    /// Draws the given path to the canvas, scaled to the given size. The stroke is not scaled, it is centered on the
    /// edge of the shape.
    /// </summary>
    /// <param name="context">The drawing context.</param>
    /// <param name="paint">The paint.</param>
    /// <param name="path">The path.</param>
    /// <param name="x">The x coordinate.</param>
    /// <param name="y">The y coorindate.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="fitToSize">Indicates whether the path should fit the size of the geometry.</param>
    public static void Draw(
        SkiaSharpDrawingContext context,
        SKPaint paint,
        SKPath path,
        float x,
        float y,
        float width,
        float height,
        bool fitToSize = false)
    {
        _ = path.GetTightBounds(out var bounds);

        // by default both axes are scaled by the max dimension of the path.
        var max = bounds.Width < bounds.Height ? bounds.Height : bounds.Width;
        var scaleX = GetScale(width, fitToSize ? bounds.Width : max);
        var scaleY = GetScale(height, fitToSize ? bounds.Height : max);

        // The path is scaled, not the canvas: scaling the canvas also scales the stroke,
        // then the thickness of the outline depends on the units the path is written in.
        var matrix = SKMatrix.CreateScaleTranslation(
            scaleX,
            scaleY,
            x + width / 2f - bounds.MidX * scaleX,
            y + height / 2f - bounds.MidY * scaleY);

        using var scaled = new SKPath();
        path.Transform(matrix, scaled);

        context.Canvas.DrawPath(scaled, paint);
    }

    // a straight line has no size in one of its dimensions, there is nothing to scale there.
    private static float GetScale(float size, float pathSize) =>
        pathSize > 0 ? size / pathSize : 1f;
}
