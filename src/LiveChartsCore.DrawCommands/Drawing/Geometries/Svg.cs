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

namespace LiveChartsCore.DrawCommands.Drawing.Geometries;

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
    /// <param name="path">The path.</param>
    /// <param name="x">The x coordinate.</param>
    /// <param name="y">The y coorindate.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="fitToSize">Indicates whether the path should fit the size of the geometry.</param>
    public static void Draw(
        CommandsDrawingContext context,
        CommandsPath path,
        float x,
        float y,
        float width,
        float height,
        bool fitToSize = false)
    {
        var (left, top, right, bottom) = path.Bounds;
        var (pathWidth, pathHeight) = (right - left, bottom - top);

        // by default both axes are scaled by the max dimension of the path.
        var max = Math.Max(pathWidth, pathHeight);
        var scaleX = GetScale(width, fitToSize ? pathWidth : max);
        var scaleY = GetScale(height, fitToSize ? pathHeight : max);

        // the path is scaled, not the context, then the outline keeps its thickness.
        context.Shape().DrawPath(
            path, scaleX, scaleY,
            x + width / 2f - (left + right) / 2f * scaleX,
            y + height / 2f - (top + bottom) / 2f * scaleY);
    }

    // a straight line has no size in one of its dimensions, there is nothing to scale there.
    private static float GetScale(float size, float pathSize) =>
        pathSize > 0 ? size / pathSize : 1f;
}
