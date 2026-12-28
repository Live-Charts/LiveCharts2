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
/// Defines an area drawin using bezier segments.
/// </summary>
public class StepLineAreaGeometry : VectorGeometry
{
    private bool _isFirst = true;

    /// <inheritdoc cref="VectorGeometry.OnOpen(CommandsWriter, Segment)"/>
    protected override void OnOpen(CommandsWriter commands, Segment segment)
    {
        _isFirst = true;
        var isClosed = ClosingMethod == VectorClosingMethod.CloseToPivot;
        commands.MoveTo(segment.Xj, isClosed ? Pivot : segment.Yj);
        if (isClosed) commands.LineTo(segment.Xj, segment.Yj);
    }

    /// <inheritdoc cref="VectorGeometry.OnDrawSegment(CommandsWriter, Segment)"/>
    protected override void OnDrawSegment(CommandsWriter commands, Segment segment)
    {
        if (!_isFirst)
        {
            commands.LineTo(segment.Xj, segment.Yi);
            commands.LineTo(segment.Xj, segment.Yj);
        }

        _isFirst = false;
    }
}
