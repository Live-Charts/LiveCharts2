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
    /// Defines a linear gradient: id, x and y of the start, x and y of the end, what to draw out of it
    /// (<see cref="Painting.GradientTileMode"/>), count of colors, and for each color: red, green, blue, alpha, position from
    /// 0 to 1.
    /// </summary>
    LinearGradient = 10,

    /// <summary>
    /// Defines a radial gradient: id, x and y of the center, radius, and then the same as in a linear one.
    /// </summary>
    RadialGradient = 11,

    /// <summary>Defines a shadow: id, x, y, blur in x, blur in y, red, green, blue, alpha.</summary>
    DropShadow = 12,

    /// <summary>Defines a blur: id, blur in x, blur in y.</summary>
    Blur = 13,

    /// <summary>Defines a filter that draws the result of others, one over the other: id, count, ids.</summary>
    MergeFilters = 14,

    /// <summary>Defines the dashes of an outline: id, where they start, count, lengths of the lines and the spaces.</summary>
    Dash = 15,

    /// <summary>
    /// Defines a path: id, count of the numbers that follow, and the numbers, see <see cref="PathCommand"/>.
    /// </summary>
    Path = 16,

    /// <summary>
    /// Defines a font: id, weight (400 is normal, 700 is bold), 1 for italic, size, count of characters of its family, and the
    /// characters.
    /// </summary>
    Font = 17,

    /// <summary>Defines an effect that rounds the corners of a path: id, radius.</summary>
    RoundCorners = 18,

    /// <summary>
    /// The paint of the next shapes, written only when it changes: 1 for the outline or 0 to fill, r, g, b, a, thickness of
    /// the outline, <see cref="Painting.StrokeCap"/>, <see cref="Painting.StrokeJoin"/>, miter limit, 1 for smooth edges, and the ids of its
    /// gradient, its filter and its dashes (or its round corners), -1 when it has none. A gradient replaces the color, it only uses its alpha.
    /// </summary>
    Paint = 20,

    /// <summary>left, top, right, bottom.</summary>
    Rectangle = 50,

    /// <summary>left, top, right, bottom, radius x, radius y.</summary>
    RoundedRectangle = 51,

    /// <summary>An ellipse: left, top, right, bottom.</summary>
    Oval = 52,

    /// <summary>center x, center y, radius.</summary>
    Circle = 53,

    /// <summary>x0, y0, x1, y1. A line has no inside, it is always an outline.</summary>
    Line = 54,

    /// <summary>
    /// Draws a path: id, scale in x, scale in y, x, y. The path is scaled and then moved, its outline keeps its thickness.
    /// </summary>
    DrawPath = 55,

    /// <summary>
    /// Draws a word, or a text in one line: id of the font, x of its left side, y of its baseline, 1 when it is written from
    /// right to left, count of characters, and for each one: the character (a unicode code point), and its width.
    /// A painter that finds the place of the characters by itself does not need the widths.
    /// </summary>
    Text = 56,
}
