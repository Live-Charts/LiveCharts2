using System.Diagnostics;
using System.Text;
using LiveChartsCore.DrawCommands.Drawing;
using LiveChartsCore.Json;
using LiveChartsCore.Motion;
using SkiaSharp;

namespace JsonTests;

/// <summary>The command line tool, these tests run the real program.</summary>
[TestClass]
public class CliTests
{
    // a red column that fills the chart, and a blue background
    private const string Red =
        """
        {
            "background": "#0000ff", "drawMargin": 0,
            "series": [{ "type": "column", "values": [1], "fill": "#ff0000", "maxBarWidth": 10000, "padding": 0, "rx": 0, "ry": 0 }],
            "xAxes": [{ "isVisible": false }], "yAxes": [{ "isVisible": false, "minLimit": 0, "maxLimit": 2 }]
        }
        """;

    private string _folder = string.Empty;

    [TestInitialize]
    public void Initialize() => _folder = Directory.CreateTempSubdirectory("livecharts").FullName;

    [TestCleanup]
    public void Cleanup() => Directory.Delete(_folder, recursive: true);

    [TestMethod]
    public void AFile()
    {
        var (code, output, error) = Run("render", Write("chart.json", Red));

        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(0, code);
        Assert.AreEqual(Path.Combine(_folder, "chart.png"), Encoding.UTF8.GetString(output).Trim());

        using var image = Open("chart.png");
        Assert.AreEqual((800, 600), (image.Width, image.Height));

        // the column is not growing, it is at its end
        Assert.AreEqual(new SKColor(0, 0, 255), image.GetPixel(400, 290));
        Assert.AreEqual(new SKColor(255, 0, 0), image.GetPixel(400, 310));
    }

    [TestMethod]
    public void TheOptions()
    {
        var path = Path.Combine(_folder, "a.png");
        var (code, _, error) = Run("render", Write("chart.json", Red), "-o", path, "--size", "300x200", "--scale", "1.5");

        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(0, code);

        using var image = Open("a.png");
        Assert.AreEqual((450, 300), (image.Width, image.Height));
        Assert.AreEqual(new SKColor(0, 0, 255), image.GetPixel(225, 140));
        Assert.AreEqual(new SKColor(255, 0, 0), image.GetPixel(225, 160));
        Assert.AreEqual(new SKColor(255, 0, 0), image.GetPixel(440, 290));
    }

    [TestMethod]
    public void TheStandardInputAndOutput()
    {
        // the text needs UTF-8
        var (code, output, error) = Run(["render", "-", "-o", "-"], """{ "title": { "type": "label", "text": "ñandú" }, "series": [] }""");

        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(0, code);

        using var image = SKBitmap.Decode(output);
        Assert.AreEqual(800, image.Width);
    }

    /// <summary>A chart with a mistake does not stop the other ones.</summary>
    [TestMethod]
    public void ManyFiles()
    {
        var images = Path.Combine(_folder, "images");
        var (code, output, error) = Run(
            "render", Write("a.json", Red), Write("b.json", """{ "series": [{ "type": "bar" }] }"""), Path.Combine(_folder, "missing.json"),
            Write("c.json", Red), "--output", images);

        Assert.AreEqual(1, code);
        Assert.Contains("b.json: series[0]: there is no \"bar\" type", error);
        Assert.Contains("missing.json", error);
        Assert.HasCount(2, Encoding.UTF8.GetString(output).Trim().Split('\n'));
        Assert.AreEqual("a.png c.png", string.Join(' ', Directory.GetFiles(images).Select(Path.GetFileName).Order()));

        // without a folder, each one is next to its file
        Assert.AreEqual(0, Run("render", Path.Combine(_folder, "a.json"), Path.Combine(_folder, "c.json")).Code);
        Assert.IsTrue(File.Exists(Path.Combine(_folder, "a.png")) && File.Exists(Path.Combine(_folder, "c.png")));
    }

    /// <summary>The default font is inside the tool, so the texts are the same in every machine.</summary>
    [TestMethod]
    public void TheFonts()
    {
        const string text = """{ "title": { "type": "label", "text": "Sales", "textSize": 60, "paint": { "type": "solid", "color": "#f00", "fontFamily": "FAMILY", "fontWeight": "WEIGHT" } }, "series": [] }""";

        var width = GetWidth("Open Sans", "normal");
        Assert.IsTrue(width is > 130 and < 145, $"it is {width}");
        Assert.IsGreaterThan(width, GetWidth("Open Sans", "bold"));
        Assert.AreEqual(width, GetWidth("A family that is not here", "normal"));

        // a font of the option
        var font = Path.Combine(_folder, "font.ttf");
        using (var stream = typeof(LiveChartsCore.Cli.ToolTexts).Assembly.GetManifestResourceStream("OpenSans-Bold")!)
        using (var file = File.Create(font)) stream.CopyTo(file);
        Assert.AreEqual(0, Run("render", Path.Combine(_folder, "text.json"), "--font", font).Code);

        // each part of a text has its font, the machines of the tests have a font with these letters
        Assert.IsGreaterThan(width + 20, GetWidth("Open Sans", "normal", "Sales \u0645\u0628"));

        // no font has a character that does not exist
        var (code, _, error) = Run("render", Write("missing.json", """{ "title": { "type": "label", "text": "\ud900\udc00" }, "series": [] }"""));
        Assert.AreEqual(0, code);
        Assert.Contains("U+50000", error);

        // the red pixels
        int GetWidth(string family, string weight, string title = "Sales")
        {
            var (code, _, error) = Run("render", Write("text.json", text.Replace("Sales", title).Replace("FAMILY", family).Replace("WEIGHT", weight)));
            Assert.AreEqual(0, code, error);
            using var image = Open("text.png");

            var columns = Enumerable.Range(0, image.Width).Where(x => Enumerable.Range(0, 100).Any(y => image.GetPixel(x, y) is { Red: > 200, Green: < 100 })).ToArray();
            return columns[^1] - columns[0];
        }
    }

    /// <summary>
    /// Open Sans does not have the Thai letters, the machines of the tests have a font with them. The Latin letters are always
    /// the ones of Open Sans, the other font can also have them.
    /// </summary>
    [TestMethod]
    [DataRow(false, "Sales\u0e01\u0e02", "Sales", "\u0e01\u0e02")]
    [DataRow(false, "\u0e01\u0e02Sales", "\u0e01\u0e02", "Sales")]
    [DataRow(true, "Sales\u0e01\u0e02", "\u0e01\u0e02", "Sales")] // from right to left, the first part is at the right
    public void ATextWithTwoAlphabets(bool isRightToLeft, string text, string left, string right)
    {
        var texts = new LiveChartsCore.Cli.ToolTexts();

        CollectionAssert.AreEqual(Draw(left, right), Draw(text));
        Assert.AreEqual(texts.GetAdvances("Open Sans", 400, 0, "Sales").Sum(), GetWidthOfTheLatinLetters());
        Assert.IsEmpty(texts.Missing);

        SKColor[] Draw(params string[] parts)
        {
            using var bitmap = new SKBitmap(300, 80);
            using var canvas = new SKCanvas(bitmap);
            using var paint = new SKPaint { Color = SKColors.Black, IsAntialias = true };
            using var font = texts.GetFont("Open Sans", 400, 0, 40);
            var x = 0f;

            foreach (var part in parts) x += texts.Draw(canvas, part, new(x, 60), font, isRightToLeft, paint);

            return bitmap.Pixels;
        }

        int GetWidthOfTheLatinLetters()
        {
            var advances = texts.GetAdvances("Open Sans", 400, 0, text);
            Assert.HasCount(text.Length, advances);
            return advances.Skip(text.IndexOf('S')).Take(5).Sum();
        }
    }

    /// <summary>The fonts of the option go before the ones of the machine.</summary>
    [TestMethod]
    public void AFontOfTheOption()
    {
        var bytes = new MemoryStream();
        using (var stream = typeof(LiveChartsCore.Cli.ToolTexts).Assembly.GetManifestResourceStream("OpenSans-BoldItalic")!) stream.CopyTo(bytes);
        File.WriteAllBytes(Path.Combine(_folder, "a.ttf"), bytes.ToArray());

        var fonts = new LiveChartsCore.Cli.FontLibrary();
        fonts.Add(_folder);

        // it is the only font of the family in the option, a machine with Open Sans has a nearer one
        var font = fonts.Find("open sans", 400, 0)!;
        Assert.IsTrue(font.IsBold && font.IsItalic);
        Assert.AreEqual("Open Sans", fonts.FindFamily('a'));
    }

    [TestMethod]
    [DataRow("draw is not", "draw")]
    [DataRow("the file of the chart is missing", "render")]
    [DataRow("\"--sise\" is not an option", "render", "a.json", "--sise")]
    [DataRow("--size needs a value", "render", "a.json", "--size")]
    [DataRow("--size is a width and a height", "render", "a.json", "--size", "800")]
    [DataRow("--size is a width and a height", "render", "a.json", "--size", "0x600")]
    [DataRow("--scale is a number", "render", "a.json", "--scale", "0")]
    [DataRow("there is no \"nothing\" font", "render", "a.json", "--font", "nothing")]
    [DataRow("only for one image", "render", "a.json", "b.json", "-o", "-")]
    public void AWrongOption(string message, params string[] args)
    {
        var (code, _, error) = Run(args);

        Assert.AreEqual(2, code);
        Assert.Contains(message, error.Replace("\"draw\"", "draw"));
        Assert.Contains("livecharts render <chart.json>", error);
    }

    [TestMethod]
    public void TheHelp()
    {
        var (code, output, _) = Run("--help");

        Assert.AreEqual(0, code);
        Assert.Contains("--scale", Encoding.UTF8.GetString(output));
    }

    /// <summary>An image is the last frame of the animations.</summary>
    [TestMethod]
    [DynamicData(nameof(SameChartTests.Names), typeof(SameChartTests))]
    public void AnImageIsTheLastFrame(string name)
    {
        try
        {
            var json = Charts.All[name].Json;
            var last = Frames.Get(() => JsonChart.Load(json).View)[2];

            var writer = new CommandsWriter();
            var view = JsonChart.Load(json).View;
            view.Resize(600, 400);
            view.DrawImage(writer);

            CollectionAssert.AreEqual(last, writer.Frame.ToArray());
        }
        finally
        {
            CoreMotionCanvas.DebugElapsedMilliseconds = -1;
        }
    }

    private string Write(string name, string json)
    {
        var path = Path.Combine(_folder, name);
        File.WriteAllText(path, json);
        return path;
    }

    private SKBitmap Open(string name) => SKBitmap.Decode(Path.Combine(_folder, name));

    private static (int Code, byte[] Output, string Error) Run(params string[] args) => Run(args, null);

    private static (int Code, byte[] Output, string Error) Run(string[] args, string? input)
    {
        var start = new ProcessStartInfo("dotnet", [typeof(LiveChartsCore.Cli.ToolTexts).Assembly.Location, .. args])
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardErrorEncoding = Encoding.UTF8,
        };

        using var process = Process.Start(start)!;
        var error = process.StandardError.ReadToEndAsync();

        if (input is not null) process.StandardInput.BaseStream.Write(Encoding.UTF8.GetBytes(input));
        process.StandardInput.Close();

        using var output = new MemoryStream();
        process.StandardOutput.BaseStream.CopyTo(output);
        process.WaitForExit();

        return (process.ExitCode, output.ToArray(), error.Result.Trim());
    }
}
