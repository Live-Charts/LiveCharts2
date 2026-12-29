using LiveChartsCore;
using LiveChartsCore.DrawCommands;
using LiveChartsCore.DrawCommands.Drawing;
using LiveChartsCore.Kernel.Sketches;
using LiveChartsCore.Motion;
using LiveChartsGeneratedCode;

namespace JsonTests;

/// <summary>The drawing commands of a chart, in the important moments of its life.</summary>
public static class Frames
{
    /// <summary>
    /// The first frame, one in the middle of the animation, the last one, the same three after the change when there is one,
    /// and one with the tooltip.
    /// </summary>
    public static float[][] Get(Func<SourceGenDrawnView> create, Action? change = null)
    {
        CoreMotionCanvas.DebugElapsedMilliseconds = 0;

        var view = create();
        var writer = new CommandsWriter();
        var frames = new List<float[]>();
        var core = ((IChartView)view).CoreChart;

        // only this method measures
        ((IChartView)view).AutoUpdateEnabled = false;
        view.Resize(600, 400);
        view.Load();
        core.IsLoaded = true;
        core._isFirstDraw = true;
        core.Measure();

        foreach (var time in (long[])[0, 150, 2000]) Draw(time);

        if (change is not null)
        {
            change();
            core.Measure();
            foreach (var time in (long[])[2000, 2150, 4000]) Draw(time);
        }

        if (core is not GeoMapChart)
        {
            core._isPointerIn = true;
            core._isToolTipOpen = true;
            core._pointerPosition = new(200, 200);
            core._isFirstDraw = change is null;
            core.Measure();
            Draw(6000);
        }

        return [.. frames];

        void Draw(long time)
        {
            CoreMotionCanvas.DebugElapsedMilliseconds = time;
            view.CoreCanvas.Invalidate();
            _ = view.DrawFrame(writer);
            frames.Add(writer.Frame.ToArray());
        }
    }
}
