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

namespace LiveChartsCore.DrawCommands.Drawing.Geometries;

/// <summary>
/// A sankey ribbon. Draws a closed Bezier band
/// from the source node's right edge (at the SourceY0..SourceY1 band) to the
/// target node's left edge (at the TargetY0..TargetY1 band), with the two
/// cubic curves' control points placed at the horizontal midpoint — the
/// classic d3-sankey ribbon shape.
/// </summary>
public class SankeyRibbonGeometry : BaseSankeyRibbonGeometry, IDrawnElement<CommandsDrawingContext>
{
    /// <inheritdoc cref="IDrawnElement{TDrawingContext}.Draw(TDrawingContext)" />
    public void Draw(CommandsDrawingContext context)
    {
        var sx = SourceX;
        var sy0 = SourceY0;
        var sy1 = SourceY1;
        var tx = TargetX;
        var ty0 = TargetY0;
        var ty1 = TargetY1;

        // Control points at the horizontal midpoint give the standard
        // S-curve shape that doesn't overshoot either node's interior.
        var mx = (sx + tx) * 0.5f;

        var commands = context.Commands;
        commands.BeginPath();

        commands.MoveTo(sx, sy0);
        commands.CubicTo(mx, sy0, mx, ty0, tx, ty0); // top edge
        commands.LineTo(tx, ty1);
        commands.CubicTo(mx, ty1, mx, sy1, sx, sy1); // bottom edge (reversed)
        commands.Close();

        // a ribbon can have its own color
        commands.EndPath();
        commands.UsePaint(context.GetStyle(Color));
        commands.DrawPath();
    }

    /// <inheritdoc cref="DrawnGeometry.Measure()" />
    public override LvcSize Measure()
    {
        var w = TargetX - SourceX;
        var top = SourceY0 < TargetY0 ? SourceY0 : TargetY0;
        var bottom = SourceY1 > TargetY1 ? SourceY1 : TargetY1;
        return new LvcSize(w > 0 ? w : 0, bottom - top);
    }
}
