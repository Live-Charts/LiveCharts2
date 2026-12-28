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

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using LiveChartsCore.Drawing;
using LiveChartsCore.Kernel;
using LiveChartsCore.Kernel.Events;
using LiveChartsCore.Kernel.Providers;
using LiveChartsCore.Kernel.Sketches;
using LiveChartsCore.Measure;
using LiveChartsCore.Motion;
using LiveChartsCore.Themes;
using LiveChartsCore.VisualElements;

namespace LiveChartsCore;

/// <summary>
/// Defines a chart,
/// </summary>
public abstract class Chart
{
    #region fields

    internal readonly HashSet<IChartElement> _everMeasuredElements = [];
    internal HashSet<IChartElement> _toDeleteElements = [];
    internal bool _isToolTipOpen = false;
    internal bool _isPointerIn;
    internal LvcPoint _pointerPosition = new(-10, -10);
    internal float _titleHeight = 0f;
    internal LvcSize _legendSize;
    internal bool _preserveFirstDraw = false;
    internal HashSet<int> _drawnSeries = [];
    internal bool _isFirstDraw = true;
    // the stackers the last measure used, kept so the next measure reuses their dictionaries and values
    internal Dictionary<(SeriesProperties, int), Stacker> _stackers = [];
    private bool _keepsHoverOnUnload;
    private readonly ActionThrottler _updateThrottler;
    private readonly ActionThrottler _tooltipThrottler;
    private readonly ActionThrottler _panningThrottler;
    internal LvcPoint _pointerPanningPosition = new(-10, -10);
    private LvcPoint _pointerPreviousPanningPosition = new(-10, -10);
    internal bool _isPanning = false;
    internal bool _isPointerDown = false;
    // Squared pixel distance the pointer must travel after pressing before pan
    // engages. Below this threshold a press+move is treated as a tooltip-only
    // gesture (matters most on touch, where pan and tooltip share one finger;
    // see issue #1957). Mirrors the threshold already used by GeoMapChart.
    private const float PanEngageThresholdSq = 25f;
    private readonly HashSet<ChartPoint> _activePoints = [];
    private LvcSize _previousSize = new();
    private int _nextSeriesId = 0;
    private long _lastMeasureTimeStamp = -1;
    private volatile bool _isMeasureDeferred;

#if NET5_0_OR_GREATER
    internal bool _isMobile;
    internal bool _isTooltipCanceled;
#endif

    #endregion

    /// <summary>
    /// Initializes a new instance of the <see cref="Chart"/> class.
    /// </summary>
    /// <param name="canvas">The canvas.</param>
    /// <param name="view">The chart view.</param>
    /// <param name="kind">The chart kind.</param>
    protected Chart(
        CoreMotionCanvas canvas,
        IChartView view,
        ChartKind kind)
    {
        Kind = kind;
        Canvas = canvas;
        canvas.Validated += OnCanvasValidated;
        canvas.FrameDrawn += OnCanvasFrameDrawn;

        _updateThrottler = new ActionThrottler(UpdateThrottlerUnlocked, TimeSpan.FromMilliseconds(50))
        {
            ThrottlerTimeSpan = view.UpdaterThrottler
        };

        _tooltipThrottler = new ActionThrottler(TooltipThrottlerUnlocked, TimeSpan.FromMilliseconds(50));
        _panningThrottler = new ActionThrottler(PanningThrottlerUnlocked, TimeSpan.FromMilliseconds(30));

#if NET5_0_OR_GREATER

        // Mac Catalyst reports as iOS via OperatingSystem.IsOSPlatform("iOS") but is
        // a desktop UX (hover, cursor, click). Treating it as mobile would cause
        // InvokePointerUp to leave _isTooltipCanceled set, blocking hover-after-pan
        // tooltips for the rest of the chart's lifetime.
        _isMobile = OperatingSystem.IsOSPlatform("Android")
                    || (OperatingSystem.IsOSPlatform("iOS") && !OperatingSystem.IsMacCatalyst());

#endif
    }

    /// <inheritdoc cref="IChartView.Measuring" />
    public event ChartEventHandler? Measuring;

    /// <inheritdoc cref="IChartView.UpdateStarted" />
    public event ChartEventHandler? UpdateStarted;

    /// <inheritdoc cref="IChartView.UpdateFinished" />
    public event ChartEventHandler? UpdateFinished;

    #region properties

    /// <summary>
    /// Gets the tool tip meta data.
    /// </summary>
    public ToolTipMetaData AutoToolTipsInfo { get; internal set; } = new();

    /// <summary>
    /// Gets the kind of the chart.
    /// </summary>
    public ChartKind Kind { get; protected set; }

    /// <summary>
    /// Gets whether the control is loaded.
    /// </summary>
    public bool IsLoaded { get; internal set; } = false;

    /// <summary>
    /// Gets the canvas.
    /// </summary>
    /// <value>
    /// The canvas.
    /// </value>
    public CoreMotionCanvas Canvas { get; private set; }

    /// <summary>
    /// Gets the visible series.
    /// </summary>
    /// <value>
    /// The drawable series.
    /// </value>
    public abstract IEnumerable<ISeries> VisibleSeries { get; }

    /// <summary>
    /// Gets the series.
    /// </summary>
    /// <value>
    /// The drawable series.
    /// </value>
    public abstract IEnumerable<ISeries> Series { get; }

    /// <summary>
    /// Enumerates the chart's series that contribute a heat gradient to the
    /// legend. Default reads <see cref="Series"/>; chart engines whose series
    /// don't satisfy <see cref="ISeries"/> (the geo map) override this.
    /// </summary>
    public virtual IEnumerable<IHeatLegendSource> EnumerateHeatLegendSources()
    {
        foreach (var series in Series)
            if (series is IHeatLegendSource source) yield return source;
    }

    /// <summary>
    /// Gets the view.
    /// </summary>
    /// <value>
    /// The view.
    /// </value>
    public abstract IChartView View { get; }

    /// <summary>
    /// The series context
    /// </summary>
    public SeriesContext SeriesContext { get; protected set; } = new([], null!);

    /// <summary>
    /// Gets the size of the control.
    /// </summary>
    /// <value>
    /// The size of the control.
    /// </value>
    public LvcSize ControlSize { get; protected set; } = new();

    /// <summary>
    /// Gets the draw margin location.
    /// </summary>
    /// <value>
    /// The draw margin location.
    /// </value>
    public LvcPoint DrawMarginLocation { get; protected set; } = new();

    /// <summary>
    /// Gets the size of the draw margin.
    /// </summary>
    /// <value>
    /// The size of the draw margin.
    /// </value>
    public LvcSize DrawMarginSize { get; protected set; } = new();

    /// <summary>
    /// Gets the legend position.
    /// </summary>
    /// <value>
    /// The legend position.
    /// </value>
    public LegendPosition LegendPosition { get; protected set; }

    /// <summary>
    /// Gets the legend.
    /// </summary>
    /// <value>
    /// The legend.
    /// </value>
    public IChartLegend? Legend { get; protected set; }

    /// <summary>
    /// Gets the tooltip position.
    /// </summary>
    /// <value>
    /// The tooltip position.
    /// </value>
    public TooltipPosition TooltipPosition { get; protected set; }

    /// <summary>
    /// Gets the tooltip finding strategy.
    /// </summary>
    /// <value>
    /// The tooltip finding strategy.
    /// </value>
    public FindingStrategy FindingStrategy { get; protected set; }

    /// <summary>
    /// Gets the tooltip.
    /// </summary>
    /// <value>
    /// The tooltip.
    /// </value>
    public IChartTooltip? Tooltip { get; protected set; }

    /// <summary>
    /// Gets the resolved animation shared by chart-default geometries (those without a
    /// per-element override). It is rebuilt in place from the view's
    /// <see cref="IChartView.AnimationsSpeed"/> / <see cref="IChartView.EasingFunction"/> on every
    /// measure (see <see cref="UpdateAnimation"/>), so already-created visuals pick up runtime
    /// changes without recreation. A null <see cref="Animation.EasingFunction"/> or a zero
    /// <see cref="Animation.Duration"/> disables animations.
    /// </summary>
    public Animation Animation { get; } = new(EasingFunctions.QuadraticOut, TimeSpan.Zero);

    /// <summary>
    /// Rebuilds <see cref="Animation"/> in place from the view's animation settings. Called once
    /// per measure, after the theme has been applied to the view (so themed or user-set values are
    /// already in place). This is the single place that resolves the chart-level animation;
    /// per-element overrides resolve against it in their own GetAnimation.
    /// </summary>
    internal void UpdateAnimation()
    {
        Animation.Duration = (long)View.AnimationsSpeed.TotalMilliseconds;
        Animation.EasingFunction = View.EasingFunction;
    }

    /// <summary>
    /// Gets the visual elements.
    /// </summary>
    /// <value>
    /// The visual elements.
    /// </value>
    public IEnumerable<IChartElement> VisualElements { get; protected set; } =
        [];

    internal event Action<Chart, LvcPoint>? PointerDown;
    internal event Action<Chart, LvcPoint>? PointerUp;
    internal event Action<Chart, LvcPoint>? PointerMove;

    internal bool DisableTooltipCache { get; set; }

    #endregion region

    /// <summary>
    /// Updates the chart.
    /// </summary>
    /// <param name="chartUpdateParams">The update params.</param>
    public virtual void Update(ChartUpdateParams? chartUpdateParams = null)
    {
        chartUpdateParams ??= new ChartUpdateParams();

        if (chartUpdateParams.IsAutomaticUpdate && !View.AutoUpdateEnabled) return;

        _updateThrottler.ThrottlerTimeSpan = View.UpdaterThrottler;

        if (!chartUpdateParams.Throttling)
        {
            _updateThrottler.ForceCall();
            return;
        }

        _updateThrottler.Call();
    }

    /// <summary>
    /// Finds the points near to the specified point.
    /// </summary>
    /// <param name="pointerPosition">The pointer position.</param>
    /// <returns></returns>
    public abstract IEnumerable<ChartPoint> FindHoveredPointsBy(LvcPoint pointerPosition);

    /// <inheritdoc cref="IChartView.GetPointsAt(LvcPointD, FindingStrategy, FindPointFor)"/>
    public IEnumerable<ChartPoint> GetPointsAt(
        LvcPointD point, FindingStrategy strategy = FindingStrategy.Automatic, FindPointFor findPointFor = FindPointFor.HoverEvent)
    {
        if (strategy == FindingStrategy.Automatic)
            strategy = Series.GetFindingStrategy();

        return HitTestAll(Series, new(point), strategy, findPointFor);
    }

    /// <inheritdoc cref="IChartView.GetVisualsAt(LvcPointD)"/>
    public IEnumerable<IChartElement> GetVisualsAt(LvcPointD point)
    {
        var location = new LvcPoint(point);

        // VisualElements is a collection of IChartElement, so it holds both visual families.
        // Casting to VisualElement threw for anything built on Visual, which is every visual in
        // the General/VisualElements samples. InvokePointerDown already hit tests through
        // IInteractable, the interface both families implement for exactly this reason.
        // CS0618: VisualElement is obsolete and still supported, that is the point of this branch.
#pragma warning disable CS0618
        foreach (var visual in VisualElements)
        {
            // A VisualElement can host children, so it runs its own, possibly nested, hit test.
            if (visual is VisualElement visualElement)
            {
                foreach (var hit in visualElement.IsHitBy(this, location)) yield return hit;
                continue;
            }

            // A Visual draws a single element, its hit box is the whole of it.
            if (visual is Visual v && v.GetHitBox().Contains(location)) yield return v;
        }
#pragma warning restore CS0618
    }

    /// <summary>
    /// Loads the control resources.
    /// </summary>
    public virtual void Load()
    {
        // At design time GetTheme below would JIT-load SkiaSharp paint types via
        // ThemesExtensions.AddDefaultTheme initializers, which crashes the .NET
        // Framework WinForms designer host on strong-name binding (#2182).
        // SkiaSharp's SKElement/SKControl already short-circuit paint at design
        // time, so there's nothing to set up.
        if (View.DesignerMode) return;

        IsLoaded = true;
        _isFirstDraw = true;
        var theme = GetTheme();
        View.Tooltip ??= theme.GetDefaultTooltip();
        View.Legend ??= theme.GetDefaultLegend();
        Update();
    }

    /// <summary>
    /// Unloads the control.
    /// </summary>
    public virtual void Unload()
    {
        _lastMeasureTimeStamp = -1;
        _isMeasureDeferred = false;
        IsLoaded = false;
        _everMeasuredElements.Clear();
        _toDeleteElements.Clear();

        if (_keepsHoverOnUnload)
        {
            // the next image finds the hovered points again and applies their hover state
            _activePoints.Clear();
        }
        else
        {
            // the chart leaves the view: end the hover as a pointer leave does, so it does not come
            // back with the old tooltip at a pointer position that is no longer over it.
            EndHover();
            if (_isToolTipOpen)
            {
                _isToolTipOpen = false;
                Tooltip?.Hide(this);
            }
        }

        Canvas.Dispose();
    }

    /// <summary>
    /// Unloads the chart after it was drawn to an image. The chart did not leave a view, so the
    /// pointer and the tooltip stay for the next image.
    /// </summary>
    internal void UnloadAfterImage()
    {
        _keepsHoverOnUnload = true;
        try { Unload(); }
        finally { _keepsHoverOnUnload = false; }
    }

    // Whether panning gestures actually move the chart. False on the base
    // Chart (Pie / Polar / GeoMap have no pan in the core pipeline);
    // CartesianChartEngine overrides to true when ZoomMode includes PanX or
    // PanY. Used to gate the press deadzone in InvokePointerMove — without
    // this, a >5px drag on a non-pannable chart would cancel the tooltip
    // (because _isPanning gets set) even though no pan actually happens.
    internal virtual bool IsPanEnabled => false;

    /// <summary>
    /// Invokes the pointer down event.
    /// </summary>
    /// <param name="point">The pointer position.</param>
    /// <param name="isSecondaryAction">Flags the action as secondary (normally right click or double tap on mobile)</param>
    protected internal virtual void InvokePointerDown(LvcPoint point, bool isSecondaryAction)
    {
        _isPointerDown = true;
        _pointerPreviousPanningPosition = point;
        // Seed _pointerPosition/_isPointerIn so the tooltip throttler called below
        // can draw at the press location even on platforms whose press doesn't
        // emit a synthetic Move (iOS UILongPressGestureRecognizer fires Began→Ended
        // with no Changed when the finger doesn't move).
        _pointerPosition = point;
        _isPointerIn = true;

        lock (Canvas.Sync)
        {
#if NET5_0_OR_GREATER
            if (_isMobile) _isTooltipCanceled = false;
#endif

            var strategy = FindingStrategy;

            if (strategy == FindingStrategy.Automatic)
                strategy = VisibleSeries.GetFindingStrategy();

            // fire the series event.
            foreach (var series in VisibleSeries)
            {
                if (!series.RequiresFindClosestOnPointerDown) continue;

                var points = HitTestSeries(series, point, strategy, FindPointFor.PointerDownEvent);
                if (points.IsNullOrEmpty()) continue;

                series.OnDataPointerDown(View, points, point);
            }

            // fire the chart event.
            var iterablePoints = HitTestAll(VisibleSeries, point, strategy, FindPointFor.PointerDownEvent);
            View.OnDataPointerDown(iterablePoints, point);

            // fire the visual elements event.
            var hitElements = GetInteractablesAt(point);

            foreach (var ve in hitElements)
                ve.InvokePointerDown(new VisualElementEventArgs(this, ve, point));

            View.OnVisualElementPointerDown(hitElements, point);
        }

        // experimental events from the chart engine.
        PointerDown?.Invoke(this, point);

        // Render the tooltip on press so a static tap opens it on every platform,
        // not only platforms whose native press also emits a Move (Android does,
        // iOS does not — see _pointerPosition seed above).
        _tooltipThrottler.Call();
    }

    /// <summary>
    /// Invokes the pointer move event.
    /// </summary>
    /// <param name="point">The pointer position.</param>
    protected internal virtual void InvokePointerMove(LvcPoint point)
    {
        _pointerPosition = point;
        _isPointerIn = true;

        // Pan engagement deadzone: with a finger down, defer pan until the pointer
        // has moved past PanEngageThresholdSq pixels from the press point. Without
        // this, every touch+move on mobile fires both tooltip and pan throttlers
        // simultaneously and the tooltip cannot lock on as the data scrolls
        // underneath the finger (issue #1957). On desktop the threshold is below
        // perceptible movement so click+drag still pans as before.
        if (_isPointerDown && !_isPanning && IsPanEnabled)
        {
            var pdx = point.X - _pointerPreviousPanningPosition.X;
            var pdy = point.Y - _pointerPreviousPanningPosition.Y;
            if (pdx * pdx + pdy * pdy > PanEngageThresholdSq)
            {
                _isPanning = true;
#if NET5_0_OR_GREATER
                _isTooltipCanceled = true;
#endif
                View.InvokeOnUIThread(CloseTooltip);
            }
        }

        if (!_isPanning) _tooltipThrottler.Call();

        // experimental events from the chart engine.
        PointerMove?.Invoke(this, point);

        if (!_isPanning) return;
        _pointerPanningPosition = point;
        _panningThrottler.Call();
    }

    /// <summary>
    /// Invokes the pointer up event.
    /// </summary>
    /// <param name="point">The pointer position.</param>
    /// <param name="isSecondaryAction">Flags the action as secondary (normally right click or double tap on mobile)</param>
    protected internal virtual void InvokePointerUp(LvcPoint point, bool isSecondaryAction)
    {
        _isPointerDown = false;

#if NET5_0_OR_GREATER
        if (_isMobile)
        {
            lock (Canvas.Sync)
            {
                _isTooltipCanceled = true;
            }

            View.InvokeOnUIThread(CloseTooltip);
        }
        else
        {
            // Clear the pan-engagement tooltip suppression on desktop so the next
            // hover after a drag-pan can show a tooltip again.
            _isTooltipCanceled = false;
        }
#endif

        // experimental events from the chart engine.
        PointerUp?.Invoke(this, point);

        if (!_isPanning) return;
        _isPanning = false;
        _pointerPanningPosition = point;
        _panningThrottler.Call();
    }

    /// <summary>
    /// Invokes the pointer out event.
    /// </summary>
    protected internal virtual void InvokePointerLeft()
    {
        EndHover();
        View.InvokeOnUIThread(CloseTooltip);
    }

    // The pointer is no longer over the chart: the hovered points leave their hover state, and
    // HoveredPointsChanged is raised with the points that left, only when there were any.
    private void EndHover()
    {
        _isPointerIn = false;
        var removed = CleanHoveredPoints([]);
        if (removed.Count > 0) View.OnHoveredPointsChanged(null, removed);
    }

    /// <summary>
    /// Measures this chart.
    /// </summary>
    /// <returns></returns>
    protected internal abstract void Measure();

    /// <summary>
    /// Sets the draw margin.
    /// </summary>
    /// <param name="controlSize">Size of the control.</param>
    /// <param name="margin">The margin.</param>
    /// <returns></returns>
    protected void SetDrawMargin(LvcSize controlSize, Margin margin)
    {
        DrawMarginSize = new LvcSize
        {
            Width = controlSize.Width - margin.Left - margin.Right,
            Height = controlSize.Height - margin.Top - margin.Bottom
        };

        DrawMarginLocation = new LvcPoint(margin.Left, margin.Top);
    }

    /// <summary>
    /// Hides the plot content by clipping the draw-margin and crosshair zones to a zero-area
    /// rectangle. Used by every chart engine when the draw margin collapses (the reserved margins
    /// exceed the control), so the previous, now-invalid frame is not left painted at its old
    /// transform. A constructed (location, size) rectangle is NOT <see cref="LvcRectangle.Empty"/> —
    /// Empty means "no clip / draw everywhere" — so even at the origin this reliably clips out all
    /// pixels. The legend, title and labels live in the NoClip zone and are intentionally untouched.
    /// </summary>
    protected void HidePlotZones()
    {
        var hidden = new LvcRectangle(new LvcPoint(), new LvcSize(0, 0));
        Canvas.Zones[CanvasZone.DrawMargin].Clip = hidden;
        Canvas.Zones[CanvasZone.XCrosshair].Clip = hidden;
        Canvas.Zones[CanvasZone.YCrosshair].Clip = hidden;
    }

    /// <summary>
    /// Resets the plot zone clips back to <see cref="LvcRectangle.Empty"/> (no clip). Engines that do
    /// not otherwise manage their clips (pie, polar, treemap, sankey) call this on a valid measure so
    /// a previous <see cref="HidePlotZones"/> is undone and the plot becomes visible again. Engines
    /// that set real clips on every valid measure (cartesian via RegisterClipZones, geo map) restore
    /// themselves and don't need it.
    /// </summary>
    protected void ResetPlotZoneClips()
    {
        Canvas.Zones[CanvasZone.DrawMargin].Clip = LvcRectangle.Empty;
        Canvas.Zones[CanvasZone.XCrosshair].Clip = LvcRectangle.Empty;
        Canvas.Zones[CanvasZone.YCrosshair].Clip = LvcRectangle.Empty;
    }

    /// <summary>
    /// Saves the previous size of the chart.
    /// </summary>
    protected void SetPreviousSize() => _previousSize = ControlSize;

    /// <summary>
    /// Invokes the <see cref="Measuring"/> event.
    /// </summary>
    /// <returns></returns>
    protected void InvokeOnMeasuring() => Measuring?.Invoke(View);

    /// <summary>
    /// Invokes the on update started.
    /// </summary>
    /// <returns></returns>
    protected void InvokeOnUpdateStarted()
    {
        SetPreviousSize();
        UpdateStarted?.Invoke(View);
    }

    /// <summary>
    /// Invokes the on update finished.
    /// </summary>
    /// <returns></returns>
    protected void InvokeOnUpdateFinished() => UpdateFinished?.Invoke(View);

    /// <summary>
    /// Returns a value indicating if the control size changed.
    /// </summary>
    /// <returns></returns>
    protected bool SizeChanged() => _previousSize.Width != ControlSize.Width || _previousSize.Height != ControlSize.Height;

    /// <summary>
    /// Called when the updated the throttler is unlocked.
    /// </summary>
    /// <returns></returns>
    protected virtual Task UpdateThrottlerUnlocked()
    {
        return Task.Run(() =>
        {
            View.InvokeOnUIThread(() =>
            {
                try
                {
                    lock (Canvas.Sync)
                    {
                        Measure();
                    }
                }
                catch (Exception ex)
                {
                    // The measure runs inside a fire-and-forget Task.Run, so an unhandled
                    // exception here disappears into the unobserved-task pipeline. Surface
                    // it via Trace so users with a TraceListener attached (Visual Studio's
                    // Output window, file/EventLog listeners in production) get a signal
                    // instead of a silently blank chart. See issue #1826.
                    Trace.WriteLine("[LiveCharts] chart update failed: " + ex);
                }
            });
        });
    }

    /// <summary>
    /// Initializes the visuals collector.
    /// </summary>
    protected void InitializeVisualsCollector() =>
        _toDeleteElements = [.. _everMeasuredElements];

    // The hit points of all the series; evaluated when it is enumerated.
    private IEnumerable<ChartPoint> HitTestAll(
        IEnumerable<ISeries> series, LvcPoint point, FindingStrategy strategy, FindPointFor findPointFor)
    {
        foreach (var s in series)
            foreach (var hit in HitTestSeries(s, point, strategy, findPointFor))
                yield return hit;
    }

    private IEnumerable<IInternalInteractable> GetInteractablesAt(LvcPoint point)
    {
        foreach (var element in _everMeasuredElements)
            if (element is IInternalInteractable interactable && interactable.GetHitBox().Contains(point))
                yield return interactable;
    }

    // The elements behind the series of the view (a series in XAML wraps the real one); evaluated when it is enumerated.
    private protected static IEnumerable<ISeries> GetSources(IEnumerable<ISeries>? series)
    {
        if (series is null) yield break;
        foreach (var s in series) yield return (ISeries)s.ChartElementSource;
    }

    private protected static IEnumerable<ISeries> GetVisible(IEnumerable<ISeries> series)
    {
        foreach (var s in series)
            if (s.IsVisible) yield return s;
    }

    private protected IEnumerable<ChartPoint> FindHoveredPoints(LvcPoint pointerPosition)
    {
        foreach (var series in VisibleSeries)
        {
            if (!series.IsHoverable) continue;
            foreach (var point in series.FindHitPoints(this, pointerPosition, FindingStrategy.CompareAll, FindPointFor.HoverEvent))
                yield return point;
        }
    }

    /// <summary>
    /// Hit-tests a series, giving a provider render override the chance to answer instead
    /// of the per-point fetch. Falls back to the series' own hit-test.
    /// </summary>
    internal IEnumerable<ChartPoint> HitTestSeries(
        ISeries series, LvcPoint pointerPosition, FindingStrategy strategy, FindPointFor findPointFor)
        => ChartEngine.GetRenderOverrideFor(series, Provider)
               ?.TryFindHitPoints(series, this, pointerPosition, strategy, findPointFor)
           ?? series.FindHitPoints(this, pointerPosition, strategy, findPointFor);

    /// <summary>
    /// Adds a visual element to the chart.
    /// </summary>
    public void AddVisual(IChartElement element)
    {
        if (element is not ISeries s ||
            ChartEngine.GetRenderOverrideFor(s, Provider) is not { } renderOverride ||
            !renderOverride.TryRender(s, this))
        {
            element.Invalidate(this);
        }
        // else: the override took over rendering this series and owns its visuals.

        element.RemoveOldPaints(View);
        _ = _everMeasuredElements.Add(element);
        _ = _toDeleteElements.Remove(element);
    }

    /// <summary>
    /// Removes a visual element from the chart.
    /// </summary>
    public void RemoveVisual(IChartElement element)
    {
        element.RemoveFromUI(this);
        _ = _everMeasuredElements.Remove(element);
        _ = _toDeleteElements.Remove(element);
    }

    /// <summary>
    /// Gets the legend position.
    /// </summary>
    /// <returns>The position.</returns>
    public LvcPoint GetLegendPosition()
    {
        var actualChartSize = ControlSize;
        float x = 0f, y = 0f;

        if (LegendPosition == LegendPosition.Top)
        {
            x = actualChartSize.Width * 0.5f - _legendSize.Width * 0.5f;
            y = _titleHeight;
        }
        if (LegendPosition == LegendPosition.Bottom)
        {
            x = actualChartSize.Width * 0.5f - _legendSize.Width * 0.5f;
            y = actualChartSize.Height - _legendSize.Height;
        }
        if (LegendPosition == LegendPosition.Left)
        {
            x = 0f;
            y = actualChartSize.Height * 0.5f - _legendSize.Height * 0.5f;
        }
        if (LegendPosition == LegendPosition.Right)
        {
            x = actualChartSize.Width - _legendSize.Width;
            y = actualChartSize.Height * 0.5f - _legendSize.Height * 0.5f;
        }

        return new(x, y);
    }

    /// <summary>
    /// Determines whether the specified series is drawn in the UI already for the given chart.
    /// </summary>
    /// <param name="seriesId">The series id.</param>
    /// <returns>A boolean indicating whether the series is drawn.</returns>
    public bool IsDrawn(int seriesId) => _drawnSeries.Contains(seriesId);

    // a chart asks the backend of its view, two backends can live in the same app.
    private LiveChartsSettings BackendSettings => (View as IBackendView)?.Settings ?? LiveCharts.DefaultSettings;

    /// <summary>
    /// Gets the provider of the backend that draws this chart.
    /// </summary>
    internal ChartEngine Provider => BackendSettings.GetProvider();

    /// <summary>
    /// Gets the active theme.
    /// </summary>
    /// <returns></returns>
    public Theme GetTheme()
    {
        var theme = View.ChartTheme ?? BackendSettings.GetTheme();
        theme.Setup(View.IsDarkMode);
        Canvas._virtualBackgroundColor = theme.VirtualBackroundColor;
        return theme;
    }

    /// <summary>
    /// Applies the current theme to the chart.
    /// </summary>
    public virtual void ApplyTheme() =>
        // this is not optimal, we should only update the colors instead of re-measuring everything.
        Measure();

    /// <summary>
    /// Collects and deletes from the UI the unused visuals.
    /// </summary>
    protected void CollectVisuals()
    {
        foreach (var visual in _toDeleteElements)
        {
            if (visual is ISeries series)
            {
                // Let a provider render override release any resources it allocated
                // for this series before the series itself is disposed.
                ChartEngine.GetRenderOverrideFor(series, Provider)?.OnRemoved(View, series);

                // series delete softly and animate as they leave the UI.
                // UPDATE
                // actually series are not even removed sofly.. this is only disposing things
                // and causes bugs such as #1164
                series.SoftDeleteOrDispose(View);
            }
            else
            {
                visual.RemoveFromUI(this);
            }

            _ = _everMeasuredElements.Remove(visual);
        }

        _toDeleteElements = [];
    }

    /// <summary>
    /// Draws the legend and appends the size of the legend to the current margin calculation.
    /// </summary>
    /// <param name="ts">The top margin.</param>
    /// <param name="bs">The bottom margin.</param>
    /// <param name="ls">The left margin.</param>
    /// <param name="rs">The right margin.</param>
    protected void DrawLegend(ref float ts, ref float bs, ref float ls, ref float rs)
    {
        if (Legend is null || LegendPosition == LegendPosition.Hidden)
        {
            Legend?.Hide(this);
            return;
        }

        _legendSize = Legend.Measure(this);

        switch (LegendPosition)
        {
            case LegendPosition.Top: ts += _legendSize.Height; break;
            case LegendPosition.Left: ls += _legendSize.Width; break;
            case LegendPosition.Right: rs += _legendSize.Width; break;
            case LegendPosition.Bottom: bs += _legendSize.Height; break;
            case LegendPosition.Hidden:
            default:
                break;
        }

        Legend.Draw(this);
        _preserveFirstDraw = _isFirstDraw;
    }

    /// <summary>
    /// Draws the current tool tip, requires canvas invalidation after this call.
    /// </summary>
    /// <returns>A value indicating whether the tooltip was drawn.</returns>
    protected bool DrawToolTip()
    {
        var x = _pointerPosition.X;
        var y = _pointerPosition.Y;

        if (Tooltip is null || !_isPointerIn ||
            x < DrawMarginLocation.X || x > DrawMarginLocation.X + DrawMarginSize.Width ||
            y < DrawMarginLocation.Y || y > DrawMarginLocation.Y + DrawMarginSize.Height)
        {
            return false;
        }

        var hovered = new HashSet<ChartPoint>(FindHoveredPointsBy(_pointerPosition));
        var added = new HashSet<ChartPoint>();

        foreach (var point in hovered)
        {
            if (_activePoints.Contains(point) &&
                point.HoverKey.Item1 == point.Coordinate.PrimaryValue &&
                point.HoverKey.Item2 == point.Coordinate.SecondaryValue)
            {
                continue;
            }

            point.Context.Series.OnPointerEnter(point);

            _ = _activePoints.Add(point);
            _ = added.Add(point);
            point.HoverKey = (point.Coordinate.PrimaryValue, point.Coordinate.SecondaryValue);
        }

        var removed = CleanHoveredPoints(hovered);

        var tooltipDataChanged =
            added.Count > 0 || removed.Count > 0 || DisableTooltipCache;

        if (tooltipDataChanged)
            View.OnHoveredPointsChanged(added, removed);

        if (hovered.Count == 0 || TooltipPosition == TooltipPosition.Hidden)
        {
            _isToolTipOpen = false;
            Tooltip?.Hide(this);
            return false;
        }

        if (tooltipDataChanged)
        {
            Tooltip?.Show(hovered, this);
            _isToolTipOpen = true;
        }

        return true;
    }

    /// <summary>
    /// Gets the next series id.
    /// </summary>
    /// <returns></returns>
    protected int GetNextSeriesId() => _nextSeriesId++;

    internal void ResetNextSeriesId()
    {
        _nextSeriesId = 0;
        _drawnSeries = [];
    }

    /// <summary>
    /// Measures the title.
    /// </summary>
    /// <returns></returns>
    /// <exception cref="Exception"></exception>
    protected LvcSize MeasureTitle()
    {
        // Visual is the recommended type for the title,
        // more flexibility compared with VisualElement.
        if (View.Title?.ChartElementSource is Visual v)
        {
            // The title is themed on invalidation, which does not happen until AddTitleToChart,
            // a full layout pass later. GetHitBox below already needs the themed paint: a label
            // with no paint can not be measured, so theme it now.
            v.ApplyTheme(this);
            return v.GetHitBox().Size;
        }

        // VisualElement is an older type for the title, this is kept for compatibility.
        // CS0618: it is obsolete and still supported, that is what this branch is for.
#pragma warning disable CS0618
        if (View.Title?.ChartElementSource is VisualElement ve)
            return ve.Measure(this);
#pragma warning restore CS0618

        throw new Exception("The title must be a Visual or a VisualElement.");
    }

    // The fraction of a label's size that lies before its X/Y for the given alignment.
    private static float GetAlignFactor(Align align) => align switch
    {
        Align.Middle => 0.5f,
        Align.End => 1f,
        _ => 0f
    };

    /// <summary>
    /// Adds the title to the chart.
    /// </summary>
    /// <exception cref="Exception"></exception>
    protected void AddTitleToChart()
    {
        // Visual is the recommended type for the title,
        // more flexibility compared with VisualElement.
        if (View.Title?.ChartElementSource is Visual v && v.DrawnElement is not null)
        {
            // Not every path measured the title first (PolarChartEngine skips MeasureTitle when
            // it fits to bounds), and GetHitBox below needs the themed paint.
            v.ApplyTheme(this);

            var size = v.GetHitBox().Size;

            // The title's box goes at the top, centered. A label is drawn relative to its X and Y
            // by its alignment (Start: its left/top edge is there, Middle: its center, End: its
            // right/bottom edge), so shift X and Y by the same fraction of its size (#2371).
            var (alignX, alignY) = v.DrawnElement is BaseLabelGeometry label
                ? (GetAlignFactor(label.HorizontalAlign), GetAlignFactor(label.VerticalAlign))
                : (0f, 0f);

            v.DrawnElement.X = ControlSize.Width * 0.5f - size.Width * 0.5f + size.Width * alignX;
            v.DrawnElement.Y = size.Height * alignY;
            AddVisual(((IChartElement)v).ChartElementSource);
            return;
        }

        // VisualElement is an older type for the title, this is kept for compatibility.
        // CS0618: it is obsolete and still supported, that is what this branch is for.
#pragma warning disable CS0618
        if (View.Title?.ChartElementSource is VisualElement ve)
        {
            var titleSize = ve.Measure(this);
            ve.AlignToTopLeftCorner();
            ve.X = ControlSize.Width * 0.5f - titleSize.Width * 0.5f;
            ve.Y = 0;
            AddVisual(((IChartElement)ve).ChartElementSource);
            return;
        }
#pragma warning restore CS0618

        throw new Exception("The title must be a Visual or a VisualElement.");
    }

    /// <summary>
    /// Determines whether this instance is rendering the previous measure request.
    /// </summary>
    protected bool IsRendering()
    {
        // Why is this method needed?
        // It is a fix for https://github.com/beto-rodriguez/LiveCharts2/issues/1944
        // it ensures that the chart is not measured while the canvas is not rendering frames.
        // there could be multiple reasons for this including:
        // - the chart is not visible
        // - the chart is virtualized by the UI framework

        // after trying https://github.com/beto-rodriguez/LiveCharts2/pull/1945 I realized
        // that it will be messy to handle this in the UI framework side, I tested and
        // there are multiple reasons where the UI framework fails to notify whether the
        // control is the viewport, and also there are even framework that do not provide an API for this.

        // so lets handle this on our side. we will save the time the chart was measured and the time the canvas
        // rendered the last frame, if both timestamps are different it means the canvas is rendering
        // and we are safe to keep measuring, otherwise we skip measuring until the canvas renders a new frame.

        // hack. a flag to remove this check in unit tests.
        if (CoreMotionCanvas.IsTesting)
            return true;

        var canMeasure = Canvas._lastFrameTimestamp != _lastMeasureTimeStamp;

        if (canMeasure)
            _lastMeasureTimeStamp = Canvas._lastFrameTimestamp;
        else
            // Don't drop the request: the previous measure invalidated the canvas, so the
            // platform draws a frame as soon as it can (e.g. when a hidden chart is shown
            // again), and OnCanvasFrameDrawn measures then. Before, the request was lost and
            // the chart kept stale data until its next update (#2405).
            _isMeasureDeferred = true;

        return canMeasure;
    }

    private void OnCanvasFrameDrawn(CoreMotionCanvas canvas)
    {
        // runs on the thread that draws the frame (a render thread on some platforms);
        // Update() can be called from any thread.
        if (!_isMeasureDeferred) return;
        _isMeasureDeferred = false;

        if (!IsLoaded) return;

        // not an automatic update: the measure it replaces was already requested, so it
        // must run even if the view disabled automatic updates.
        Update(new ChartUpdateParams { IsAutomaticUpdate = false });
    }

    private List<ChartPoint> CleanHoveredPoints(HashSet<ChartPoint> hovered)
    {
        var removed = new List<ChartPoint>();

        IEnumerable<ChartPoint> active = _activePoints;

#if NET5_0_OR_GREATER
#else
        active = new List<ChartPoint>(active);
#endif

        foreach (var point in active)
        {
            if (hovered.Contains(point)) continue;

            point.Context.Series.OnPointerLeft(point);
            _ = _activePoints.Remove(point);
            removed.Add(point);
        }

        return removed;
    }

    // internal (not private) so CoreTests can synchronously drive the hover
    // pipeline without waiting on the 50ms ActionThrottler delay; production
    // call sites only reach this through _tooltipThrottler.
    internal Task TooltipThrottlerUnlocked()
    {
        return Task.Run(() =>
             View.InvokeOnUIThread(() =>
             {
                 lock (Canvas.Sync)
                 {
#if NET5_0_OR_GREATER
                     if (_isTooltipCanceled) return;
#endif
                     var tooltipDrawn = DrawToolTip();
                     if (!tooltipDrawn) return;

                     Canvas.Invalidate();
                 }
             }));
    }

    /// <summary>
    /// Called when the panning throttler fires. The base implementation handles
    /// cartesian pan; subclasses (GeoMapChart) override to plug in their own
    /// panning strategy while still reusing the base throttler + deadzone.
    /// </summary>
    protected virtual Task PanningThrottlerUnlocked()
    {
        return Task.Run(() =>
            View.InvokeOnUIThread(() =>
            {
                if (this is not CartesianChartEngine) return;
                PanToPointer();
            }));
    }

    /// <summary>
    /// Pans a cartesian chart by the pointer movement since the last pan step.
    /// </summary>
    internal void PanToPointer()
    {
        if (this is not CartesianChartEngine cartesianChart) return;

        lock (Canvas.Sync)
        {
            var dx = _pointerPanningPosition.X - _pointerPreviousPanningPosition.X;
            var dy = _pointerPanningPosition.Y - _pointerPreviousPanningPosition.Y;

            // the step was already applied (e.g. on pointer up, before the bounce-back);
            // panning by zero would still move a view that is past the data.
            if (dx == 0 && dy == 0) return;

            cartesianChart.Pan(((ICartesianChartView)cartesianChart.View).ZoomMode, new LvcPoint(dx, dy));
            _pointerPreviousPanningPosition = new LvcPoint(_pointerPanningPosition.X, _pointerPanningPosition.Y);
        }
    }

    private void CloseTooltip()
    {
        _isToolTipOpen = false;
        Tooltip?.Hide(this);
        _ = CleanHoveredPoints([]);

        if (this is CartesianChartEngine cartesianChart)
        {
            foreach (var ax in cartesianChart.XAxes) ax.ClearCrosshair(cartesianChart);
            foreach (var ay in cartesianChart.YAxes) ay.ClearCrosshair(cartesianChart);
        }
    }

    private void OnCanvasValidated(CoreMotionCanvas chart) => InvokeOnUpdateFinished();
}
