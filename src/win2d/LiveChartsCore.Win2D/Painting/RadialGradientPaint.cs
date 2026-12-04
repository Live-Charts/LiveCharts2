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
using LiveChartsCore.Generators;
using LiveChartsCore.Painting;
using LiveChartsCore.Win2D.Drawing;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Brushes;

namespace LiveChartsCore.Win2D.Painting;

/// <summary>
/// A paint that draws a radial gradient. The center is relative to the drawn area, (0.5, 0.5) is its
/// middle, and the radius is relative to the smaller side of the area, as in the SkiaSharp backend.
/// </summary>
public partial class RadialGradientPaint : Win2DPaint
{
    private LvcColor[]? _builtStops;
    private float[]? _builtPositions;

    /// <summary>Initializes a new instance of the <see cref="RadialGradientPaint"/> class.</summary>
    public RadialGradientPaint(
        LvcColor[] gradientStops,
        LvcPoint? center = null,
        float radius = 0.5f,
        float[]? colorPos = null,
        CanvasEdgeBehavior edgeBehavior = CanvasEdgeBehavior.Clamp)
    {
        GradientStops = gradientStops;
        ColorPos = colorPos;
        EdgeBehavior = edgeBehavior;
        _CenterMotionProperty = new(center ?? new LvcPoint(0.5f, 0.5f));
        _RadiusMotionProperty = new(radius);
    }

    /// <summary>Initializes a new instance of the <see cref="RadialGradientPaint"/> class.</summary>
    public RadialGradientPaint(LvcColor centerColor, LvcColor outerColor)
        : this([centerColor, outerColor]) { }

    /// <summary>Gets or sets the colors of the gradient, from the center out.</summary>
    public LvcColor[] GradientStops { get; set; }

    /// <summary>Gets or sets the position of each color, from 0 to 1, null spreads them evenly.</summary>
    public float[]? ColorPos { get; set; }

    /// <summary>Gets or sets what the gradient does beyond its radius.</summary>
    public CanvasEdgeBehavior EdgeBehavior { get; set; }

    /// <summary>Gets or sets the center, relative to the drawn area.</summary>
    [MotionProperty]
    public partial LvcPoint Center { get; set; }

    /// <summary>Gets or sets the radius, relative to the smaller side of the drawn area.</summary>
    [MotionProperty]
    public partial float Radius { get; set; }

    /// <inheritdoc cref="Paint.CloneTask" />
    public override Paint CloneTask()
    {
        var clone = new RadialGradientPaint(GradientStops, Center, Radius, ColorPos, EdgeBehavior);
        CopyTo(clone);
        return clone;
    }

    /// <inheritdoc />
    protected override bool NeedsNewBrush() =>
        !ReferenceEquals(_builtStops, GradientStops) || !ReferenceEquals(_builtPositions, ColorPos);

    /// <inheritdoc />
    protected override ICanvasBrush CreateBrush(Win2DDrawingContext context)
    {
        _builtStops = GradientStops;
        _builtPositions = ColorPos;
        return new CanvasRadialGradientBrush(
            context.DrawingSession, GradientStopsBuilder.Build(GradientStops, ColorPos), EdgeBehavior, CanvasAlphaMode.Premultiplied);
    }

    /// <inheritdoc />
    protected override void UpdateBrush(ICanvasBrush brush, Win2DDrawingContext context)
    {
        var gradient = (CanvasRadialGradientBrush)brush;
        var b = context.ClipBounds;
        var c = Center;
        var r = (float)(Math.Min(b.Width, b.Height) * Radius);

        gradient.Center = new Vector2((float)(b.X + b.Width * c.X), (float)(b.Y + b.Height * c.Y));
        gradient.RadiusX = r;
        gradient.RadiusY = r;
    }
}
