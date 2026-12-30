using LiveChartsCore;
using LiveChartsCore.Drawing;
using LiveChartsCore.DrawCommands.Drawing;
using LiveChartsCore.Geo;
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
    public void APathIsDefinedOnceUntilItChanges()
    {
        var writer = new CommandsWriter();
        var path = CommandsPath.Parse("M0 0L10 0")!;
        writer.Begin(100, 100);

        writer.DrawPath(path);
        var one = writer.Count;
        writer.DrawPath(path);
        var two = writer.Count;
        path.LineTo(10, 10);
        writer.DrawPath(path, 2, 3, 4, 5);

        const float define = (float)DrawCommand.Path, draw = (float)DrawCommand.DrawPath;
        CollectionAssert.AreEqual(new float[] { define, 0, 6, 1, 0, 0, 2, 10, 0, draw, 0, 1, 1, 0, 0 }, writer.Frame[4..one].ToArray());
        CollectionAssert.AreEqual(new float[] { draw, 0, 1, 1, 0, 0 }, writer.Frame[one..two].ToArray());
        CollectionAssert.AreEqual(
            new float[] { define, 1, 9, 1, 0, 0, 2, 10, 0, 2, 10, 10, draw, 1, 2, 3, 4, 5 }, writer.Frame[two..].ToArray());
    }

    [TestMethod]
    public void AllTheLinesOfATextStartAtTheSamePlace()
    {
        var writer = new CommandsWriter();
        writer.Begin(100, 100);
        new LabelGeometry { Text = "ab\r\ncd", X = 10, Y = 5, TextSize = 20, Paint = new SolidColorPaint(new(0, 0, 0)) }
            .Draw(new CommandsDrawingContext(writer, new(255, 255, 255)));

        // Text: font, x, y, direction, count, and 2 characters with their widths
        var texts = writer.Frame[^20..].ToArray().Chunk(10).ToArray();

        foreach (var (text, first, second) in new[] { (texts[0], 'a', 'b'), (texts[1], 'c', 'd') })
        {
            Assert.AreEqual((float)DrawCommand.Text, text[0]);
            CollectionAssert.AreEqual(new float[] { 0, 2, first, second }, new[] { text[4], text[5], text[6], text[8] });
            Assert.IsTrue(text[7] > 0 && text[9] > 0, "the characters have a width");
        }

        Assert.AreEqual(texts[0][2], texts[1][2]);
        Assert.IsGreaterThan(texts[0][3], texts[1][3]);
    }

    [TestMethod]
    public void TheSameTextWithOtherPaddingHasOtherSize()
    {
        static LvcSize Measure(Padding padding) =>
            new LabelGeometry { Text = "same", TextSize = 20, Padding = padding, Paint = new SolidColorPaint(new(0, 0, 0)) }.Measure();

        var size = Measure(new(1, 2, 3, 4));
        var larger = Measure(new(1, 2, 30, 40));

        Assert.AreEqual(27, larger.Width - size.Width, 0.01);
        Assert.AreEqual(36, larger.Height - size.Height, 0.01);
    }

    [TestMethod]
    public void APathKnowsThePointsInside()
    {
        var circle = new CommandsPath();
        circle.Circle(50, 40, 20);

        // the square around the circle has corners, the circle does not
        Assert.IsTrue(circle.Contains(50, 40) && circle.Contains(69, 40) && circle.Contains(50, 21) && circle.Contains(63, 53));
        Assert.IsFalse(circle.Contains(71, 40) || circle.Contains(50, 19) || circle.Contains(66, 56) || circle.Contains(34, 24));

        var (left, top, right, bottom) = circle.Bounds;
        Assert.AreEqual(30, left, 0.02);
        Assert.AreEqual(20, top, 0.02);
        Assert.AreEqual(70, right, 0.02);
        Assert.AreEqual(60, bottom, 0.02);

        // the direction of a shape does not matter
        Assert.IsTrue(CommandsPath.Parse("M0 0V30H30V0Z")!.Contains(5, 15));

        // a hole, it is written in the other direction
        var ring = CommandsPath.Parse("M0 0H30V30H0ZM10 10V20H20V10Z")!;
        Assert.IsTrue(ring.Contains(5, 15));
        Assert.IsFalse(ring.Contains(15, 15));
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

        Assert.IsTrue(chart.Wheel(300, 200, -1));

        var axis = chart.XAxes.First();
        Assert.IsNotNull(axis.MinLimit);
        Assert.IsNotNull(axis.MaxLimit);
        Assert.IsLessThan(5, axis.MaxLimit.Value - axis.MinLimit.Value);
    }

    [TestMethod]
    public void TheWheelIsForTheContainerWhenTheZoomIsOff()
    {
        var chart = GetChart();
        foreach (var mode in new[] { ZoomAndPanMode.None, ZoomAndPanMode.PanX, ZoomAndPanMode.PanX | ZoomAndPanMode.PanY })
        {
            chart.ZoomMode = mode;
            Assert.IsFalse(chart.Wheel(300, 200, -1), $"{mode}");
        }

        Assert.IsNull(chart.XAxes.First().MinLimit);
        Assert.IsFalse(new PieChart().Wheel(300, 200, -1));
        Assert.IsFalse(new PolarChart().Wheel(300, 200, -1));

        var map = new GeoMap();
        Assert.IsFalse(map.Wheel(300, 200, -1));
        map.InteractionMode = MapInteractionMode.Pan;
        Assert.IsFalse(map.Wheel(300, 200, -1));
        map.InteractionMode = MapInteractionMode.Zoom;
        Assert.IsTrue(map.Wheel(300, 200, -1));
    }

    [TestMethod]
    public void TheFingersAreForTheContainerWhenTheZoomAndThePanAreOff()
    {
        var chart = new CartesianChart();
        Assert.IsFalse(chart.UsesTouch);
        foreach (var mode in new[] { ZoomAndPanMode.PanX, ZoomAndPanMode.PanY, ZoomAndPanMode.ZoomX, ZoomAndPanMode.ZoomY })
        {
            chart.ZoomMode = mode;
            Assert.IsTrue(chart.UsesTouch, $"{mode}");
        }

        Assert.IsFalse(new PieChart().UsesTouch);

        var map = new GeoMap();
        Assert.IsFalse(map.UsesTouch);
        map.InteractionMode = MapInteractionMode.Pan;
        Assert.IsTrue(map.UsesTouch);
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
