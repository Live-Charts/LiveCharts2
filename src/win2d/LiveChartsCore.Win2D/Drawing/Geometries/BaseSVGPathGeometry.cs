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
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Geometry;

namespace LiveChartsCore.Win2D.Drawing.Geometries;

/// <summary>
/// A geometry drawn from SVG path data, scaled to its bounds.
/// </summary>
public class BaseSVGPathGeometry : BoundedDrawnGeometry, IDrawnElement<Win2DDrawingContext>
{
    private CanvasGeometry? _geometry;
    private CanvasDevice? _geometryDevice;
    private SvgPathData? _geometryPath;

    /// <summary>Initializes a new instance of the <see cref="BaseSVGPathGeometry"/> class.</summary>
    public BaseSVGPathGeometry()
    { }

    /// <summary>Initializes a new instance of the <see cref="BaseSVGPathGeometry"/> class.</summary>
    public BaseSVGPathGeometry(SvgPathData path)
    {
        Path = path;
    }

    /// <summary>Gets or sets the path.</summary>
    public SvgPathData? Path { get; set; }

    /// <summary>Gets or sets whether the path stretches to fill the bounds, otherwise it keeps its aspect ratio.</summary>
    public bool FitToSize { get; set; } = false;

    /// <inheritdoc cref="IDrawnElement{TDrawingContext}.Draw(TDrawingContext)" />
    public virtual void Draw(Win2DDrawingContext context)
    {
        if (Path is null) return;

        var session = context.DrawingSession;
        var geometry = GetGeometry(session.Device, Path);
        var bounds = geometry.ComputeBounds();
        var stroke = context.IsStroke ? context.ActiveStrokeWidth : 0;

        float sx, sy;
        if (FitToSize)
        {
            sx = Width / (float)(bounds.Width + stroke);
            sy = Height / (float)(bounds.Height + stroke);
        }
        else
        {
            var max = (float)Math.Max(bounds.Width, bounds.Height) + stroke;
            sx = Width / max;
            sy = Height / max;
        }

        var midX = (float)(bounds.X + bounds.Width / 2);
        var midY = (float)(bounds.Y + bounds.Height / 2);

        var transform = session.Transform;
        session.Transform =
            Matrix3x2.CreateTranslation(-midX, -midY) *
            Matrix3x2.CreateScale(sx, sy) *
            Matrix3x2.CreateTranslation(X + Width / 2f, Y + Height / 2f) *
            transform;

        context.DrawGeometry(geometry);

        session.Transform = transform;
    }

    private CanvasGeometry GetGeometry(CanvasDevice device, SvgPathData path)
    {
        if (_geometry is not null && _geometryDevice == device && ReferenceEquals(_geometryPath, path))
            return _geometry;

        _geometry?.Dispose();

        using var builder = new CanvasPathBuilder(device);
        var writer = new PathWriter(builder);
        path.WriteTo(writer);
        writer.End(false);

        _geometry = CanvasGeometry.CreatePath(builder);
        _geometryDevice = device;
        _geometryPath = path;

        return _geometry;
    }
}
