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
using LiveChartsCore.Geo;
using LiveChartsCore.Measure;

namespace LiveChartsGeneratedCode;

/// <summary>
/// The part of a map that depends on the platform.
/// </summary>
public abstract partial class SourceGenMapChart : SourceGenDrawnView, IGeoMapView
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SourceGenMapChart"/> class.
    /// </summary>
    protected SourceGenMapChart() => InitializeChartControl();

    /// <inheritdoc/>
    protected override LvcColor ClearColor =>
        Background != LvcColor.Empty ? Background : CoreChart.GetTheme().VirtualBackroundColor;

    /// <inheritdoc/>
    protected override void OnDrawnViewSizeChanged() => CoreChart?.Update();

    /// <inheritdoc/>
    protected override void OnDrawnViewLoaded() => CoreChart?.Load();

    /// <inheritdoc/>
    protected override void OnDrawnViewUnloaded() => CoreChart?.Unload();

    /// <inheritdoc/>
    public override void PointerMove(float x, float y) => CoreChart.InvokePointerMove(new(x, y));

    /// <inheritdoc/>
    public override void PointerDown(float x, float y, bool isSecondary = false) => CoreChart.InvokePointerDown(new(x, y), isSecondary);

    /// <inheritdoc/>
    public override void PointerUp(float x, float y, bool isSecondary = false) => CoreChart.InvokePointerUp(new(x, y), isSecondary);

    /// <inheritdoc/>
    public override void PointerLeave() => CoreChart.InvokePointerLeft();

    /// <inheritdoc/>
    public override bool UsesTouch => InteractionMode != MapInteractionMode.None;

    /// <inheritdoc/>
    public override bool Wheel(float x, float y, float delta)
    {
        if ((InteractionMode & MapInteractionMode.Zoom) == 0) return false;
        CoreChart.InvokePointerWheel(new(x, y), delta < 0 ? ZoomDirection.ZoomIn : ZoomDirection.ZoomOut);
        return true;
    }
}
