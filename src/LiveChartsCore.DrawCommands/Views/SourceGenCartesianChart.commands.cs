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
using LiveChartsCore.Measure;

namespace LiveChartsGeneratedCode;

/// <summary>
/// The part of a cartesian chart that depends on the platform.
/// </summary>
public partial class SourceGenCartesianChart
{
    /// <inheritdoc/>
    public override bool UsesTouch => (ZoomMode & ZoomAndPanMode.Both) != 0;

    /// <inheritdoc/>
    public override bool Wheel(float x, float y, float delta)
    {
        if ((ZoomMode & (ZoomAndPanMode.ZoomX | ZoomAndPanMode.ZoomY)) == 0) return false;
        ((CartesianChartEngine)CoreChart).Zoom(ZoomMode, new(x, y), delta < 0 ? ZoomDirection.ZoomIn : ZoomDirection.ZoomOut);
        return true;
    }

    /// <inheritdoc/>
    public override void Pinch(float x, float y, float scale) =>
        ((CartesianChartEngine)CoreChart).Zoom(ZoomMode, new(x, y), ZoomDirection.DefinedByScaleFactor, scale);
}
