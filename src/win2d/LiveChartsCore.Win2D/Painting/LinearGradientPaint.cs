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
/// A paint that draws a linear gradient. The start and end points are relative to the drawn area,
/// (0, 0) is its top left corner and (1, 1) its bottom right corner.
/// </summary>
public partial class LinearGradientPaint : Win2DPaint
{
    /// <summary>The default start point, the middle of the left edge.</summary>
    public static readonly LvcPoint DefaultStartPoint = new(0, 0.5f);

    /// <summary>The default end point, the middle of the right edge.</summary>
    public static readonly LvcPoint DefaultEndPoint = new(1, 0.5f);

    private LvcColor[]? _builtStops;
    private float[]? _builtPositions;

    /// <summary>Initializes a new instance of the <see cref="LinearGradientPaint"/> class.</summary>
    public LinearGradientPaint(
        LvcColor[] gradientStops,
        LvcPoint startPoint,
        LvcPoint endPoint,
        float[]? colorPos = null,
        CanvasEdgeBehavior edgeBehavior = CanvasEdgeBehavior.Clamp)
    {
        GradientStops = gradientStops;
        ColorPos = colorPos;
        EdgeBehavior = edgeBehavior;
        _StartPointMotionProperty = new(startPoint);
        _EndPointMotionProperty = new(endPoint);
    }

    /// <summary>Initializes a new instance of the <see cref="LinearGradientPaint"/> class.</summary>
    public LinearGradientPaint(LvcColor[] gradientStops)
        : this(gradientStops, DefaultStartPoint, DefaultEndPoint) { }

    /// <summary>Initializes a new instance of the <see cref="LinearGradientPaint"/> class.</summary>
    public LinearGradientPaint(LvcColor start, LvcColor end, LvcPoint startPoint, LvcPoint endPoint)
        : this([start, end], startPoint, endPoint) { }

    /// <summary>Initializes a new instance of the <see cref="LinearGradientPaint"/> class.</summary>
    public LinearGradientPaint(LvcColor start, LvcColor end)
        : this(start, end, DefaultStartPoint, DefaultEndPoint) { }

    /// <summary>Gets or sets the colors of the gradient.</summary>
    public LvcColor[] GradientStops { get; set; }

    /// <summary>Gets or sets the position of each color, from 0 to 1, null spreads them evenly.</summary>
    public float[]? ColorPos { get; set; }

    /// <summary>Gets or sets what the gradient does beyond its end points.</summary>
    public CanvasEdgeBehavior EdgeBehavior { get; set; }

    /// <summary>Gets or sets the start point, relative to the drawn area.</summary>
    [MotionProperty]
    public partial LvcPoint StartPoint { get; set; }

    /// <summary>Gets or sets the end point, relative to the drawn area.</summary>
    [MotionProperty]
    public partial LvcPoint EndPoint { get; set; }

    /// <inheritdoc cref="Paint.CloneTask" />
    public override Paint CloneTask()
    {
        var clone = new LinearGradientPaint(GradientStops, StartPoint, EndPoint, ColorPos, EdgeBehavior);
        CopyTo(clone);
        return clone;
    }

    /// <inheritdoc />
    protected override ICanvasBrush CreateBrush(Win2DDrawingContext context)
    {
        _builtStops = GradientStops;
        _builtPositions = ColorPos;
        return new CanvasLinearGradientBrush(
            context.DrawingSession, GradientStopsBuilder.Build(GradientStops, ColorPos), EdgeBehavior, CanvasAlphaMode.Premultiplied);
    }

    /// <inheritdoc />
    // the stops are fixed when the brush is created, a new array needs a new brush.
    protected override bool NeedsNewBrush() =>
        !ReferenceEquals(_builtStops, GradientStops) || !ReferenceEquals(_builtPositions, ColorPos);

    /// <inheritdoc />
    protected override void UpdateBrush(ICanvasBrush brush, Win2DDrawingContext context)
    {
        var gradient = (CanvasLinearGradientBrush)brush;
        var b = context.ClipBounds;
        var start = StartPoint;
        var end = EndPoint;

        gradient.StartPoint = new Vector2((float)(b.X + b.Width * start.X), (float)(b.Y + b.Height * start.Y));
        gradient.EndPoint = new Vector2((float)(b.X + b.Width * end.X), (float)(b.Y + b.Height * end.Y));
    }
}
