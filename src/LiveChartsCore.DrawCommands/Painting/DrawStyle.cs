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

namespace LiveChartsCore.DrawCommands.Painting;

/// <summary>
/// What a painter needs to know to fill or stroke a shape.
/// </summary>
/// <param name="IsStroke">True to draw the outline, false to fill.</param>
/// <param name="Color">The color.</param>
/// <param name="StrokeThickness">The thickness of the outline.</param>
/// <param name="StrokeCap">The end of the lines.</param>
/// <param name="StrokeJoin">The corners of the lines.</param>
/// <param name="StrokeMiter">The miter limit.</param>
/// <param name="IsAntialias">Whether the edges are smooth.</param>
public readonly record struct DrawStyle(
    bool IsStroke, LvcColor Color, float StrokeThickness, StrokeCap StrokeCap, StrokeJoin StrokeJoin, float StrokeMiter,
    bool IsAntialias)
{
    /// <summary>Gets the gradient, null to use the color. The alpha of the color is the opacity of the gradient.</summary>
    public Gradient? Gradient { get; init; }

    /// <summary>Gets the shadow, or the blur.</summary>
    public ImageFilter? ImageFilter { get; init; }

    /// <summary>Gets the dashes, or other effect of the outline.</summary>
    public PathEffect? PathEffect { get; init; }
}
