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

namespace LiveChartsCore.Win2D.Drawing.Geometries;

/// <summary>A link of a circular sankey (chord) diagram.</summary>
public class SankeyChordRibbonGeometry : BaseSankeyChordRibbonGeometry, IDrawnElement<Win2DDrawingContext>
{
    private const float ToDegrees = (float)(180.0 / Math.PI);

    /// <inheritdoc cref="IDrawnElement{TDrawingContext}.Draw(TDrawingContext)" />
    public void Draw(Win2DDrawingContext context)
    {
        var cx = CenterX;
        var cy = CenterY;
        var dx = SourceP0X - cx;
        var dy = SourceP0Y - cy;
        var r = MathF.Sqrt(dx * dx + dy * dy);

        var sp1Angle = MathF.Atan2(SourceP1Y - cy, SourceP1X - cx) * ToDegrees;
        var sp0Angle = MathF.Atan2(SourceP0Y - cy, SourceP0X - cx) * ToDegrees;
        var tp0Angle = MathF.Atan2(TargetP0Y - cy, TargetP0X - cx) * ToDegrees;
        var tp1Angle = MathF.Atan2(TargetP1Y - cy, TargetP1X - cx) * ToDegrees;

        var targetSweep = NormalizeSweep(tp1Angle - tp0Angle);
        var sourceCloseSweep = NormalizeSweep(sp0Angle - sp1Angle);

        context.DrawWithColor(Color, () => context.DrawPath(path =>
        {
            path.MoveTo(SourceP0X, SourceP0Y);
            path.CubicTo(cx, cy, cx, cy, TargetP0X, TargetP0Y);
            path.ArcTo(cx - r, cy - r, r * 2, r * 2, tp0Angle, targetSweep);
            path.CubicTo(cx, cy, cx, cy, SourceP1X, SourceP1Y);
            path.ArcTo(cx - r, cy - r, r * 2, r * 2, sp1Angle, sourceCloseSweep);
            path.Close();
        }));
    }

    /// <inheritdoc />
    public override LvcSize Measure()
    {
        var minX = Math.Min(Math.Min(SourceP0X, SourceP1X), Math.Min(TargetP0X, TargetP1X));
        var maxX = Math.Max(Math.Max(SourceP0X, SourceP1X), Math.Max(TargetP0X, TargetP1X));
        var minY = Math.Min(Math.Min(SourceP0Y, SourceP1Y), Math.Min(TargetP0Y, TargetP1Y));
        var maxY = Math.Max(Math.Max(SourceP0Y, SourceP1Y), Math.Max(TargetP0Y, TargetP1Y));
        return new LvcSize(maxX - minX, maxY - minY);
    }

    private static float NormalizeSweep(float sweep)
    {
        while (sweep > 180f) sweep -= 360f;
        while (sweep < -180f) sweep += 360f;
        return sweep;
    }
}
