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

/// <summary>A node of a circular sankey (chord) diagram.</summary>
/// <remarks>The corner radius is not supported, Direct2D has no corner path effect.</remarks>
public class SankeyArcSegmentGeometry : BaseSankeyArcSegmentGeometry, IDrawnElement<Win2DDrawingContext>
{
    private const float ToRadians = (float)(Math.PI / 180);

    /// <inheritdoc cref="IDrawnElement{TDrawingContext}.Draw(TDrawingContext)" />
    public void Draw(Win2DDrawingContext context)
    {
        var sweep = SweepAngle;
        if (sweep <= 0f) return;

        var cx = CenterX;
        var cy = CenterY;
        var inner = InnerRadius;
        var outer = OuterRadius;
        var start = StartAngle;

        context.DrawWithColor(Color, () => context.DrawPath(path =>
        {
            path.MoveTo(cx + MathF.Cos(start * ToRadians) * inner, cy + MathF.Sin(start * ToRadians) * inner);
            path.LineTo(cx + MathF.Cos(start * ToRadians) * outer, cy + MathF.Sin(start * ToRadians) * outer);
            path.ArcTo(cx - outer, cy - outer, outer * 2, outer * 2, start, sweep);
            path.LineTo(
                cx + MathF.Cos((start + sweep) * ToRadians) * inner,
                cy + MathF.Sin((start + sweep) * ToRadians) * inner);
            path.ArcTo(cx - inner, cy - inner, inner * 2, inner * 2, start + sweep, -sweep);
            path.Close();
        }));
    }

    /// <inheritdoc />
    public override LvcSize Measure()
    {
        var d = OuterRadius * 2f;
        return new LvcSize(d, d);
    }
}
