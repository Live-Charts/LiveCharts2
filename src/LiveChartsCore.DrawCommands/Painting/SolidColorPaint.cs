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
using LiveChartsCore.DrawCommands.Drawing;
using LiveChartsCore.Generators;
using LiveChartsCore.Painting;

namespace LiveChartsCore.DrawCommands.Painting;

/// <summary>
/// Paints with a color.
/// </summary>
public partial class SolidColorPaint : CommandsPaint
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SolidColorPaint"/> class.
    /// </summary>
    public SolidColorPaint()
    { }

    /// <summary>
    /// Initializes a new instance of the <see cref="SolidColorPaint"/> class.
    /// </summary>
    /// <param name="color">The color.</param>
    /// <param name="strokeThickness">The stroke thickness.</param>
    public SolidColorPaint(LvcColor color, float strokeThickness = 1f)
        : base(strokeThickness)
    {
        _ColorMotionProperty = new(color);
    }

    /// <summary>
    /// Gets or sets the color.
    /// </summary>
    [MotionProperty]
    public partial LvcColor Color { get; set; }

    /// <inheritdoc cref="Paint.CloneTask" />
    public override Paint CloneTask()
    {
        var clone = new SolidColorPaint(Color, StrokeThickness);
        CopyTo(clone);
        return clone;
    }

    internal override void OnPaintStarted(DrawingContext drawingContext, IDrawnElement? drawnElement) =>
        ((CommandsDrawingContext)drawingContext).ActiveStyle = GetStyle(Color, drawnElement);

    internal override void ApplyOpacityMask(DrawingContext context, float opacity, IDrawnElement? drawnElement) =>
        SetAlpha(context, (byte)(Color.A * opacity));

    internal override void RestoreOpacityMask(DrawingContext context, float opacity, IDrawnElement? drawnElement) =>
        SetAlpha(context, Color.A);

    private void SetAlpha(DrawingContext context, byte alpha)
    {
        var commands = (CommandsDrawingContext)context;
        var color = Color;
        commands.ActiveStyle = commands.ActiveStyle with { Color = new(color.R, color.G, color.B, alpha) };
    }
}
