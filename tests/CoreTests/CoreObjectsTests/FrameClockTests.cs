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

    private class TimeRecordingGeometry : RectangleGeometry
    {
        public List<long> Times { get; } = [];

        public override void Draw(SkiaSharpDrawingContext context)
        {
            Times.Add(CoreMotionCanvas.ElapsedMilliseconds);
            Thread.Sleep(25);
            Times.Add(CoreMotionCanvas.ElapsedMilliseconds);
            base.Draw(context);
        }
    }
}
