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

/// <summary>The line and area of a step line series.</summary>
public class StepLineAreaGeometry : VectorGeometry
{
    private bool _isFirst = true;

    /// <inheritdoc />
    protected override void OnDrawSegment(Win2DDrawingContext context, PathWriter path, Segment segment)
    {
        if (_isFirst)
        {
            _isFirst = false;
            return;
        }

        path.LineTo(segment.Xj, segment.Yi);
        path.LineTo(segment.Xj, segment.Yj);
    }

    /// <inheritdoc />
    protected override void OnOpen(Win2DDrawingContext context, PathWriter path, Segment segment)
    {
        if (ClosingMethod == VectorClosingMethod.NotClosed)
        {
            path.MoveTo(segment.Xj, segment.Yj);
            return;
        }

        if (ClosingMethod == VectorClosingMethod.CloseToPivot)
        {
            path.MoveTo(segment.Xj, Pivot);
            path.LineTo(segment.Xj, segment.Yj);
        }
    }

    /// <inheritdoc />
    protected override void OnClose(Win2DDrawingContext context, PathWriter path, Segment segment)
    {
        _isFirst = true;

        if (ClosingMethod == VectorClosingMethod.CloseToPivot)
        {
            path.LineTo(segment.Xj, Pivot);
            path.Close();
        }
    }
}
