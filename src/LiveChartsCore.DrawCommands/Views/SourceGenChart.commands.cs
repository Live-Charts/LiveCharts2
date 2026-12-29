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

using System.Windows.Input;
using LiveChartsCore;
using LiveChartsCore.Drawing;
using LiveChartsCore.Kernel.Events;
using LiveChartsCore.Kernel.Sketches;

namespace LiveChartsGeneratedCode;

/// <summary>
/// The part of a chart that depends on the platform.
/// </summary>
public abstract partial class SourceGenChart : SourceGenDrawnView, IChartView
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SourceGenChart"/> class.
    /// </summary>
    protected SourceGenChart()
    {
        InitializeChartControl();
        InitializeObservedProperties();
    }

    /// <inheritdoc cref="SourceGenDrawnView.ClearColor" />
    protected override LvcColor ClearColor =>
        Background != LvcColor.Empty ? Background : CoreChart.GetTheme().VirtualBackroundColor;

    LvcColor IChartView.BackColor => ClearColor;

    /// <inheritdoc cref="SourceGenDrawnView.OnDrawnViewSizeChanged" />
    protected override void OnDrawnViewSizeChanged() => CoreChart?.Update();

    /// <inheritdoc cref="SourceGenDrawnView.OnDrawnViewLoaded" />
    protected override void OnDrawnViewLoaded()
    {
        StartObserving();
        CoreChart.Load();
    }

    /// <inheritdoc cref="SourceGenDrawnView.OnDrawnViewUnloaded" />
    protected override void OnDrawnViewUnloaded()
    {
        StopObserving();
        CoreChart.Unload();
    }

    /// <summary>The pointer moved.</summary>
    public override void PointerMove(float x, float y)
    {
        Execute(PointerMoveCommand, x, y);
        CoreChart.InvokePointerMove(new(x, y));
    }

    /// <summary>The pointer was pressed.</summary>
    public override void PointerDown(float x, float y, bool isSecondary = false)
    {
        Execute(PointerPressedCommand, x, y);
        CoreChart.InvokePointerDown(new(x, y), isSecondary);
    }

    /// <summary>The pointer was released.</summary>
    public override void PointerUp(float x, float y, bool isSecondary = false)
    {
        Execute(PointerReleasedCommand, x, y);
        CoreChart.InvokePointerUp(new(x, y), isSecondary);
    }

    /// <summary>The pointer left the control.</summary>
    public override void PointerLeave() => CoreChart.InvokePointerLeft();

    // the control that draws the frames has the arguments of the platform, this one has none.
    private void Execute(ICommand? command, float x, float y)
    {
        if (command is null) return;
        var args = new PointerCommandArgs(this, new(x, y), EventArgs.Empty);
        if (command.CanExecute(args)) command.Execute(args);
    }
}
