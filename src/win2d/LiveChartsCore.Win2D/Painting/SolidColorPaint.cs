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
using LiveChartsCore.Win2D.Drawing;
using Microsoft.Graphics.Canvas.Brushes;

namespace LiveChartsCore.Win2D.Painting;

/// <summary>
/// A paint that draws with a single color.
/// </summary>
public partial class SolidColorPaint : Win2DPaint
{
    /// <summary>Initializes a new instance of the <see cref="SolidColorPaint"/> class.</summary>
    public SolidColorPaint()
        : base()
    { }

    /// <summary>Initializes a new instance of the <see cref="SolidColorPaint"/> class.</summary>
    public SolidColorPaint(LvcColor color)
        : base()
    {
        // seed the motion property, the color is the starting value, not an animation target.
        _ColorMotionProperty = new(color);
    }

    /// <summary>Initializes a new instance of the <see cref="SolidColorPaint"/> class.</summary>
    public SolidColorPaint(LvcColor color, float strokeWidth)
        : base(strokeWidth)
    {
        _ColorMotionProperty = new(color);
    }

    /// <summary>Gets or sets the color.</summary>
    [MotionProperty]
    public partial LvcColor Color { get; set; }

    /// <inheritdoc cref="Paint.CloneTask" />
    public override Paint CloneTask()
    {
        var clone = new SolidColorPaint(Color);
        CopyTo(clone);
        return clone;
    }

    /// <inheritdoc />
    protected override ICanvasBrush CreateBrush(Win2DDrawingContext context) =>
        new CanvasSolidColorBrush(context.DrawingSession, Color.AsWinColor());

    /// <inheritdoc />
    protected override void UpdateBrush(ICanvasBrush brush, Win2DDrawingContext context) =>
        ((CanvasSolidColorBrush)brush).Color = Color.AsWinColor();

    /// <inheritdoc />
    public override string ToString() => $"({Color.R}, {Color.G}, {Color.B})";
}
