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
using System.Text;
using LiveChartsCore.Drawing;
using LiveChartsCore.Painting;

namespace LiveChartsCore.Motion;

/// <summary>
/// Defines a canvas that is able to animate the shapes inside it.
/// </summary>
public class CoreMotionCanvas : IDisposable
{
    private static readonly Stopwatch s_clock = new();
    private int _frames = 0;
    private Stopwatch? _fspSw;
    private int _jitteredDrawCount;
    private double _totalDrawTime = 0;
    private double _lastDrawTime = 0;
    private double _lastKnownFPS = 0;
    private double _averageRenderTime = 0;
    private double _totalFrames = double.Epsilon;
    private double _totalSeconds = 0;
    internal long _lastFrameTimestamp;
    internal TimeSpan _nextFrameDelay = s_baseFrameDelay;
    private readonly List<(Paint Task, IDrawnElement Geometry)> _toRemoveGeometries = [];
    private static readonly double s_ticksPerMillisecond = Stopwatch.Frequency / 1000d;
    private static readonly TimeSpan s_baseFrameDelay = TimeSpan.FromMilliseconds(1000d / LiveCharts.RenderingSettings.LiveChartsRenderLoopFPS);
    private static readonly long s_jitterThreshold = s_baseFrameDelay.Ticks / 2;
    internal LvcColor _virtualBackgroundColor;
    internal static string? s_externalRenderer;
    internal static string? s_rendererName;
    internal static string? s_tickerName;

    static CoreMotionCanvas()
    {
        s_clock.Start();
    }

    /// <summary>
    /// The frame request handler delegate.
    /// </summary>
    /// <param name="context"></param>
    public delegate void FrameRequestHandler(DrawingContext context);

    internal CanvasZone[] Zones
    {
        get
        {
            if (field.Length > 0)
                return field;

            // if the zones are not initialized, we create them
            field = CanvasZone.CreateZones();

            return field;
        }
        set => field = value;
    } = [];

    // While a frame is drawn, the animated properties read the time captured when the frame
    // started instead of reading the clock again: one read per frame instead of one per property
    // read (hundreds of thousands per frame with many points), and one instant for the whole
    // frame. Thread static because canvases can draw on different threads.
    [ThreadStatic] private static bool t_isDrawingFrame;
    [ThreadStatic] private static long t_frameMilliseconds;

    /// <summary>
    /// Gets the clock elapsed time in milliseconds; while a frame is drawn, the time when the frame started.
    /// </summary>
    public static long ElapsedMilliseconds =>
        DebugElapsedMilliseconds > -1
            ? DebugElapsedMilliseconds
            : t_isDrawingFrame ? t_frameMilliseconds : s_clock.ElapsedMilliseconds;

    /// <summary>
    /// Freezes the clock until the returned scope is disposed: the animated properties a measure sets read one
    /// instant, as they do in a frame, instead of reading the clock once or twice per property set. Inside a frame
    /// (or a measure that is already frozen) the outer instant is kept.
    /// </summary>
    internal static ClockScope FreezeClock()
    {
        var scope = new ClockScope(t_isDrawingFrame, t_frameMilliseconds);
        if (!t_isDrawingFrame)
        {
            t_frameMilliseconds = s_clock.ElapsedMilliseconds;
            t_isDrawingFrame = true;
        }
        return scope;
    }

    internal readonly struct ClockScope(bool wasFrozen, long previous) : IDisposable
    {
        public void Dispose()
        {
            t_isDrawingFrame = wasFrozen;
            t_frameMilliseconds = previous;
        }
    }

    internal static long DebugElapsedMilliseconds { get; set; } = -1;
    internal static bool IsTesting { get; set; }

    // Lets a platform view announce that the chart is visible again after a period
    // off-screen (e.g., scrolled into view, tab activated). Bumping the frame
    // timestamp prevents Chart.IsRendering() from suppressing the next measure
    // request that would otherwise be blocked because the canvas has not painted.
    // Used by the Avalonia view; see https://github.com/Live-Charts/LiveCharts2/issues/1986
    internal void NotifyPlatformVisible() =>
        _lastFrameTimestamp = s_clock.ElapsedTicks;

    internal bool DisableAnimations { get; set; }

    /// <summary>
    /// Occurs when the visual is invalidated.
    /// </summary>
    public event Action<CoreMotionCanvas>? Invalidated;

    /// <summary>
    /// Occurs when all the visuals in the canvas are valid.
    /// </summary>
    public event Action<CoreMotionCanvas>? Validated;

    // Raised after every drawn frame, valid or not. The chart uses it to run a measure that
    // Chart.IsRendering() blocked while no frame was being drawn (#2405).
    internal event Action<CoreMotionCanvas>? FrameDrawn;

    /// <summary>
    /// Returns true if the visual is valid.
    /// </summary>
    /// <value>
    ///   <c>true</c> if this instance is valid; otherwise, <c>false</c>.
    /// </value>
    public bool IsValid { get; private set; }

    /// <summary>
    /// Gets the synchronize object.
    /// </summary>
    /// <value>
    /// The synchronize.
    /// </value>
    public object Sync { get; internal set => field = value ?? new object(); } = new();

    /// <summary>
    /// Gets the name of the renderer associated with the current canvas instance.
    /// </summary>
    public string RendererName => s_rendererName ?? "unknown renderer";

    /// <summary>
    /// Draws the frame.
    /// </summary>
    /// <param name="context">The context.</param>
    public void DrawFrame<TDrawingContext>(TDrawingContext context)
        where TDrawingContext : DrawingContext
    {
#if DEBUG
        if (LiveCharts.EnableLogging)
            Trace.WriteLine(
                $"[core canvas frame drawn] ".PadRight(60) +
                $"thread: {Environment.CurrentManagedThreadId}");
#endif

        var showFps = LiveCharts.RenderingSettings.ShowFPS;
        var drawStartTime = s_clock.ElapsedTicks;
        _lastFrameTimestamp = drawStartTime;

        lock (Sync)
        {
            var wasDrawingFrame = t_isDrawingFrame;
            var previousFrameTime = t_frameMilliseconds;
            t_frameMilliseconds = s_clock.ElapsedMilliseconds;
            t_isDrawingFrame = true;

            try
            {
                context.OnBeginDraw();

                var isValid = true;

                // _toRemoveGeometries is a reusable scratch list; cleared at the end of each draw
                // pass. Per-frame allocation here showed up as easy waste in perf profiling — in
                // steady state nothing is removed.
                foreach (var zoneIndex in CanvasZone.DrawOrder)
                {
                    var zone = Zones[zoneIndex];
                    context.OnBeginZone(zone);

                    foreach (var task in zone.EnumerateTasks())
                    {
                        if (DisableAnimations) task.CompleteTransition(null);
                        task.IsValid = true;

                        context.SelectPaint(task);

                        foreach (var geometry in task.GetGeometries(this))
                        {
                            if (geometry is null) continue;
                            if (DisableAnimations) geometry.CompleteTransition(null);

                            geometry.IsValid = true;

                            if (!task.IsPaused)
                            {
                                context.ActiveOpacity = geometry.Opacity;
                                context.Draw(geometry);
                            }

                            isValid = isValid && geometry.IsValid;

                            if (geometry.IsValid && geometry.RemoveOnCompleted)
                                _toRemoveGeometries.Add((task, geometry));
                        }

                        isValid = isValid && task.IsValid;

                        if (task.RemoveOnCompleted && task.IsValid)
                            zone.RemoveTask(task);

                        context.ClearPaintSelection(task);
                    }

                    context.OnEndZone(zone);
                }

                for (var i = 0; i < _toRemoveGeometries.Count; i++)
                {
                    var (task, geometry) = _toRemoveGeometries[i];
                    task.RemoveGeometryFromPaintTask(this, geometry);

                    // if we removed at least one geometry, we need to redraw the control
                    // to ensure it is not present in the next frame
                    isValid = false;
                }
                _toRemoveGeometries.Clear();

                if (showFps)
                {
                    MeasureFPS(drawStartTime);

                    var sb = new StringBuilder();

    #if DEBUG
                    sb.Append($"[~~ {_lastKnownFPS:N2} ~~] FPS (DEBUG)");
    #else
                    sb.Append($"[ {_lastKnownFPS:N2} ] FPS");
    #endif
                    sb.Append($"`[ {_lastDrawTime:N2}ms / {_averageRenderTime:N2}ms ] render time last / avrg");

                    if (s_externalRenderer is null)
                    {
                        sb.Append($"`{s_rendererName}");
                        var isVSynced = LiveCharts.RenderingSettings.UseGPU && LiveCharts.RenderingSettings.TryUseVSync;
                        sb.Append($"`[ {(isVSynced ? "VSync" : "VSync disabled")} ] handled by {s_tickerName}");
                    }
                    else
                    {
                        sb.Append($"`{s_externalRenderer}");
                        sb.Append($"`{s_tickerName}");
                    }

                    if (_jitteredDrawCount > 0)
                        sb.Append(
                                $"`[ {_jitteredDrawCount} ] jittered draws");

                    context.LogOnCanvas(sb.ToString());
                }

                IsValid = isValid;

                context.OnEndDraw();
            }
            finally
            {
                t_isDrawingFrame = wasDrawingFrame;
                t_frameMilliseconds = previousFrameTime;
            }
        }

        FrameDrawn?.Invoke(this);

        if (IsValid)
        {
            Validated?.Invoke(this);

            if (showFps)
            {
                // restart the count when the canvas is valid.
                _frames = 0;
                _fspSw = null;
                _totalDrawTime = 0;
                _totalFrames = 0;
                _totalSeconds = 0;
            }
        }

        if (!LiveCharts.RenderingSettings.TryUseVSync)
        {
            var timeInDrawOperation = s_clock.ElapsedTicks - drawStartTime;
            var delay = s_baseFrameDelay.Ticks - timeInDrawOperation;

            TimeSpan frameDelay;

            if (delay <= s_jitterThreshold)
            {
                _jitteredDrawCount++;
                frameDelay = s_baseFrameDelay;
            }
            else
            {
                frameDelay = new TimeSpan(delay);
            }

            _nextFrameDelay = frameDelay;
        }
    }

    /// <summary>
    /// Gets the drawables count.
    /// </summary>
    public int DrawablesCount
    {
        get
        {
            var count = 0;
            foreach (var zone in Zones) count += zone.CountTasks();
            return count;
        }
    }

    /// <summary>
    /// Invalidates this instance.
    /// </summary>
    public void Invalidate()
    {
        IsValid = false;
        Invalidated?.Invoke(this);
    }

    /// <summary>
    /// Adds a drawable task.
    /// </summary>
    /// <param name="task">The task.</param>
    /// <param name="style">The paint style.</param>
    /// <param name="zone">The zone.</param>
    public void AddDrawableTask(Paint task, PaintStyle style = PaintStyle.Undefined, int zone = CanvasZone.NoClip)
    {
        if (task == Paint.Default) return;

        if (style != PaintStyle.Undefined)
            task.PaintStyle = style;

        lock (Sync) Zones[zone].AddTask(task);
    }

    /// <summary>
    /// Adds a geometry (or geometries) to the canvas in the <see cref="CanvasZone.NoClip"/> zone.
    /// </summary>
    /// <returns>
    /// The task created to manage the geometries.
    /// </returns>
    public DrawnTask AddGeometry(params IDrawnElement[] geometries) =>
        AddGeometry(CanvasZone.NoClip, geometries);

    /// <summary>
    /// Adds a geometry (or geometries) to the canvas in the given zone.
    /// </summary>
    /// <param name="zone">The canvas zone to add the task to.</param>
    /// <param name="geometries">The geometries to add.</param>
    /// <returns>
    /// The task created to manage the geometries.
    /// </returns>
    public DrawnTask AddGeometry(int zone, params IDrawnElement[] geometries)
    {
        var task = new DrawnTask(this, geometries);

        // the zone lookup is inside the lock too: Clear/Dispose replace Zones, and a task added to
        // the old array would never be drawn.
        lock (Sync)
        {
            if (!TryGetValue(zone, out var canvasZone))
                throw new ArgumentOutOfRangeException(nameof(zone), zone, "The canvas zone does not exist.");

            canvasZone.AddTask(task);
        }

        return task;
    }

    /// <summary>
    /// Moves a task to the given zone, without disposing it or its geometries.
    /// </summary>
    internal void MoveTaskToZone(Paint task, int zone)
    {
        lock (Sync)
        {
            if (!TryGetValue(zone, out var target))
                throw new ArgumentOutOfRangeException(nameof(zone), zone, "The canvas zone does not exist.");

            if (target.ContainsTask(task)) return;

            foreach (var z in Zones)
                if (z.RemoveTask(task)) break;

            target.AddTask(task);
        }
    }

    private bool TryGetValue(int zone, out CanvasZone canvasZone)
    {
        if ((uint)zone < (uint)Zones.Length)
        {
            canvasZone = Zones[zone];
            return true;
        }

        canvasZone = null!;
        return false;
    }

    /// <summary>
    /// Removes the paint task.
    /// </summary>
    /// <param name="task">The task.</param>
    public void RemovePaintTask(Paint task)
    {
        // Under Sync, like DrawFrame: on platforms that draw on another thread (Avalonia's
        // render thread) this runs on the UI thread, e.g. from Unload or a paint setter, and
        // disposing the native paints while a frame draws them crashed in SkiaSharp.
        lock (Sync)
        {
            // DisposePaints fires the OnDisposed hook — needed for geometries that hold cached
            // native resources (e.g. VectorGeometry's SKPath) even if they don't own their own
            // paints. DisposePaints null-checks the paints internally.
            foreach (var geometry in task.GetGeometries(this))
                geometry.DisposePaints();

            task.ReleaseCanvas(this);

            foreach (var zone in Zones)
                if (zone.RemoveTask(task))
                    break;
        }
    }

    /// <summary>
    /// Clears the canvas and tasks.
    /// </summary>
    public void Clear()
    {
        lock (Sync) Clean(); // see RemovePaintTask
        Invalidate();
    }

    /// <summary>
    /// Counts the geometries.
    /// </summary>
    /// <returns></returns>
    public int CountGeometries()
    {
        var count = 0;

        foreach (var zone in Zones)
            foreach (var task in zone.EnumerateTasks())
                foreach (var geometry in task.GetGeometries(this))
                    count++;

        return count;
    }

    /// <summary>
    /// Counts the paint tasks in the canvas.
    /// </summary>
    /// <returns>the paints count in all zones.</returns>
    public int CountPaintTasks()
    {
        var count = 0;
        foreach (var zone in Zones)
            count += zone.CountTasks();
        return count;
    }

    /// <summary>
    /// Checks if the canvas contains a paint task.
    /// </summary>
    /// <param name="task">The task.</param>
    /// <returns>A value indicating if the task is contained.</returns>
    public bool ContainsPaintTask(Paint task)
    {
        foreach (var zone in Zones)
            if (zone.ContainsTask(task))
                return true;

        return false;
    }


    /// <summary>
    /// Releases the resources.
    /// </summary>
    public void Dispose()
    {
        lock (Sync)
        {
            Clean();
            IsValid = true;
        }
    }

    private void Clean()
    {
        foreach (var zone in Zones)
        {
            foreach (var task in zone.EnumerateTasks())
            {
                // See RemovePaintTask: DisposePaints reaches OnDisposed on geometries with
                // cached native resources regardless of paint ownership.
                foreach (var geometry in task.GetGeometries(this))
                    geometry.DisposePaints();

                task.DisposeTask();
                task.ReleaseCanvas(this);
            }

            zone.ClearTasks();
        }

        Zones = [];
    }

    private void MeasureFPS(long drawStartTime)
    {
        if (s_clock.ElapsedMilliseconds < 3000)
            return; // we only start measuring after 3 seconds, to improve accuracy.

        _totalDrawTime += (s_clock.ElapsedTicks - drawStartTime) / s_ticksPerMillisecond;

        if (_fspSw is null)
        {
            _fspSw = new();
            _fspSw.Start();
        }

        const int logEach = 20;
        _frames++;

        if (_frames % logEach == 0)
        {
            var elapsedSeconds = _fspSw.ElapsedMilliseconds / 1000d;

            _totalFrames += logEach;
            _totalSeconds += elapsedSeconds;
            _lastKnownFPS = _totalFrames / _totalSeconds;
            _averageRenderTime = _totalDrawTime / _totalFrames;

            // it not exactly the last frame time, is the 20th frame time
            // so we can actually read the time in the log.
            _lastDrawTime = (s_clock.ElapsedTicks - drawStartTime) / s_ticksPerMillisecond;

            _fspSw.Restart();
        }
    }
}
