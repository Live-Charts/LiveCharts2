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
using Microsoft.Graphics.Canvas.Geometry;

namespace LiveChartsCore.Win2D.Drawing;

/// <summary>
/// An SKPath like writer over <see cref="CanvasPathBuilder"/>, Direct2D needs explicit figures
/// (begin, end) and has no "arc to a rectangle" or "arc tangent to two lines", this class adds them.
/// </summary>
public sealed class PathWriter(CanvasPathBuilder builder)
{
    private const float ToRadians = (float)(Math.PI / 180);
    private bool _isOpen;
    private Vector2 _current;
    private Vector2 _figureStart;

    /// <summary>Gets whether nothing was written yet.</summary>
    public bool IsEmpty { get; private set; } = true;

    /// <summary>Gets the current point.</summary>
    public Vector2 Current => _current;

    /// <summary>Starts a new figure at the given point.</summary>
    public void MoveTo(float x, float y)
    {
        End(false);
        builder.BeginFigure(x, y);
        _isOpen = true;
        IsEmpty = false;
        _current = _figureStart = new Vector2(x, y);
    }

    /// <summary>Adds a line to the given point.</summary>
    public void LineTo(float x, float y)
    {
        if (!_isOpen) { MoveTo(x, y); return; }
        builder.AddLine(x, y);
        _current = new Vector2(x, y);
    }

    /// <summary>Adds a cubic bezier.</summary>
    public void CubicTo(float x1, float y1, float x2, float y2, float x3, float y3)
    {
        if (!_isOpen) MoveTo(_current.X, _current.Y);
        builder.AddCubicBezier(new Vector2(x1, y1), new Vector2(x2, y2), new Vector2(x3, y3));
        _current = new Vector2(x3, y3);
    }

    /// <summary>Adds a quadratic bezier.</summary>
    public void QuadTo(float x1, float y1, float x2, float y2)
    {
        if (!_isOpen) MoveTo(_current.X, _current.Y);
        builder.AddQuadraticBezier(new Vector2(x1, y1), new Vector2(x2, y2));
        _current = new Vector2(x2, y2);
    }

    /// <summary>
    /// Adds the arc of the ellipse inscribed in the rectangle, as SKPath.ArcTo(rect, start, sweep, false):
    /// a line joins the current point and the start of the arc.
    /// </summary>
    public void ArcTo(float left, float top, float width, float height, float startAngle, float sweepAngle)
    {
        var rx = width * 0.5f;
        var ry = height * 0.5f;
        var center = new Vector2(left + rx, top + ry);
        var start = center + new Vector2(rx * MathF.Cos(startAngle * ToRadians), ry * MathF.Sin(startAngle * ToRadians));

        if (!_isOpen) MoveTo(start.X, start.Y);
        else if (Vector2.DistanceSquared(start, _current) > 1e-6f) LineTo(start.X, start.Y);

        if (Math.Abs(sweepAngle) < 1e-4f) return;

        // Direct2D needs an end point, a full turn is split in two halves.
        if (Math.Abs(sweepAngle) >= 359.99f)
        {
            var half = sweepAngle / 2f;
            ArcTo(left, top, width, height, startAngle, half);
            ArcTo(left, top, width, height, startAngle + half, sweepAngle - half);
            return;
        }

        var endAngle = (startAngle + sweepAngle) * ToRadians;
        var end = center + new Vector2(rx * MathF.Cos(endAngle), ry * MathF.Sin(endAngle));

        builder.AddArc(
            end, rx, ry, 0,
            sweepAngle > 0 ? CanvasSweepDirection.Clockwise : CanvasSweepDirection.CounterClockwise,
            Math.Abs(sweepAngle) > 180 ? CanvasArcSize.Large : CanvasArcSize.Small);

        _current = end;
    }

    /// <summary>Adds an SVG elliptical arc to the given point.</summary>
    public void ArcTo(float rx, float ry, float rotation, bool largeArc, bool clockwise, float x, float y)
    {
        if (!_isOpen) MoveTo(_current.X, _current.Y);
        builder.AddArc(
            new Vector2(x, y), rx, ry, rotation * ToRadians,
            clockwise ? CanvasSweepDirection.Clockwise : CanvasSweepDirection.CounterClockwise,
            largeArc ? CanvasArcSize.Large : CanvasArcSize.Small);
        _current = new Vector2(x, y);
    }

    /// <summary>
    /// Adds an arc of the given radius tangent to the line from the current point to (x1, y1) and to the
    /// line from (x1, y1) to (x2, y2), as SKPath.ArcTo(p1, p2, radius) and the HTML canvas arcTo.
    /// </summary>
    public void ArcTo(float x1, float y1, float x2, float y2, float radius)
    {
        if (!_isOpen) MoveTo(_current.X, _current.Y);

        var p0 = _current;
        var p1 = new Vector2(x1, y1);
        var p2 = new Vector2(x2, y2);

        var d0 = Vector2.Normalize(p0 - p1);
        var d2 = Vector2.Normalize(p2 - p1);
        var cos = Vector2.Dot(d0, d2);

        // collinear points or a zero radius, Skia draws a line to p1.
        if (radius <= 0 || float.IsNaN(cos) || Math.Abs(cos) > 0.99999f)
        {
            LineTo(x1, y1);
            return;
        }

        var angle = MathF.Acos(cos);
        var distance = radius / MathF.Tan(angle / 2f);
        var t0 = p1 + d0 * distance;
        var t2 = p1 + d2 * distance;

        LineTo(t0.X, t0.Y);

        var cross = d0.X * d2.Y - d0.Y * d2.X;
        builder.AddArc(
            t2, radius, radius, 0,
            cross > 0 ? CanvasSweepDirection.CounterClockwise : CanvasSweepDirection.Clockwise,
            CanvasArcSize.Small);
        _current = t2;
    }

    /// <summary>Closes the current figure.</summary>
    public void Close()
    {
        End(true);
        _current = _figureStart;
    }

    /// <summary>Ends the current figure, open or closed.</summary>
    public void End(bool closed)
    {
        if (!_isOpen) return;
        builder.EndFigure(closed ? CanvasFigureLoop.Closed : CanvasFigureLoop.Open);
        _isOpen = false;
    }
}
