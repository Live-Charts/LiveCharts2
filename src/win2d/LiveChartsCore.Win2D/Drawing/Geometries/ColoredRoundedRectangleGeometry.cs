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

namespace LiveChartsCore.Win2D.Drawing.Geometries;

/// <summary>A rounded rectangle with its own color.</summary>
public partial class ColoredRoundedRectangleGeometry
    : BaseRoundedRectangleGeometry, IColoredGeometry, IDrawnElement<Win2DDrawingContext>
{
    /// <summary>Initializes a new instance of the <see cref="ColoredRoundedRectangleGeometry"/> class.</summary>
    public ColoredRoundedRectangleGeometry()
    {
        _ColorMotionProperty = new(LvcColor.Empty);
    }

    /// <summary>Gets or sets the color, it replaces the color of the paint when it is not empty.</summary>
    [MotionProperty]
    public partial LvcColor Color { get; set; }

    /// <inheritdoc cref="IDrawnElement{TDrawingContext}.Draw(TDrawingContext)" />
    public virtual void Draw(Win2DDrawingContext context)
    {
        var br = BorderRadius;
        context.DrawWithColor(Color, () => context.DrawRoundedRectangle(X, Y, Width, Height, br.X, br.Y));
    }
}
