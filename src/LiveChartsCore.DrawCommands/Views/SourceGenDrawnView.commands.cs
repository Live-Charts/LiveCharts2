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

using System.Globalization;
using LiveChartsCore;
using LiveChartsCore.Drawing;
using LiveChartsCore.DrawCommands;
using LiveChartsCore.DrawCommands.Drawing;
using LiveChartsCore.Kernel;
using LiveChartsCore.Kernel.Sketches;
using LiveChartsCore.Motion;

namespace LiveChartsGeneratedCode;

/// <summary>
/// The part of a chart that depends on the platform. There is no user interface here: the control of a platform tells the
/// chart its size and its pointer, and asks for a frame when the screen refreshes.
/// </summary>
public abstract partial class SourceGenDrawnView : IBackendView
{
    private float _width, _height;

    /// <inheritdoc cref="IDrawnView.CoreCanvas" />
    public CoreMotionCanvas CoreCanvas { get; } = new();

    /// <inheritdoc cref="IDrawnView.ControlSize" />
    public LvcSize ControlSize => new(_width, _height);

    LiveChartsSettings IBackendView.Settings => LiveChartsDrawCommands.Settings;

    /// <summary>Gets or sets the color of the background, empty to use the one of the theme.</summary>
    public LvcColor Background { get; set; } = LvcColor.Empty;

    /// <summary>Gets the color a frame starts with.</summary>
    protected abstract LvcColor ClearColor { get; }

    /// <inheritdoc cref="IChartView.DesignerMode" />
    public bool DesignerMode => false;

    /// <inheritdoc cref="IChartView.IsDarkMode" />
    public bool IsDarkMode { get; set; }

    /// <summary>
    /// Gets or sets the culture of the chart: how the numbers and the dates are written, and the side where the tooltips and
    /// the legends start. Null, the default, is the one of the app.
    /// </summary>
    public CultureInfo? Culture
    {
        get;
        set
        {
            field = value;
            ((IChartView)this).CoreChart?.Update();
        }
    }

    /// <summary>Gets or sets the side where the tooltips and the legends start, null is the one of the culture.</summary>
    internal bool? StartsAtTheRight { get; set; }

    internal bool IsRightToLeft =>
        StartsAtTheRight ?? Culture?.TextInfo.IsRightToLeft ?? LiveCharts.DefaultSettings.IsRightToLeft;

    /// <summary>Gets or sets how to run an action in the thread of the user interface.</summary>
    public Action<Action> Dispatcher { get; set; } = static action => action();

    /// <inheritdoc cref="IChartView.InvokeOnUIThread(Action)" />
    public void InvokeOnUIThread(Action action) =>
        Dispatcher(Culture is { } culture ? () => Invoke(action, culture) : action);

    // the chart measures and shows its tooltip here, LiveCharts writes its texts with the culture of the thread
    private static void Invoke(Action action, CultureInfo culture)
    {
        var current = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = culture;

        try
        {
            action();
        }
        finally
        {
            CultureInfo.CurrentCulture = current;
        }
    }

    /// <summary>The control was loaded.</summary>
    public void Load() => OnDrawnViewLoaded();

    /// <summary>The control was unloaded.</summary>
    public void Unload() => OnDrawnViewUnloaded();

    /// <summary>The control changed its size.</summary>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    public void Resize(float width, float height)
    {
        if (width == _width && height == _height) return;
        (_width, _height) = (width, height);
        OnDrawnViewSizeChanged();
    }

    /// <summary>
    /// Writes a frame, when something changed since the last one.
    /// </summary>
    /// <param name="commands">The writer.</param>
    /// <returns>False when the last frame is still valid.</returns>
    public bool DrawFrame(CommandsWriter commands)
    {
        if (CoreCanvas.IsValid) return false;
        commands.Begin(MathF.Ceiling(_width), MathF.Ceiling(_height));
        CoreCanvas.DrawFrame(new CommandsDrawingContext(commands, ClearColor));
        return true;
    }

    /// <summary>
    /// Writes the chart as it is when its animations end, for an image. The control that shows a chart in the screen uses
    /// <see cref="DrawFrame(CommandsWriter)"/>.
    /// </summary>
    /// <param name="commands">The writer.</param>
    public void DrawImage(CommandsWriter commands)
    {
        var chart = ((IChartView)this).CoreChart;

        CoreCanvas.DisableAnimations = true;
        Load();

        lock (CoreCanvas.Sync) Invoke(chart.Measure, Culture ?? CultureInfo.CurrentCulture);

        // some shapes need the frame before to know where they are, the band of a range line for example
        var count = 0;
        CoreCanvas.Invalidate();
        while (DrawFrame(commands) && ++count < 10) { }

        chart.UnloadAfterImage();
    }

    /// <summary>
    /// Gets whether the fingers zoom or pan the chart, when it is false the container can use them, for example to scroll the page.
    /// </summary>
    public virtual bool UsesTouch => false;

    /// <summary>The pointer moved, in the coordinates of the chart.</summary>
    public abstract void PointerMove(float x, float y);

    /// <summary>A button, or a finger, was pressed.</summary>
    public abstract void PointerDown(float x, float y, bool isSecondary = false);

    /// <summary>The button, or the finger, was released.</summary>
    public abstract void PointerUp(float x, float y, bool isSecondary = false);

    /// <summary>The pointer is out of the chart.</summary>
    public abstract void PointerLeave();

    /// <summary>The wheel moved.</summary>
    /// <param name="x">The x of the pointer.</param>
    /// <param name="y">The y of the pointer.</param>
    /// <param name="delta">How much it moved, negative to zoom in.</param>
    /// <returns>True when the chart used it to zoom, false when it is for the container, for example to scroll the page.</returns>
    public virtual bool Wheel(float x, float y, float delta) => false;

    /// <summary>Two fingers moved.</summary>
    /// <param name="x">The x of the point between the fingers.</param>
    /// <param name="y">The y of the point between the fingers.</param>
    /// <param name="scale">How much they moved since the last call, greater than 1 to zoom in.</param>
    public virtual void Pinch(float x, float y, float scale) { }
}
