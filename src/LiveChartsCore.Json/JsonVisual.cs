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
using LiveChartsCore.Kernel.Sketches;
using LiveChartsCore.Measure;
using LiveChartsCore.VisualElements;

namespace LiveChartsCore.Json;

/// <summary>
/// An element that is drawn in the chart. In C# it is a class that inherits <see cref="Visual"/>, returns the element and
/// places it in the chart.
/// </summary>
/// <param name="element">The element.</param>
internal sealed class JsonVisual(IDrawnElement element) : Visual
{
    /// <summary>The position, null leaves the one of the element.</summary>
    public double? X { get; set; }

    /// <inheritdoc cref="X"/>
    public double? Y { get; set; }

    /// <summary>The unit of the position: pixels, or the values of the axes.</summary>
    public MeasureUnit LocationUnit { get; set; } = MeasureUnit.Pixels;

    /// <summary>The axis of the position, when it is in the values of the chart.</summary>
    public int ScalesXAt { get; set; }

    /// <inheritdoc cref="ScalesXAt"/>
    public int ScalesYAt { get; set; }

    /// <inheritdoc/>
    protected override IDrawnElement? DrawnElement => element;

    /// <summary>The element, <see cref="DrawnElement"/> is protected.</summary>
    internal IDrawnElement GetElement() => element;

    /// <inheritdoc/>
    protected override void Measure(Chart chart)
    {
        if (X is null && Y is null) return;

        var (x, y) = (X ?? element.X, Y ?? element.Y);

        if (LocationUnit == MeasureUnit.ChartValues)
        {
            var pixels = ((ICartesianChartView)chart.View).ScaleDataToPixels(new(x, y), ScalesXAt, ScalesYAt);
            (x, y) = (pixels.X, pixels.Y);
        }

        (element.X, element.Y) = ((float)x, (float)y);
    }
}
