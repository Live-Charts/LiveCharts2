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

namespace LiveChartsCore.DrawCommands.Drawing.Geometries;

/// <summary>
/// Defines a geometry of many segments, as the line of a series.
/// </summary>
public abstract class VectorGeometry : BaseVectorGeometry, IDrawnElement<CommandsDrawingContext>
{
    /// <summary>Called to start the path.</summary>
    /// <param name="commands">The writer.</param>
    /// <param name="segment">The first segment.</param>
    protected virtual void OnOpen(CommandsWriter commands, Segment segment)
    {
        var isClosed = ClosingMethod == VectorClosingMethod.CloseToPivot;
        commands.MoveTo(segment.Xi, isClosed ? Pivot : segment.Yi);
        if (isClosed) commands.LineTo(segment.Xi, segment.Yi);
    }

    /// <summary>Called to end the path.</summary>
    /// <param name="commands">The writer.</param>
    /// <param name="segment">The last segment.</param>
    protected virtual void OnClose(CommandsWriter commands, Segment segment)
    {
        if (ClosingMethod != VectorClosingMethod.CloseToPivot) return;
        commands.LineTo(segment.Xj, Pivot);
        commands.Close();
    }

    /// <summary>Called to draw a segment.</summary>
    /// <param name="commands">The writer.</param>
    /// <param name="segment">The segment.</param>
    protected abstract void OnDrawSegment(CommandsWriter commands, Segment segment);

    /// <inheritdoc cref="IDrawnElement{TDrawingContext}.Draw(TDrawingContext)" />
    public void Draw(CommandsDrawingContext context)
    {
        if (Commands.Count == 0) return;

        var commands = context.Commands;
        var isValid = true;
        List<Segment>? completed = null;
        Segment? last = null;

        commands.BeginPath();

        foreach (var segment in Commands)
        {
            segment.IsValid = true;

            if (last is null) OnOpen(commands, segment);
            OnDrawSegment(commands, segment);
            isValid = isValid && segment.IsValid;
            if (segment.IsValid && segment.RemoveOnCompleted) (completed ??= []).Add(segment);
            last = segment;
        }

        OnClose(commands, last!);
        commands.EndPath();
        context.Shape().DrawPath();

        if (completed is not null)
        {
            foreach (var segment in completed) _ = Commands.Remove(segment);
            isValid = false;
        }

        if (!isValid) IsValid = false;
    }
}
