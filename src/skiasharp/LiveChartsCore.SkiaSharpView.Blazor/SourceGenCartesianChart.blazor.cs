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

using LiveChartsCore;
using LiveChartsCore.Drawing;
using LiveChartsCore.Kernel.Sketches;
using LiveChartsCore.Measure;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace LiveChartsGeneratedCode;

// ===============================================
// this file contains the Blazor specific code
// ===============================================

/// <inheritdoc cref="ICartesianChartView"/>
public partial class SourceGenCartesianChart : SourceGenChart, ICartesianChartView
{
    /// <summary>
    /// Builds the render tree.
    /// </summary>
    protected override void BuildRenderTree(RenderTreeBuilder builder) =>
        base.BuildRenderTree(builder);

    /// <inheritdoc cref="SourceGenChart.UsesWheel" />
    protected override bool UsesWheel => (ZoomMode & (ZoomAndPanMode.ZoomX | ZoomAndPanMode.ZoomY)) != 0;

    /// <inheritdoc cref="SourceGenChart.UsesTouch" />
    protected override bool UsesTouch => (ZoomMode & ZoomAndPanMode.Both) != 0;

    /// <inheritdoc cref="SourceGenChart.OnWheel(WheelEventArgs)" />
    protected override void OnWheel(WheelEventArgs e)
    {
        var c = (CartesianChartEngine)CoreChart;
        var p = new LvcPoint((float)e.OffsetX, (float)e.OffsetY);

        c.Zoom(ZoomMode, p, e.DeltaY < 0 ? ZoomDirection.ZoomIn : ZoomDirection.ZoomOut);
    }
}
