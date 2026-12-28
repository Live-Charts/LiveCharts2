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

namespace LiveChartsCore.DrawCommands.Drawing;

/// <summary>
/// A path that is kept between frames, as an SVG icon or a country of a map.
/// </summary>
public sealed class CommandsPath
{
    private (Vector2 Min, Vector2 Max)? _bounds;

    internal List<float> Numbers { get; } = [];

    internal int Version { get; private set; }

    /// <summary>Gets the smallest rectangle that contains the path: left, top, right, bottom.</summary>
    public (float Left, float Top, float Right, float Bottom) Bounds
    {
        get
        {
            var (min, max) = _bounds ??= GetBounds();
            return (min.X, min.Y, max.X, max.Y);
        }
    }

    /// <summary>Reads a path written as SVG path data.</summary>
    /// <param name="svg">The path data, for example "M 0 0 L 10 0 L 5 10 Z".</param>
    /// <returns>The path, null when the text is not a valid path.</returns>
    public static CommandsPath? Parse(string svg)
    {
        var path = new CommandsPath();
        return new SvgPathReader(svg, path).Read() ? path : null;
    }

    /// <summary>Removes everything from the path.</summary>
    public void Reset()
    {
        Numbers.Clear();
        OnChanged();
    }

    /// <summary>Starts a new shape at a point.</summary>
    public void MoveTo(float x, float y) => Add(PathCommand.MoveTo, x, y);

    /// <summary>Adds a line.</summary>
    public void LineTo(float x, float y) => Add(PathCommand.LineTo, x, y);

    /// <summary>Adds a quadratic bezier.</summary>
    public void QuadTo(float x1, float y1, float x, float y) => Add(PathCommand.QuadTo, x1, y1, x, y);

    /// <summary>Adds a cubic bezier.</summary>
    public void CubicTo(float x1, float y1, float x2, float y2, float x, float y) =>
        Add(PathCommand.CubicTo, x1, y1, x2, y2, x, y);

    /// <summary>Adds a circle, a shape by itself.</summary>
    /// <param name="centerX">The x coordinate of the center.</param>
    /// <param name="centerY">The y coordinate of the center.</param>
    /// <param name="radius">The radius.</param>
    public void Circle(float centerX, float centerY, float radius)
    {
        var (left, top, right, bottom) = (centerX - radius, centerY - radius, centerX + radius, centerY + radius);

        MoveTo(right, centerY);
        Add(PathCommand.Arc, left, top, right, bottom, 0, 180);
        Add(PathCommand.Arc, left, top, right, bottom, 180, 180);
        Close();
    }

    /// <summary>Closes the shape.</summary>
    public void Close() => Add(PathCommand.Close);

    /// <summary>Gets whether a point is inside the path.</summary>
    public bool Contains(float x, float y)
    {
        var winding = 0;

        ForEachLine((a, b) =>
        {
            if (a.Y <= y == b.Y <= y) return;
            var side = (b.X - a.X) * (y - a.Y) - (x - a.X) * (b.Y - a.Y);
            if (a.Y <= y && side > 0) winding++;
            else if (a.Y > y && side < 0) winding--;
        });

        return winding != 0;
    }

    private void Add(PathCommand command, params ReadOnlySpan<float> arguments)
    {
        Numbers.Add((float)command);
        foreach (var argument in arguments) Numbers.Add(argument);
        OnChanged();
    }

    private void OnChanged()
    {
        Version++;
        _bounds = null;
    }

    private (Vector2 Min, Vector2 Max) GetBounds()
    {
        var min = new Vector2(float.MaxValue);
        var max = new Vector2(float.MinValue);
        void Include(Vector2 p) => (min, max) = (Vector2.Min(min, p), Vector2.Max(max, p));

        ForEachCurve((from, command, a, b, to) =>
        {
            Include(to);
            if (command != PathCommand.CubicTo) return;

            // where the curve turns back
            Span<float> turns = stackalloc float[4];
            var n = GetTurns(from.X, a.X, b.X, to.X, turns);
            n += GetTurns(from.Y, a.Y, b.Y, to.Y, turns[n..]);
            foreach (var t in turns[..n]) Include(GetCubicPoint(from, a, b, to, t));
        });

        return min.X > max.X ? default : (min, max);
    }

    // the curves as lines, every shape is closed
    private void ForEachLine(Action<Vector2, Vector2> onLine)
    {
        const int steps = 16;
        var start = Vector2.Zero;

        ForEachCurve((from, command, a, b, to) =>
        {
            if (command == PathCommand.MoveTo)
            {
                onLine(from, start);
                start = to;
                return;
            }

            if (command == PathCommand.LineTo)
            {
                onLine(from, to);
                return;
            }

            var previous = from;
            for (var i = 1; i <= steps; i++)
            {
                var point = GetCubicPoint(from, a, b, to, i / (float)steps);
                onLine(previous, point);
                previous = point;
            }
        });
    }
    // every curve as a cubic one
    private void ForEachCurve(Action<Vector2, PathCommand, Vector2, Vector2, Vector2> onCurve)
    {
        var n = Numbers;
        Vector2 current = default, start = default;

        for (var i = 0; i < n.Count;)
        {
            var command = (PathCommand)n[i++];
            Vector2 Point(int index) => new(n[i + 2 * index], n[i + 2 * index + 1]);

            switch (command)
            {
                case PathCommand.MoveTo:
                    onCurve(current, command, default, default, Point(0));
                    current = start = Point(0);
                    i += 2;
                    break;
                case PathCommand.LineTo:
                    onCurve(current, command, default, default, Point(0));
                    current = Point(0);
                    i += 2;
                    break;
                case PathCommand.QuadTo:
                    var (corner, end) = (Point(0), Point(1));
                    onCurve(current, PathCommand.CubicTo, current + (corner - current) * 2 / 3, end + (corner - end) * 2 / 3, end);
                    current = end;
                    i += 4;
                    break;
                case PathCommand.CubicTo:
                    onCurve(current, command, Point(0), Point(1), Point(2));
                    current = Point(2);
                    i += 6;
                    break;
                case PathCommand.Arc:
                    var (min, max, angle, sweep) = (Point(0), Point(1), n[i + 4], n[i + 5]);
                    AddArc((min + max) / 2, (max - min) / 2, angle * MathF.PI / 180, sweep * MathF.PI / 180);
                    i += 6;
                    break;
                case PathCommand.Close:
                    onCurve(current, PathCommand.LineTo, default, default, start);
                    current = start;
                    break;
                default:
                    throw new NotSupportedException($"{command} is not supported in a {nameof(CommandsPath)}.");
            }
        }

        // the last shape, when it was not closed
        onCurve(current, PathCommand.MoveTo, default, default, start);

        // a line to its start, and a curve for each quarter
        void AddArc(Vector2 center, Vector2 radius, float angle, float sweep)
        {
            var count = Math.Max(1, (int)MathF.Ceiling(MathF.Abs(sweep) / (MathF.PI / 2) - 0.001f));
            var step = sweep / count;
            var handle = 4f / 3 * MathF.Tan(step / 4);

            var from = Unit(angle);
            onCurve(current, PathCommand.LineTo, default, default, center + from * radius);

            for (var quarter = 1; quarter <= count; quarter++)
            {
                var to = Unit(angle + quarter * step);
                onCurve(
                    center + from * radius, PathCommand.CubicTo,
                    center + (from + handle * new Vector2(-from.Y, from.X)) * radius,
                    center + (to - handle * new Vector2(-to.Y, to.X)) * radius, center + to * radius);
                from = to;
            }

            current = center + from * radius;
        }

        static Vector2 Unit(float angle) => new(MathF.Cos(angle), MathF.Sin(angle));
    }

    private static Vector2 GetCubicPoint(Vector2 from, Vector2 a, Vector2 b, Vector2 to, float t)
    {
        var u = 1 - t;
        return from * (u * u * u) + a * (3 * u * u * t) + b * (3 * u * t * t) + to * (t * t * t);
    }

    // the derivative of a cubic bezier is zero, a quadratic equation
    private static int GetTurns(double p0, double p1, double p2, double p3, Span<float> turns)
    {
        var a = p3 - 3 * p2 + 3 * p1 - p0;
        var b = 2 * (p2 - 2 * p1 + p0);
        var c = p1 - p0;
        var count = 0;

        if (Math.Abs(a) < 1e-9)
        {
            if (Math.Abs(b) > 1e-12) Add(-c / b, turns);
            return count;
        }

        var discriminant = b * b - 4 * a * c;
        if (discriminant < 0) return 0;

        var root = Math.Sqrt(discriminant);
        Add((-b + root) / (2 * a), turns);
        Add((-b - root) / (2 * a), turns);
        return count;

        void Add(double t, Span<float> result)
        {
            if (t is > 0 and < 1) result[count++] = (float)t;
        }
    }
}
