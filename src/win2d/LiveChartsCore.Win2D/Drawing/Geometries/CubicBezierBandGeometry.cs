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
using LiveChartsCore.Drawing.Segments;

namespace LiveChartsCore.Win2D.Drawing.Geometries;

/// <summary>The band between the high and low lines of a range series.</summary>
public class CubicBezierBandGeometry : BaseVectorGeometry, IBandVectorGeometry, IDrawnElement<Win2DDrawingContext>
{
    /// <inheritdoc />
    public LinkedList<Segment> LowCommands { get; } = new();

    /// <inheritdoc cref="IDrawnElement{TDrawingContext}.Draw(TDrawingContext)" />
    public void Draw(Win2DDrawingContext context)
    {
        if (Commands.Count == 0 || LowCommands.Count == 0) return;

        var isValid = true;
        List<Segment>? toRemoveSegments = null;

        context.DrawPath(path =>
        {
            var isFirst = true;
            foreach (var s in Commands)
            {
                s.IsValid = true;
                var cubic = (CubicBezierSegment)s;

                if (isFirst)
                {
                    path.MoveTo(s.Xi, s.Yi);
                    isFirst = false;
                }

                path.CubicTo(s.Xi, s.Yi, cubic.Xm, cubic.Ym, s.Xj, s.Yj);
                isValid = isValid && s.IsValid;
                if (s.IsValid && s.RemoveOnCompleted) (toRemoveSegments ??= []).Add(s);
            }

            var lastLow = LowCommands.Last!.Value;
            path.LineTo(lastLow.Xj, lastLow.Yj);

            var node = LowCommands.Last;
            while (node is not null)
            {
                var s = node.Value;
                s.IsValid = true;
                var cubic = (CubicBezierSegment)s;
                var prev = node.Previous;
                var endX = prev?.Value.Xj ?? s.Xi;
                var endY = prev?.Value.Yj ?? s.Yi;

                path.CubicTo(cubic.Xm, cubic.Ym, s.Xi, s.Yi, endX, endY);
                isValid = isValid && s.IsValid;
                if (s.IsValid && s.RemoveOnCompleted) (toRemoveSegments ??= []).Add(s);
                node = prev;
            }

            path.Close();
        });

        if (toRemoveSegments is not null)
        {
            foreach (var s in toRemoveSegments)
            {
                _ = Commands.Remove(s);
                _ = LowCommands.Remove(s);
                isValid = false;
            }
        }

        if (!isValid) IsValid = false;
    }
}
