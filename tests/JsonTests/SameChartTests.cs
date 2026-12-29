using LiveChartsCore;
using LiveChartsCore.DrawCommands;
using LiveChartsCore.DrawCommands.Drawing;
using LiveChartsCore.Json;
using LiveChartsCore.Kernel.Sketches;
using LiveChartsCore.Motion;
using LiveChartsGeneratedCode;

namespace JsonTests;

/// <summary>
/// A chart is written in C# and in a JSON, see <see cref="Charts"/>, both must write the same drawing commands.
/// </summary>
[TestClass]
public class SameChartTests
{
    public static IEnumerable<object[]> Names => Charts.All.Keys.Select(x => new object[] { x });

    [TestMethod]
    [DynamicData(nameof(Names))]
    public void TheJsonDrawsTheSameAsCSharp(string name)
    {
        var (create, json) = Charts.All[name];

        try
        {
            var expected = GetFrames(create);
            var actual = GetFrames(() => JsonChart.Load(json).View);

            for (var i = 0; i < expected.Length; i++)
                CollectionAssert.AreEqual(expected[i], actual[i], $"frame {i}");

            // a chart that draws nothing only has the size of the frame, its colors and its fonts
            Assert.IsGreaterThan(70, expected[^1].Length, "the chart is not empty");
        }
        finally
        {
            CoreMotionCanvas.DebugElapsedMilliseconds = -1;
        }
    }

    /// <summary>The first frame, one in the middle of the animation, the last one, and one with the tooltip.</summary>
    private static float[][] GetFrames(Func<SourceGenDrawnView> create)
    {
        CoreMotionCanvas.DebugElapsedMilliseconds = 0;

        var view = create();
        var writer = new CommandsWriter();
        var frames = new List<float[]>();

        view.Resize(600, 400);
        view.Load();
        var core = ((IChartView)view).CoreChart;
        Measure();

        foreach (var time in (long[])[0, 150, 2000]) Draw(time);

        if (core is not GeoMapChart)
        {
            core._isPointerIn = true;
            core._isToolTipOpen = true;
            core._pointerPosition = new(200, 200);
            Measure();
            Draw(4000);
        }

        return [.. frames];

        void Measure()
        {
            core.IsLoaded = true;
            core._isFirstDraw = true;
            core.Measure();
        }

        void Draw(long time)
        {
            CoreMotionCanvas.DebugElapsedMilliseconds = time;
            view.CoreCanvas.Invalidate();
            _ = view.DrawFrame(writer);
            frames.Add(writer.Frame.ToArray());
        }
    }
}
