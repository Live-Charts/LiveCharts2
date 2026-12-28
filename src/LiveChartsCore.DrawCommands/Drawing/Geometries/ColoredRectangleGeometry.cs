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

namespace LiveChartsCore.DrawCommands.Drawing.Geometries;

/// <summary>
/// Defines a rectangle geometry with a specified color.
/// </summary>
public partial class ColoredRectangleGeometry : BoundedDrawnGeometry, IColoredGeometry, IDrawnElement<CommandsDrawingContext>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ColoredRectangleGeometry"/> class.
    /// </summary>
    public ColoredRectangleGeometry()
    {
        _ColorMotionProperty = new(LvcColor.Empty);
    }

    /// <inheritdoc cref="IColoredGeometry.Color" />
    [MotionProperty]
    public partial LvcColor Color { get; set; }

    /// <inheritdoc cref="IDrawnElement{TDrawingContext}.Draw(TDrawingContext)" />
    public virtual void Draw(CommandsDrawingContext context)
    {
        context.Commands.UsePaint(context.ActiveStyle with { Color = Color });
        context.Commands.Rectangle(X, Y, Width, Height);
    }
}
