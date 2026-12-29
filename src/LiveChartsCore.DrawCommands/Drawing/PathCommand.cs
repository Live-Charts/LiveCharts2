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

namespace LiveChartsCore.DrawCommands.Drawing;

/// <summary>
/// The steps of a path, they are the numbers of <see cref="DrawCommand.Path"/>: a step, then its arguments.
/// </summary>
public enum PathCommand
{
    /// <summary>Starts a shape at a point: x, y.</summary>
    MoveTo = 1,

    /// <summary>A line to a point: x, y.</summary>
    LineTo = 2,

    /// <summary>A quadratic bezier: x and y of the control point, x and y of the end.</summary>
    QuadTo = 3,

    /// <summary>A cubic bezier: x and y of both control points, x and y of the end.</summary>
    CubicTo = 4,

    /// <summary>A line to the start of the shape, it has no arguments.</summary>
    Close = 5,

    /// <summary>
    /// A line to the start of an arc, and the arc: left, top, right and bottom of its ellipse, start angle and sweep angle in
    /// degrees. 0 is at the right, the angles grow clockwise.
    /// </summary>
    Arc = 6,

    /// <summary>
    /// A round corner: x and y of the corner, x and y of a point after it, radius. It is a line to the start of the arc, and
    /// the arc, that touches the line to the corner and the line after it.
    /// </summary>
    ArcToTangent = 7,
}
