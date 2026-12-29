using System.Reflection;
using LiveChartsCore;
using LiveChartsCore.DrawCommands.Drawing;
using LiveChartsCore.Kernel.Sketches;
using LiveChartsCore.Motion;
using LiveChartsCore.SkiaSharpView.Drawing;
using LiveChartsGeneratedCode;
using SkiaSharp;

namespace DrawCommandsTests;

// Both backends must draw the same. There are no saved images: the image of SkiaSharp is drawn in the test, so it runs on
// any machine. A new method in Charts is a new test.
[TestClass]
public class SamePixelsTests
{
    private const int Width = 600, Height = 400;
    private static readonly string s_folder = Path.Combine(AppContext.BaseDirectory, "DifferentImages");

    public static IEnumerable<object[]> Charts =>
        typeof(SamePixelsTests).Assembly.GetTypes()
            .Where(x => x.Namespace == "DrawCommandsTests.Commands" && x.IsPublic)
            .SelectMany(x => x.GetMethods(BindingFlags.Public | BindingFlags.Static).Select(y => new object[] { x.Name, y.Name }));

    [TestMethod]
    [DynamicData(nameof(Charts))]
    public void DrawsTheSameAsSkiaSharp(string type, string method)
    {
        // the animation of a paint starts when the chart is created
        CoreMotionCanvas.DebugElapsedMilliseconds = 0;

        var skia = (IChartView)Create(typeof(Skia.ColumnCharts).Assembly, "Skia", type, method);
        var commands = (SourceGenChart)Create(typeof(SamePixelsTests).Assembly, "Commands", type, method);

        ((dynamic)skia).Width = Width;
        ((dynamic)skia).Height = Height;
        commands.Resize(Width, Height);
        commands.Load();

        // the charts of SkiaSharp are images here, without this they start at the end of the animation
        foreach (var chart in new[] { skia, commands })
        {
            chart.AnimationsSpeed = TimeSpan.FromMilliseconds(1000);
            chart.EasingFunction = EasingFunctions.QuadraticOut;
            chart.CoreCanvas.DisableAnimations = false;

            if (type != nameof(Commands.Tooltips)) continue;
            chart.CoreChart._isPointerIn = true;
            chart.CoreChart._isToolTipOpen = true;
            chart.CoreChart._pointerPosition = new(Width / 2, Height / 2);
        }

        // each backend reads the SVG paths and rotates the shapes with its own code, the last decimals of a position are not
        // always the same, and that changes the smooth edge of some of the 240,000 pixels.
        var allowed = method is
            nameof(Commands.ShapesAndPaints.Shapes) or
            nameof(Commands.ShapesAndPaints.Svg) or
            nameof(Commands.ColumnCharts.TransformsAndErrors) ? 500 : 0;

        var color = skia.CoreChart.GetTheme().VirtualBackroundColor;
        var background = new SKColor(color.R, color.G, color.B, color.A);
        var writer = new CommandsWriter();
        using var painter = new SkiaPainter();
        SKColor[]? first = null, last = null;

        try
        {
            // the first frame, in the middle of the animation, and when it ends
            foreach (var time in (long[])[0, 150, 400, 2000])
            {
                CoreMotionCanvas.DebugElapsedMilliseconds = time;

                if (time == 0)
                {
                    Measure(skia.CoreChart);
                    Measure(commands.CoreChart);
                }

                var expected = Draw(canvas => skia.CoreCanvas.DrawFrame(
                    new SkiaSharpDrawingContext(skia.CoreCanvas, canvas, background)));

                Assert.IsTrue(commands.DrawFrame(writer), $"there is a frame at {time} ms");
                var actual = Draw(canvas => painter.Paint(canvas, writer.Frame));

                var different = expected.Zip(actual).Count(x => x.First != x.Second);
                if (different > allowed) Save($"{type}.{method}.{time}", expected, actual);
                Assert.IsLessThanOrEqualTo(allowed, different, $"pixels that are not the same at {time} ms, see the images in {s_folder}");

                first ??= actual;
                last = actual;
            }

            Assert.IsGreaterThan(1, last!.Distinct().Count(), "the chart is not empty");
            Assert.IsFalse(first!.SequenceEqual(last!), "the chart moved");

            // nothing moves now, so there is nothing to draw
            Assert.IsFalse(commands.DrawFrame(writer));
        }
        finally
        {
            CoreMotionCanvas.DebugElapsedMilliseconds = -1;
        }
    }

    private static object Create(Assembly assembly, string backend, string type, string method) =>
        assembly.GetType($"DrawCommandsTests.{backend}.{type}")!.GetMethod(method)!.Invoke(null, null)!;

    private static void Measure(Chart chart)
    {
        chart.IsLoaded = true;
        chart._isFirstDraw = true;
        chart.Measure();
    }

    private static SKColor[] Draw(Action<SKCanvas> draw)
    {
        using var bitmap = new SKBitmap(Width, Height);
        using (var canvas = new SKCanvas(bitmap)) draw(canvas);
        return bitmap.Pixels;
    }

    private static void Save(string name, SKColor[] expected, SKColor[] actual)
    {
        _ = Directory.CreateDirectory(s_folder);

        foreach (var (backend, pixels) in new[] { ("Skia", expected), ("Commands", actual) })
        {
            using var bitmap = new SKBitmap(Width, Height) { Pixels = pixels };
            using var stream = File.Create(Path.Combine(s_folder, $"{name}.{backend}.png"));
            _ = bitmap.Encode(stream, SKEncodedImageFormat.Png, 100);
        }
    }
}
