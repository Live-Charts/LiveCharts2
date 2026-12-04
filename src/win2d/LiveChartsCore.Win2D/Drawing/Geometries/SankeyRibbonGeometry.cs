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

/// <summary>A link of a sankey diagram.</summary>
public class SankeyRibbonGeometry : BaseSankeyRibbonGeometry, IDrawnElement<Win2DDrawingContext>
{
    /// <inheritdoc cref="IDrawnElement{TDrawingContext}.Draw(TDrawingContext)" />
    public void Draw(Win2DDrawingContext context)
    {
        var sx = SourceX;
        var sy0 = SourceY0;
        var sy1 = SourceY1;
        var tx = TargetX;
        var ty0 = TargetY0;
        var ty1 = TargetY1;
        var mx = (sx + tx) * 0.5f;

        context.DrawWithColor(Color, () => context.DrawPath(path =>
        {
            path.MoveTo(sx, sy0);
            path.CubicTo(mx, sy0, mx, ty0, tx, ty0);
            path.LineTo(tx, ty1);
            path.CubicTo(mx, ty1, mx, sy1, sx, sy1);
            path.Close();
        }));
    }

    /// <inheritdoc />
    public override LvcSize Measure()
    {
        var w = TargetX - SourceX;
        var top = SourceY0 < TargetY0 ? SourceY0 : TargetY0;
        var bottom = SourceY1 > TargetY1 ? SourceY1 : TargetY1;
        return new LvcSize(w > 0 ? w : 0, bottom - top);
    }
}
