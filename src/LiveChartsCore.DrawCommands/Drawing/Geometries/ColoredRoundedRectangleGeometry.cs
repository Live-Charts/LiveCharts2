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
/// A rounded rectangle that ALSO carries a per-instance <see cref="Color"/>.
/// Combines <see cref="RoundedRectangleGeometry"/>'s BorderRadius with
/// <see cref="ColoredRectangleGeometry"/>'s color-override convention so a
/// single Paint task can render N geometries each in its own color
/// (used by SankeySeries for per-node fills).
/// </summary>
public partial class ColoredRoundedRectangleGeometry
    : BaseRoundedRectangleGeometry, IColoredGeometry, IDrawnElement<CommandsDrawingContext>
{
    /// <summary>Initializes a new instance of the <see cref="ColoredRoundedRectangleGeometry"/> class.</summary>
    public ColoredRoundedRectangleGeometry()
    {
        _ColorMotionProperty = new(LvcColor.Empty);
    }

    /// <inheritdoc cref="IColoredGeometry.Color" />
    [MotionProperty]
    public partial LvcColor Color { get; set; }

    /// <inheritdoc cref="IDrawnElement{TDrawingContext}.Draw(TDrawingContext)" />
    public virtual void Draw(CommandsDrawingContext context)
    {
        context.Commands.UsePaint(context.GetStyle(Color));
        context.Commands.RoundedRectangle(X, Y, Width, Height, BorderRadius);
    }
}
