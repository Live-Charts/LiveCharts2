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

using System.Numerics;
using LiveChartsCore.Drawing;
using LiveChartsCore.DrawCommands.Painting;

namespace LiveChartsCore.DrawCommands.Drawing;

/// <summary>
/// Writes the commands of a frame, see <see cref="DrawCommand"/>.
/// </summary>
public sealed class CommandsWriter
{
    /// <summary>The version of the format, it changes when a painter must change.</summary>
    public const int Version = 1;

    private float[] _data = new float[1024];
    private DrawStyle? _lastStyle;

    /// <summary>Gets the count of numbers in the frame.</summary>
    public int Count { get; private set; }

    /// <summary>Gets the frame, it is valid until the next one starts.</summary>
    public ReadOnlySpan<float> Frame => _data.AsSpan(0, Count);

    /// <summary>Starts a new frame.</summary>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    public void Begin(float width, float height)
    {
        Count = 0;
        _lastStyle = null;
        Write(DrawCommand.Begin, Version, width, height);
    }

    /// <summary>Saves the transform and the clip.</summary>
    public void Save() => Write(DrawCommand.Save);

    /// <summary>Goes back to the last saved transform and clip.</summary>
    public void Restore() => Write(DrawCommand.Restore);

    /// <summary>Transforms what follows.</summary>
    /// <param name="m">The matrix.</param>
    public void Transform(in Matrix3x2 m) => Write(DrawCommand.Transform, m.M11, m.M12, m.M21, m.M22, m.M31, m.M32);

    /// <summary>Clips what follows.</summary>
    /// <param name="clip">The rectangle.</param>
    public void Clip(LvcRectangle clip) =>
        Write(DrawCommand.Clip, clip.X, clip.Y, clip.X + clip.Width, clip.Y + clip.Height);

    /// <summary>Clears the frame.</summary>
    /// <param name="color">The color.</param>
    public void Clear(LvcColor color) => Write(DrawCommand.Clear, color.R, color.G, color.B, color.A);

    /// <summary>Sets the paint of the next shapes, nothing is written when it is the current one.</summary>
    /// <param name="style">The paint.</param>
    public void UsePaint(in DrawStyle style)
    {
        if (_lastStyle == style) return;
        _lastStyle = style;

        var c = style.Color;
        Write(
            DrawCommand.Paint, style.IsStroke ? 1 : 0, c.R, c.G, c.B, c.A, style.StrokeThickness, (int)style.StrokeCap,
            (int)style.StrokeJoin, style.StrokeMiter, style.IsAntialias ? 1 : 0);
    }

    /// <summary>Draws a rectangle.</summary>
    public void Rectangle(float x, float y, float width, float height) =>
        Write(DrawCommand.Rectangle, x, y, x + width, y + height);

    /// <summary>Draws a rounded rectangle.</summary>
    public void RoundedRectangle(float x, float y, float width, float height, LvcPoint radius) =>
        Write(DrawCommand.RoundedRectangle, x, y, x + width, y + height, radius.X, radius.Y);

    /// <summary>Draws a circle.</summary>
    public void Circle(float centerX, float centerY, float radius) => Write(DrawCommand.Circle, centerX, centerY, radius);

    /// <summary>Draws a line.</summary>
    public void Line(float x0, float y0, float x1, float y1) => Write(DrawCommand.Line, x0, y0, x1, y1);

    private void Write(DrawCommand command, params ReadOnlySpan<float> arguments)
    {
        var count = Count + 1 + arguments.Length;
        if (count > _data.Length) Array.Resize(ref _data, Math.Max(_data.Length * 2, count));

        _data[Count] = (float)command;
        arguments.CopyTo(_data.AsSpan(Count + 1));
        Count = count;
    }
}
