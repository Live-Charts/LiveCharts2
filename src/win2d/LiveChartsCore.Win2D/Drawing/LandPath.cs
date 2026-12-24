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
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Geometry;

namespace LiveChartsCore.Win2D.Drawing;

/// <summary>
/// The outline of a land: polygons (and circles) kept in managed memory, the Win2D counterpart of
/// the SKPath a SkiaSharp land caches. Direct2D geometries are immutable and belong to a device, a
/// <see cref="LandPath"/> can be refilled in place on every frame (orthographic rotation) and tested
/// for hits without a device; <see cref="Geometries.LandAreaGeometry"/> turns it into a
/// <see cref="CanvasGeometry"/> only when it changes.
/// </summary>
public sealed class LandPath
{
    private readonly List<Vector2> _points = [];
    private readonly List<(int Start, int Count, bool Closed)> _figures = [];
    private readonly List<(Vector2 Center, float Radius)> _circles = [];
    private int _figureStart = -1;

    /// <summary>Gets a number that changes every time the path changes.</summary>
    public int Version { get; private set; }

    /// <summary>Gets whether the path has no figures.</summary>
    public bool IsEmpty => _points.Count == 0 && _circles.Count == 0;

    /// <summary>Removes every figure.</summary>
    public void Reset()
    {
        _points.Clear();
        _figures.Clear();
        _circles.Clear();
        _figureStart = -1;
        Version++;
    }

    /// <summary>Starts a new figure at the given point.</summary>
    public void MoveTo(float x, float y)
    {
        EndFigure(false);
        _figureStart = _points.Count;
        _points.Add(new Vector2(x, y));
        Version++;
    }

    /// <summary>Adds a line to the given point, the first point starts a figure.</summary>
    public void LineTo(float x, float y)
    {
        if (_figureStart < 0) { MoveTo(x, y); return; }
        _points.Add(new Vector2(x, y));
        Version++;
    }

    /// <summary>Closes the current figure.</summary>
    public void Close()
    {
        EndFigure(true);
        Version++;
    }

    /// <summary>Adds a circle.</summary>
    public void AddCircle(float cx, float cy, float radius)
    {
        EndFigure(false);
        _circles.Add((new Vector2(cx, cy), radius));
        Version++;
    }

    /// <summary>
    /// Gets whether the point is inside the path, with the non zero winding rule (the SKPath default).
    /// Open figures count as closed, as when they are filled.
    /// </summary>
    public bool Contains(float x, float y)
    {
        var winding = 0;

        foreach (var (start, count, _) in Figures())
        {
            if (count < 3) continue;

            for (var i = 0; i < count; i++)
            {
                var a = _points[start + i];
                var b = _points[start + (i + 1) % count];

                if (a.Y <= y)
                {
                    if (b.Y > y && Cross(a, b, x, y) > 0) winding++;
                }
                else
                {
                    if (b.Y <= y && Cross(a, b, x, y) < 0) winding--;
                }
            }
        }

        foreach (var (center, radius) in _circles)
            if (Vector2.DistanceSquared(center, new Vector2(x, y)) <= radius * radius) winding++;

        return winding != 0;
    }

    /// <summary>Builds a Direct2D geometry from the path, the caller disposes it.</summary>
    /// <param name="resourceCreator">The device, or a drawing session.</param>
    public CanvasGeometry ToGeometry(ICanvasResourceCreator resourceCreator)
    {
        using var builder = new CanvasPathBuilder(resourceCreator);
        builder.SetFilledRegionDetermination(CanvasFilledRegionDetermination.Winding);

        foreach (var (start, count, closed) in Figures())
        {
            builder.BeginFigure(_points[start]);
            for (var i = 1; i < count; i++) builder.AddLine(_points[start + i]);
            builder.EndFigure(closed ? CanvasFigureLoop.Closed : CanvasFigureLoop.Open);
        }

        foreach (var (center, radius) in _circles)
        {
            // Direct2D needs an end point for an arc, a circle is two halves.
            builder.BeginFigure(center.X + radius, center.Y);
            builder.AddArc(new Vector2(center.X - radius, center.Y), radius, radius, 0,
                CanvasSweepDirection.Clockwise, CanvasArcSize.Small);
            builder.AddArc(new Vector2(center.X + radius, center.Y), radius, radius, 0,
                CanvasSweepDirection.Clockwise, CanvasArcSize.Small);
            builder.EndFigure(CanvasFigureLoop.Closed);
        }

        return CanvasGeometry.CreatePath(builder);
    }

    // the ended figures and the one still open.
    private IEnumerable<(int Start, int Count, bool Closed)> Figures()
    {
        foreach (var figure in _figures) yield return figure;
        if (_figureStart >= 0) yield return (_figureStart, _points.Count - _figureStart, false);
    }

    private void EndFigure(bool closed)
    {
        if (_figureStart < 0) return;
        _figures.Add((_figureStart, _points.Count - _figureStart, closed));
        _figureStart = -1;
    }

    // > 0 when (x, y) is left of the line a -> b.
    private static float Cross(Vector2 a, Vector2 b, float x, float y) =>
        (b.X - a.X) * (y - a.Y) - (x - a.X) * (b.Y - a.Y);
}
