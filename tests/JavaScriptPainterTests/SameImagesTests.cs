using System.Numerics;
using System.Reflection;
using System.Runtime.InteropServices;
using LiveChartsCore;
using LiveChartsCore.Cli;
using LiveChartsCore.DrawCommands;
using LiveChartsCore.DrawCommands.Drawing;
using LiveChartsCore.Geo;
using LiveChartsCore.Kernel.Sketches;
using LiveChartsCore.Measure;
using LiveChartsCore.Motion;
using LiveChartsGeneratedCode;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SkiaSharp;

namespace JavaScriptPainterTests;

// There are no saved images: SkiaSharp and the browser paint the same frames in the test, so it runs on any machine.
[TestClass]
public class SameImagesTests
{
    private const int Width = 600, Height = 400, PixelRatio = 2;
    private static readonly string s_folder = Path.Combine(AppContext.BaseDirectory, "DifferentImages");
    private static readonly SkiaTexts s_texts = new();
    private static readonly Dictionary<string, float[]> s_frames = [];
    private static Browser.Result s_result = null!;

    // SkiaSharp uses one font for all the label, and it can have no latin letters. A browser finds a font for each letter.
    private const string OtherFont = "Texts.RightToLeft";

    public static IEnumerable<object[]> Charts =>
        typeof(SameImagesTests).Assembly.GetTypes()
            .Where(x => x.Namespace == "DrawCommandsTests.Commands" && x.IsPublic)
            .SelectMany(x => x.GetMethods(BindingFlags.Public | BindingFlags.Static))
            .Select(x => new object[] { $"{x.DeclaringType!.Name}.{x.Name}" });

    [ClassInitialize]
    public static async Task Paint(TestContext context)
    {
        // the charts are drawn here when they are needed, never by a timer
        LiveCharts.Configure(config => config.WithUpdateThrottlingTimeout(TimeSpan.FromDays(1)));
        LiveChartsDrawCommands.Configure(config => config.UseDefaults(s_texts));

        foreach (var chart in Charts) s_frames[(string)chart[0]] = GetFrame((string)chart[0]);

        s_result = await Browser.Paint(
            s_frames.ToDictionary(x => x.Key, x => MemoryMarshal.AsBytes(x.Value.AsSpan()).ToArray()),
            s_texts.DefaultFamily);
    }

    [TestMethod]
    [DynamicData(nameof(Charts))]
    public void TheBrowserPaintsTheSameAsSkiaSharp(string chart)
    {
        using var expected = new SKBitmap(Width * PixelRatio, Height * PixelRatio);
        using (var canvas = new SKCanvas(expected))
        {
            canvas.Scale(PixelRatio);
            using var painter = new SkiaPainter(s_texts);
            painter.Paint(canvas, s_frames[chart]);
        }

        using var actual = SKBitmap.Decode(s_result.Images[chart]);

        // each one draws the smooth edges and the letters in its way, so this compares the color of small areas: the worst area
        // finds a shape that is not in its place, and the average finds something small that is wrong in all the image.
        var (worst, average) = GetDifference(expected, actual);
        var isSame = average < 1.5 && (worst < 32 || chart == OtherFont);
        if (!isSame)
        {
            Save(chart, "Skia", expected);
            Save(chart, "Browser", actual);
        }

        Assert.IsTrue(isSame, $"worst area {worst:N1}, average {average:N1}, see the images in {s_folder}");
    }

    [TestMethod]
    [DataRow(400, 0)]
    [DataRow(700, 0)]
    [DataRow(400, 1)]
    public void TheBrowserMeasuresTheSameAsSkiaSharp(int weight, int slant)
    {
        var family = s_texts.DefaultFamily;
        var expected = s_texts.GetMetrics(family, weight, slant);
        var width = s_texts.GetAdvances(family, weight, slant, Browser.Text).Sum();

        var actual = s_result.Texts[$"{weight}-{slant}"];

        Assert.HasCount(Browser.Text.EnumerateRunes().Count(), actual.Advances);
        AssertIsClose(width, actual.Advances.Sum(), "width");
        AssertIsClose(expected.Ascent, actual.Metrics[0], "ascent");
        AssertIsClose(expected.Descent, actual.Metrics[1], "descent");
        AssertIsClose(expected.CapHeight, actual.Metrics[3], "height of the capital letters");
    }

    private static void AssertIsClose(double expected, double actual, string name) =>
        Assert.IsLessThan(expected * 0.03, Math.Abs(expected - actual), $"{name}, {expected} in SkiaSharp and {actual} in the browser");

    private static float[] GetFrame(string chart)
    {
        try
        {
            CoreMotionCanvas.DebugElapsedMilliseconds = 0;

            var names = chart.Split('.');
            var view = (SourceGenDrawnView)typeof(SameImagesTests).Assembly
                .GetType($"DrawCommandsTests.Commands.{names[0]}")!.GetMethod(names[1])!.Invoke(null, null)!;
            view.Resize(Width, Height);
            view.Load();

            var core = ((IChartView)view).CoreChart;
            if (names[0] == "Tooltips")
            {
                core._isPointerIn = true;
                core._isToolTipOpen = true;
                core._pointerPosition = new(Width / 2, Height / 2);
            }

            // a map also measures by itself when it rotates, in other thread
            lock (core.Canvas.Sync)
            {
                core.IsLoaded = true;
                core._isFirstDraw = true;
                core.Measure();
            }

            if (chart == "Maps.Tooltip")
            {
                var map = (IGeoMapView)view;
                var (land, values, center) = map.CoreChart.FindLandAt(new(150, 200))!.Value;
                map.Tooltip!.Show(new GeoTooltipPoint { Land = land, Values = values, LandCenter = center }, map.CoreChart);
            }

            var writer = new CommandsWriter();
            _ = view.DrawFrame(writer);

            // the end of the animations, a chart that does not move keeps its first frame
            CoreMotionCanvas.DebugElapsedMilliseconds = 100_000;
            _ = view.DrawFrame(writer);

            return writer.Frame.ToArray();
        }
        finally
        {
            CoreMotionCanvas.DebugElapsedMilliseconds = -1;
        }
    }

    private static (double Worst, double Average) GetDifference(SKBitmap expected, SKBitmap actual)
    {
        const int size = 8;
        var (a, b, width) = (expected.Pixels, actual.Pixels, expected.Width);
        var differences = new List<double>();

        for (var y = 0; y < expected.Height; y += size)
            for (var x = 0; x < width; x += size)
            {
                Vector4 sum = default;
                for (var i = 0; i < size * size; i++)
                {
                    var index = (y + i / size) * width + x + i % size;
                    sum += GetColor(a[index]) - GetColor(b[index]);
                }

                sum = Vector4.Abs(sum) / (size * size);
                differences.Add(Math.Max(Math.Max(sum.X, sum.Y), Math.Max(sum.Z, sum.W)));
            }

        return (differences.Max(), differences.Average());
    }

    // the color of a transparent pixel is not visible
    private static Vector4 GetColor(SKColor color) =>
        new(new Vector3(color.Red, color.Green, color.Blue) * color.Alpha / 255f, color.Alpha);

    private static void Save(string chart, string painter, SKBitmap image)
    {
        _ = Directory.CreateDirectory(s_folder);
        using var file = File.Create(Path.Combine(s_folder, $"{chart}.{painter}.png"));
        _ = image.Encode(file, SKEncodedImageFormat.Png, 100);
    }
}
