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

/// <summary>
/// A path built from segments (line and area series). Direct2D paths are immutable, the path is
/// built on every frame, as the SkiaSharp backend refills its SKPath.
/// </summary>
public abstract class VectorGeometry : BaseVectorGeometry, IDrawnElement<Win2DDrawingContext>
{
    /// <summary>Called for the first segment.</summary>
    protected abstract void OnOpen(Win2DDrawingContext context, PathWriter path, Segment segment);

    /// <summary>Called after the last segment.</summary>
    protected abstract void OnClose(Win2DDrawingContext context, PathWriter path, Segment segment);

    /// <summary>Called for each segment.</summary>
    protected abstract void OnDrawSegment(Win2DDrawingContext context, PathWriter path, Segment segment);

    /// <inheritdoc cref="IDrawnElement{TDrawingContext}.Draw(TDrawingContext)" />
    public void Draw(Win2DDrawingContext context)
    {
        if (Commands.Count == 0) return;

        var isValid = true;
        List<Segment>? toRemoveSegments = null;

        context.DrawPath(path =>
        {
            var isFirst = true;
            Segment? last = null;

            foreach (var segment in Commands)
            {
                segment.IsValid = true;

                if (isFirst)
                {
                    isFirst = false;
                    OnOpen(context, path, segment);
                }

                OnDrawSegment(context, path, segment);
                isValid = isValid && segment.IsValid;

                if (segment.IsValid && segment.RemoveOnCompleted)
                    (toRemoveSegments ??= []).Add(segment);

                last = segment;
            }

            if (last is not null) OnClose(context, path, last);
        });

        if (toRemoveSegments is not null)
        {
            foreach (var segment in toRemoveSegments)
            {
                _ = Commands.Remove(segment);
                isValid = false;
            }
        }

        if (!isValid) IsValid = false;
    }
}
