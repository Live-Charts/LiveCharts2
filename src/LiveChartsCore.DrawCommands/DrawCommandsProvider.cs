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
using LiveChartsCore.DrawCommands.Drawing.Geometries;
using LiveChartsCore.DrawCommands.Painting;
using LiveChartsCore.Geo;
using LiveChartsCore.Kernel.Providers;
using LiveChartsCore.Kernel.Sketches;
using LiveChartsCore.Motion;
using LiveChartsCore.Painting;

namespace LiveChartsCore.DrawCommands;

/// <inheritdoc cref="ChartEngine"/>
public class DrawCommandsProvider : ChartEngine
{
    /// <inheritdoc cref="ChartEngine.GetDefaultMapFactory"/>
    public override IMapFactory GetDefaultMapFactory() =>
        throw new NotSupportedException("The drawing commands do not support maps yet.");

    /// <inheritdoc cref="ChartEngine.GetDefaultCartesianAxis"/>
    public override ICartesianAxis GetDefaultCartesianAxis() => new Axis();

    /// <inheritdoc cref="ChartEngine.GetDefaultPolarAxis"/>
    public override IPolarAxis GetDefaultPolarAxis() =>
        throw new NotSupportedException("The drawing commands do not support polar charts yet.");

    /// <inheritdoc cref="ChartEngine.GetSolidColorPaint(LvcColor)"/>
    public override Paint GetSolidColorPaint(LvcColor color) => new SolidColorPaint(color);

    /// <inheritdoc cref="ChartEngine.InitializeZoommingSection(CoreMotionCanvas)"/>
    public override BoundedDrawnGeometry InitializeZoommingSection(CoreMotionCanvas canvas)
    {
        var rectangle = new RectangleGeometry();
        var paint = new SolidColorPaint(new(33, 150, 243, 50)) { PaintStyle = PaintStyle.Fill, ZIndex = int.MaxValue };

        paint.AddGeometryToPaintTask(canvas, rectangle);
        canvas.AddDrawableTask(paint);

        return rectangle;
    }
}
