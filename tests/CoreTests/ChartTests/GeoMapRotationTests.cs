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

using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using LiveChartsCore;
using LiveChartsCore.Drawing;
using LiveChartsCore.Geo;
using LiveChartsCore.Motion;
using LiveChartsCore.SkiaSharpView.Drawing;
using LiveChartsCore.SkiaSharpView.SKCharts;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SkiaSharp;

namespace CoreTests.ChartTests;

// A RotateTo advances the globe on every drawn frame. While a land is hovered, every measure shows the
// tooltip again at the land's new center and the tooltip moves there with its own 150 ms animation, so
// the canvas stays invalid during the rotation. The rotation used to be driven from the canvas'
// Validated event (a frame that left the whole canvas valid), and the globe advanced once every
// ~160 ms instead of once per frame.
[TestClass]
public class GeoMapRotationTests
{
    private const int FrameMs = 16;

    [TestMethod]
    public void AHoveredLandDoesNotSlowDownTheRotation()
    {
        try
        {
            var withoutHover = CountRotationSteps(hover: false);
            var withHover = CountRotationSteps(hover: true);

            Assert.IsTrue(withoutHover > 40, $"precondition: an 800 ms rotation at 60 fps moves on most frames ({withoutHover})");
            Assert.IsTrue(withHover >= withoutHover - 2,
                $"the globe moved on {withHover} frames with a hovered land, on {withoutHover} without one");
        }
        finally
        {
            CoreMotionCanvas.DebugElapsedMilliseconds = -1;
        }
    }

    // Runs a RotateTo(60, 0, 800) through a simulated 60 fps render loop and counts the frames on
    // which the globe moved (a land's projected position changed).
    private static int CountRotationSteps(bool hover)
    {
        var chart = new SKGeoMap
        {
            Width = 600,
            Height = 600,
            MapProjection = MapProjection.Orthographic,
            AutoUpdateEnabled = true // the in-memory map turns updates off, the rotation loop needs them
        };
        var core = chart.CoreChart;
        var rotation = (Animatable)typeof(GeoMapChart)
            .GetField("_rotation", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(core)!;
        var queued = typeof(GeoMapChart)
            .GetField("_isRotationMeasureQueued", BindingFlags.NonPublic | BindingFlags.Instance);
        bool IsRotationMeasureQueued() => queued is not null && System.Convert.ToBoolean(queued.GetValue(core));

        long time = 0;
        CoreMotionCanvas.DebugElapsedMilliseconds = time;
        core.IsLoaded = true;
        core._isFirstDraw = true;
        core.Measure();

        using var surface = SKSurface.Create(new SKImageInfo(600, 600));

        void Frame()
        {
            time += FrameMs;
            CoreMotionCanvas.DebugElapsedMilliseconds = time;
            chart.CoreCanvas.DrawFrame(new SkiaSharpDrawingContext(chart.CoreCanvas, surface.Canvas, SKColors.White));

            // A frame drawn while the rotation is in flight requests the next measure, which runs
            // on the thread pool; wait until it starts (it holds the canvas lock, so the next
            // frame waits for it to finish), or, for a frame that left the canvas valid, until
            // it invalidates the canvas.
            var sw = Stopwatch.StartNew();
            while (IsRotationMeasureQueued() && sw.ElapsedMilliseconds < 2000) Thread.Sleep(1);
            if (!chart.CoreCanvas.IsValid || rotation.IsValid) return;
            while (chart.CoreCanvas.IsValid && sw.ElapsedMilliseconds < 2000) Thread.Sleep(1);
        }

        if (hover)
        {
            // central Africa, in front at the start
            core.InvokePointerMove(core.Project(20, 10)!.Value);
            var unlocked = typeof(GeoMapChart)
                .GetMethod("TooltipThrottlerUnlocked", BindingFlags.NonPublic | BindingFlags.Instance)!;
            ((Task)unlocked.Invoke(core, null)!).Wait();
        }

        // let the tooltip settle
        for (var i = 0; i < 30; i++) Frame();

        core.RotateTo(60, 0, 800);
        var sw0 = Stopwatch.StartNew();
        while (chart.CoreCanvas.IsValid && sw0.ElapsedMilliseconds < 2000) Thread.Sleep(1);

        var positions = new List<LvcPoint?>();
        var end = time + 1000;
        while (time < end)
        {
            Frame();
            positions.Add(core.Project(20, 10));
        }

        var steps = 0;
        for (var i = 1; i < positions.Count; i++)
            if (!Equals(positions[i], positions[i - 1])) steps++;

        return steps;
    }
}
