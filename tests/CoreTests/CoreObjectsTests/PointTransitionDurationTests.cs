using System;
using LiveChartsCore.Drawing;
using LiveChartsCore.Motion;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Drawing.Geometries;
using LiveChartsCore.SkiaSharpView.SKCharts;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CoreTests.CoreObjectsTests;

[TestClass]
public class PointTransitionDurationTests
{
    // The series moves the visual and then raises PointMeasured; an animation set there must be used in the
    // transition that is starting, its easing and also its duration (Bars/DelayedAnimation asks for 3 seconds).
    [TestMethod]
    public void TheFirstTransitionLastsWhatPointMeasuredSays()
    {
        RoundedRectangleGeometry visual = null;
        var series = new ColumnSeries<int> { Values = [10] };
        series.PointMeasured += point =>
        {
            visual = point.Visual;
            visual.SetTransition(new Animation(t => t, TimeSpan.FromSeconds(3)));
        };
        var chart = new SKCartesianChart
        {
            Width = 500,
            Height = 500,
            AnimationsSpeed = TimeSpan.FromMilliseconds(800),
            EasingFunction = t => t,
            Series = [series]
        };

        try
        {
            CoreMotionCanvas.DebugElapsedMilliseconds = 1000;
            chart.CoreChart.IsLoaded = true;
            chart.CoreChart.Measure();

            // reading a value completes its transition once the time is over, so the times go in order
            CoreMotionCanvas.DebugElapsedMilliseconds = 2500;
            var half = visual.Height;
            CoreMotionCanvas.DebugElapsedMilliseconds = 4001;
            var end = visual.Height;

            Assert.IsTrue(end > 0);
            Assert.AreEqual(end / 2, half, 0.01);
        }
        finally
        {
            CoreMotionCanvas.DebugElapsedMilliseconds = -1;
        }
    }

    [TestMethod]
    public void ARunningTransitionTakesTheDurationOfTheNewAnimation()
    {
        var geometry = new RectangleGeometry();

        try
        {
            CoreMotionCanvas.DebugElapsedMilliseconds = 1000;
            geometry.SetTransition(new Animation(t => t, TimeSpan.FromMilliseconds(800)));
            geometry.X = 100;
            geometry.SetTransition(new Animation(t => t, TimeSpan.FromSeconds(2)));

            CoreMotionCanvas.DebugElapsedMilliseconds = 2000;
            Assert.AreEqual(50, geometry.X, 0.01);
            CoreMotionCanvas.DebugElapsedMilliseconds = 3001;
            Assert.AreEqual(100, geometry.X);
        }
        finally
        {
            CoreMotionCanvas.DebugElapsedMilliseconds = -1;
        }
    }

    [TestMethod]
    public void ACompletedTransitionDoesNotRunAgain()
    {
        var geometry = new RectangleGeometry();

        try
        {
            CoreMotionCanvas.DebugElapsedMilliseconds = 1000;
            geometry.SetTransition(new Animation(t => t, TimeSpan.FromMilliseconds(800)));
            geometry.X = 100;
            geometry.CompleteTransition();
            geometry.SetTransition(new Animation(t => t, TimeSpan.FromSeconds(2)));

            CoreMotionCanvas.DebugElapsedMilliseconds = 1500;
            Assert.AreEqual(100, geometry.X);
        }
        finally
        {
            CoreMotionCanvas.DebugElapsedMilliseconds = -1;
        }
    }
}
