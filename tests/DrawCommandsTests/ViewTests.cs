using LiveChartsCore;
using LiveChartsCore.DrawCommands.Drawing;
using LiveChartsCore.Kernel;
using LiveChartsCore.Kernel.Sketches;
using LiveChartsCore.Measure;
using LiveChartsCore.SkiaSharpView.SKCharts;

namespace DrawCommandsTests;

// What the control of a platform uses: the size, the pointer and the frames.
[TestClass]
public class ViewTests
{
    private static CartesianChart GetChart()
    {
        var chart = Commands.ColumnCharts.Basic();
        chart.CoreCanvas.DisableAnimations = true;
        chart.Resize(600, 400);
        chart.CoreChart.IsLoaded = true;
        chart.CoreChart._isFirstDraw = true;
        chart.CoreChart.Measure();
        return chart;
    }

    [TestMethod]
    public void AFrameIsWrittenOnlyWhenSomethingChanged()
    {
        var chart = GetChart();
        var writer = new CommandsWriter();

        Assert.IsTrue(chart.DrawFrame(writer));
        var first = writer.Frame.ToArray();
        while (chart.DrawFrame(writer)) { }

        Assert.AreEqual((float)DrawCommand.Begin, first[0]);
        CollectionAssert.AreEqual(new float[] { CommandsWriter.Version, 600, 400 }, first[1..4]);
        Assert.IsFalse(chart.DrawFrame(writer));

        chart.CoreCanvas.Invalidate();
        Assert.IsTrue(chart.DrawFrame(writer));
    }

    [TestMethod]
    public void AFrameDoesNotDependOnTheLastOne()
    {
        // the last paint of a frame is the first one of the next frame, it must be written again
        var writer = new CommandsWriter();
        var red = new DrawStyle(false, new(255, 0, 0), 1, StrokeCap.Butt, StrokeJoin.Miter, 0, true);

        float[] GetFrame()
        {
            writer.Begin(100, 100);
            writer.UsePaint(red);
            writer.Rectangle(0, 0, 10, 10);
            return writer.Frame.ToArray();
        }

        CollectionAssert.AreEqual(GetFrame(), GetFrame());
    }

    [TestMethod]
    public void ThePointerFindsThePoints()
    {
        var chart = GetChart();
        var executed = 0;
        chart.PointerPressedCommand = new Command(() => executed++);
        ChartPoint[] found = [];
        chart.DataPointerDown += (_, points) => found = [.. points];

        // the first column is the point (0, 2)
        chart.PointerDown(35, 200);

        Assert.AreEqual(1, executed);
        Assert.IsTrue(found.Any(x => x.Index == 0 && x.Coordinate.PrimaryValue == 2));
    }

    [TestMethod]
    public void TheWheelZooms()
    {
        var chart = GetChart();
        chart.ZoomMode = ZoomAndPanMode.X;

        chart.Wheel(300, 200, -1);

        var axis = chart.XAxes.First();
        Assert.IsNotNull(axis.MinLimit);
        Assert.IsNotNull(axis.MaxLimit);
        Assert.IsLessThan(5, axis.MaxLimit.Value - axis.MinLimit.Value);
    }

    [TestMethod]
    public void TwoBackendsLiveInTheSameApp()
    {
        IChartView commands = new CartesianChart(), skia = new SKCartesianChart();

        Assert.IsInstanceOfType<DrawCommandsProvider>(commands.CoreChart.Provider);
        Assert.IsInstanceOfType<LiveChartsCore.SkiaSharpView.SkiaSharpProvider>(skia.CoreChart.Provider);
    }

    private sealed class Command(Action action) : System.Windows.Input.ICommand
    {
        public event EventHandler? CanExecuteChanged { add { } remove { } }

        public bool CanExecute(object? parameter) => true;

        public void Execute(object? parameter) => action();
    }
}
