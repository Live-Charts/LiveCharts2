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
/// The commands a painter must know. A frame is a list of numbers: a command, then its arguments.
/// </summary>
public enum DrawCommand
{
    /// <summary>Starts a frame: version of the format, width, height.</summary>
    Begin = 1,

    /// <summary>Saves the transform and the clip.</summary>
    Save = 2,

    /// <summary>Goes back to the last saved transform and clip.</summary>
    Restore = 3,

    /// <summary>
    /// Transforms what follows, on top of the current transform: m11, m12, m21, m22, x, y. A point (px, py) goes to
    /// (px * m11 + py * m21 + x, px * m12 + py * m22 + y).
    /// </summary>
    Transform = 4,

    /// <summary>Clips what follows to a rectangle, inside the current clip: left, top, right, bottom.</summary>
    Clip = 5,

    /// <summary>Replaces the whole frame with a color: r, g, b, a.</summary>
    Clear = 6,

    /// <summary>
    /// The paint of the next shapes, written only when it changes: 1 for the outline or 0 to fill, r, g, b, a, thickness of
    /// the outline, <see cref="Painting.StrokeCap"/>, <see cref="Painting.StrokeJoin"/>, miter limit, 1 for smooth edges.
    /// </summary>
    Paint = 20,

    /// <summary>left, top, right, bottom.</summary>
    Rectangle = 50,

    /// <summary>left, top, right, bottom, radius x, radius y.</summary>
    RoundedRectangle = 51,

    /// <summary>center x, center y, radius.</summary>
    Circle = 53,

    /// <summary>x0, y0, x1, y1. A line has no inside, it is always an outline.</summary>
    Line = 54,
}
