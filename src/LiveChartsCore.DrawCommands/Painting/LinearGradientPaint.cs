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

using LiveChartsCore.Drawing;
using LiveChartsCore.Generators;
using LiveChartsCore.Painting;
using LiveChartsCore.DrawCommands.Drawing;

namespace LiveChartsCore.DrawCommands.Painting;

/// <summary>
/// Defines a set of geometries that will be painted using a linear gradient shader.
/// </summary>
/// <seealso cref="CommandsPaint" />
public partial class LinearGradientPaint : GradientPaint
{
    /// <summary>
    /// Default start point.
    /// </summary>
    public static readonly LvcPoint DefaultStartPoint = new(0, 0.5f);

    /// <summary>
    /// Default end point.
    /// </summary>
    public static readonly LvcPoint DefaultEndPoint = new(1, 0.5f);

    /// <summary>
    /// Initializes a new instance of the <see cref="LinearGradientPaint"/> class.
    /// </summary>
    /// <param name="gradientStops">The gradient stops.</param>
    /// <param name="startPoint">
    /// The start point, both X and Y in the range of 0 to 1, where 0 is the start of the axis and 1 the end.
    /// </param>
    /// <param name="endPoint">
    /// The end point, both X and Y in the range of 0 to 1, where 0 is the start of the axis and 1 the end.
    /// </param>
    /// <param name="colorPos">
    /// An array of floats in the range of 0 to 1.
    /// These floats indicate the relative positions of the colors, you can set that argument to null to equally
    /// space the colors, default is null.
    /// </param>
    /// <param name="tileMode">
    /// The shader tile mode, default is <see cref="GradientTileMode.Clamp"/>.
    /// </param>
    public LinearGradientPaint(
        LvcColor[] gradientStops,
        LvcPoint startPoint,
        LvcPoint endPoint,
        float[]? colorPos = null,
        GradientTileMode tileMode = GradientTileMode.Clamp)
        : base(tileMode)
    {
        _GradientStopsMotionProperty = new(gradientStops);
        _StartPointMotionProperty = new(startPoint);
        _EndPointMotionProperty = new(endPoint);
        _ColorPosMotionProperty = new(colorPos);
    }

    /// <summary>
    /// Gets or sets the gradient stops.
    /// </summary>
    [MotionProperty]
    public partial LvcColor[] GradientStops { get; set; }

    /// <summary>
    /// Gets or sets the start point, both X and Y in the range of 0 to 1.
    /// </summary>
    [MotionProperty]
    public partial LvcPoint StartPoint { get; set; }

    /// <summary>
    /// Gets or sets the end point, both X and Y in the range of 0 to 1.
    /// </summary>
    [MotionProperty]
    public partial LvcPoint EndPoint { get; set; }

    /// <summary>
    /// Gets or sets the relative positions of the colors, in the range of 0 to 1, or null to space them equally.
    /// </summary>
    [MotionProperty]
    public partial float[]? ColorPos { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="LinearGradientPaint"/> class.
    /// </summary>
    /// <param name="gradientStops">The gradient stops.</param>
    public LinearGradientPaint(LvcColor[] gradientStops)
        : this(gradientStops, DefaultStartPoint, DefaultEndPoint) { }

    /// <summary>
    /// Initializes a new instance of the <see cref="LinearGradientPaint"/> class.
    /// </summary>
    /// <param name="startColor">The start color.</param>
    /// <param name="endColor">The end color.</param>
    /// <param name="startPoint">
    /// The start point, both X and Y in the range of 0 to 1, where 0 is the start of the axis and 1 the end.
    /// </param>
    /// <param name="endPoint">
    /// The end point, both X and Y in the range of 0 to 1, where 0 is the start of the axis and 1 the end.
    /// </param>
    public LinearGradientPaint(LvcColor startColor, LvcColor endColor, LvcPoint startPoint, LvcPoint endPoint)
        : this([startColor, endColor], startPoint, endPoint) { }

    /// <summary>
    /// Initializes a new instance of the <see cref="LinearGradientPaint"/> class.
    /// </summary>
    /// <param name="start">The start.</param>
    /// <param name="end">The end.</param>
    public LinearGradientPaint(LvcColor start, LvcColor end)
        : this(start, end, DefaultStartPoint, DefaultEndPoint) { }

    /// <inheritdoc cref="Paint.CloneTask" />
    public override Paint CloneTask()
    {
        var clone = new LinearGradientPaint(GradientStops, StartPoint, EndPoint, ColorPos, TileMode);
        CopyTo(clone);

        return clone;
    }

    /// <inheritdoc cref="GradientPaint.GetGradient(LvcRectangle)"/>
    protected override Gradient GetGradient(LvcRectangle area) =>
        new(GetPoint(area, StartPoint), GetPoint(area, EndPoint), null, GradientStops, ColorPos, TileMode);

    private static LvcPoint GetPoint(LvcRectangle area, LvcPoint point) =>
        new(area.X + area.Width * point.X, area.Y + area.Height * point.Y);
}
