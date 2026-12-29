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
using LiveChartsCore.DrawCommands.Painting.Effects;
using LiveChartsCore.DrawCommands.Painting.ImageFilters;
using LiveChartsCore.Generators;
using LiveChartsCore.Painting;

namespace LiveChartsCore.DrawCommands.Painting;

/// <summary>
/// The base of the paints of this backend.
/// </summary>
/// <param name="strokeThickness">The stroke thickness.</param>
/// <param name="strokeMiter">The stroke miter.</param>
public abstract partial class CommandsPaint(float strokeThickness = 1f, float strokeMiter = 0f)
    : Paint(strokeThickness, strokeMiter)
{
    /// <summary>Gets or sets the end of the lines.</summary>
    public StrokeCap StrokeCap { get; set; }

    /// <summary>Gets or sets the corners of the lines.</summary>
    public StrokeJoin StrokeJoin { get; set; }

    /// <summary>Gets or sets the font of the labels, null for the default one.</summary>
    public string? FontFamily { get; set; }

    /// <summary>Gets or sets the weight of the font, 400 is normal and 700 is bold.</summary>
    public int FontWeight { get; set; } = 400;

    /// <summary>Gets or sets the slant of the font, 0 is normal and 1 is italic.</summary>
    public int FontSlant { get; set; }

    /// <summary>Gets or sets the dashes, or other effect of the outline.</summary>
    [MotionProperty]
    public partial PathEffect? PathEffect { get; set; }

    /// <summary>Gets or sets the shadow, or the blur.</summary>
    [MotionProperty]
    public partial ImageFilter? ImageFilter { get; set; }

    internal DrawStyle GetStyle(LvcColor color, IDrawnElement? element) =>
        new(PaintStyle.HasFlag(PaintStyle.Stroke), color, element?.StrokeThickness ?? StrokeThickness, StrokeCap, StrokeJoin,
            StrokeMiter, IsAntialias)
        {
            PathEffect = PathEffect,
            ImageFilter = ImageFilter
        };

    internal void CopyTo(CommandsPaint other)
    {
        other.PaintStyle = PaintStyle;
        other.IsAntialias = IsAntialias;
        other.StrokeCap = StrokeCap;
        other.StrokeJoin = StrokeJoin;
        other.StrokeThickness = StrokeThickness;
        other.StrokeMiter = StrokeMiter;
        other.FontFamily = FontFamily;
        other.FontWeight = FontWeight;
        other.FontSlant = FontSlant;
        other.PathEffect = PathEffect;
        other.ImageFilter = ImageFilter;
    }

    internal override void OnPaintFinished(DrawingContext drawingContext, IDrawnElement? drawnElement) { }

    internal override void DisposeTask() { }
}
