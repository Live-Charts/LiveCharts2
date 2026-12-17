using System.Collections.Generic;
using System.Linq;
using System.Threading;
using LiveChartsCore.Motion;
using LiveChartsCore.SkiaSharpView.Drawing;
using LiveChartsCore.SkiaSharpView.Drawing.Geometries;
using LiveChartsCore.SkiaSharpView.Painting;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SkiaSharp;

namespace CoreTests.CoreObjectsTests;

[TestClass]
public class FrameClockTests
{
    // Animated properties read the time on every get; while a frame is drawn they must all see
    // the time when the frame started (the clock is read once per frame, not once per property
    // read), and outside a frame the clock keeps running.
    [TestMethod]
    public void EveryReadInAFrameSeesTheFrameStartTime()
    {
        var canvas = new CoreMotionCanvas();
        using var surface = SKSurface.Create(new SKImageInfo(50, 50));
        var a = new TimeRecordingGeometry { Width = 10, Height = 10, Fill = new SolidColorPaint(SKColors.Red) };
        var b = new TimeRecordingGeometry { Width = 10, Height = 10, Fill = new SolidColorPaint(SKColors.Blue) };
        _ = canvas.AddGeometry(a, b);

        try
        {
            CoreMotionCanvas.DebugElapsedMilliseconds = -1;

            var beforeFrame = CoreMotionCanvas.ElapsedMilliseconds;
            canvas.DrawFrame(new SkiaSharpDrawingContext(canvas, surface.Canvas, SKColor.Empty));
            var afterFrame = CoreMotionCanvas.ElapsedMilliseconds;

            var times = a.Times.Concat(b.Times).ToArray();
            Assert.AreEqual(4, times.Length);
            Assert.IsTrue(times.All(t => t == times[0]),
                $"the reads of one frame saw different times: {string.Join(", ", times)}");
            Assert.IsTrue(times[0] >= beforeFrame);
            Assert.IsTrue(afterFrame >= times[0] + 40, "outside a frame the clock must keep running");
        }
        finally
        {
            CoreMotionCanvas.DebugElapsedMilliseconds = -1;
        }
    }

    // A frame drawn while another frame is drawn on the same thread (a geometry that draws a
    // chart) has its own frame time, and the outer frame gets its time back when it ends.
    [TestMethod]
    public void ANestedFrameRestoresTheOuterFrameTime()
    {
        var inner = new CoreMotionCanvas();
        var innerGeometry = new TimeRecordingGeometry { Width = 10, Height = 10, Fill = new SolidColorPaint(SKColors.Blue) };
        _ = inner.AddGeometry(innerGeometry);

        var outer = new CoreMotionCanvas();
        using var surface = SKSurface.Create(new SKImageInfo(50, 50));
        var outerGeometry = new NestedFrameGeometry(inner, surface)
        {
            Width = 10, Height = 10, Fill = new SolidColorPaint(SKColors.Red)
        };
        _ = outer.AddGeometry(outerGeometry);

        CoreMotionCanvas.DebugElapsedMilliseconds = -1;
        outer.DrawFrame(new SkiaSharpDrawingContext(outer, surface.Canvas, SKColor.Empty));

        Assert.AreEqual(outerGeometry.Before, outerGeometry.After,
            "the outer frame did not get its time back after the nested frame");
        Assert.IsTrue(innerGeometry.Times[0] > outerGeometry.Before,
            "the nested frame did not read the clock when it started");
    }

    // Canvases drawn at the same time on different threads keep one time per frame each:
    // a frame that starts on another thread does not change the time of this one.
    [TestMethod]
    public void FramesOnDifferentThreadsHaveTheirOwnTime()
    {
        var first = new TimeRecordingGeometry { Width = 10, Height = 10, Fill = new SolidColorPaint(SKColors.Red), SleepMs = 80 };
        // the frames overlap: the second starts 30 ms into the first and ends after it
        var second = new TimeRecordingGeometry { Width = 10, Height = 10, Fill = new SolidColorPaint(SKColors.Blue), SleepMs = 100 };
        CoreMotionCanvas.DebugElapsedMilliseconds = -1;

        static Thread DrawOn(TimeRecordingGeometry geometry)
        {
            var thread = new Thread(() =>
            {
                var canvas = new CoreMotionCanvas();
                _ = canvas.AddGeometry(geometry);
                using var surface = SKSurface.Create(new SKImageInfo(50, 50));
                canvas.DrawFrame(new SkiaSharpDrawingContext(canvas, surface.Canvas, SKColor.Empty));
            });
            thread.Start();
            return thread;
        }

        var t1 = DrawOn(first);
        Assert.IsTrue(first.Started.Wait(5000), "the first frame did not start");
        Thread.Sleep(30);
        var t2 = DrawOn(second);
        t1.Join();
        t2.Join();

        Assert.AreEqual(first.Times[0], first.Times[1],
            "a frame on another thread changed the time of this frame");
        Assert.AreEqual(second.Times[0], second.Times[1]);
        Assert.IsTrue(second.Times[0] > first.Times[0],
            "the second frame did not read the clock when it started");
    }

    private class NestedFrameGeometry(CoreMotionCanvas inner, SKSurface surface) : RectangleGeometry
    {
        public long Before { get; private set; }
        public long After { get; private set; }

        public override void Draw(SkiaSharpDrawingContext context)
        {
            Before = CoreMotionCanvas.ElapsedMilliseconds;
            Thread.Sleep(25);
            inner.DrawFrame(new SkiaSharpDrawingContext(inner, surface.Canvas, SKColor.Empty));
            After = CoreMotionCanvas.ElapsedMilliseconds;
            base.Draw(context);
        }
    }

    private class TimeRecordingGeometry : RectangleGeometry
    {
        public List<long> Times { get; } = [];
        public int SleepMs { get; set; } = 25;
        public ManualResetEventSlim Started { get; } = new();

        public override void Draw(SkiaSharpDrawingContext context)
        {
            Times.Add(CoreMotionCanvas.ElapsedMilliseconds);
            Started.Set();
            Thread.Sleep(SleepMs);
            Times.Add(CoreMotionCanvas.ElapsedMilliseconds);
            base.Draw(context);
        }
    }
}
