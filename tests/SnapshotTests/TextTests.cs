using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using LiveChartsCore.SkiaSharpView.SKCharts;
using SkiaSharp;

namespace SnapshotTests;

[TestClass]
public sealed class TextTests
{
    [TestMethod]
    public void MultilineText()
    {
        var label = $"Hi this is a label with {Environment.NewLine}a long text that generates {Environment.NewLine}multi lines";

        var chart = new SKCartesianChart
        {
            Series = [
                new LineSeries<double> { Values = [1, 2, 3] }
            ],
            XAxes = [
                new Axis
                {
                    LabelsRotation = 45,
                    Labels = [
                        label,
                        label,
                        label
                    ],
                }
            ],
            YAxes = [
                new Axis
                {
                }
            ],
            Width = 600,
            Height = 600
        };

        chart.AssertSnapshotMatches($"{nameof(TextTests)}_{nameof(MultilineText)}");
    }

    [TestMethod]
    public void MultilineTextWithBareLineFeed()
    {
        // Issue #2266: a bare '\n' with no preceding whitespace used to get glued
        // to the previous token (e.g. "9.4700\n") and shape as a notdef "tofu"
        // glyph instead of breaking the line. The MultilineText test above does
        // not catch it because Environment.NewLine is always preceded by a space.
        var label = "O 9.4700\nH 9.5000\nL 9.3000\nC 9.3100";

        var chart = new SKCartesianChart
        {
            Series = [
                new LineSeries<double> { Values = [1, 2, 3] }
            ],
            XAxes = [
                new Axis
                {
                    LabelsRotation = 45,
                    Labels = [label, label, label],
                }
            ],
            YAxes = [new Axis()],
            Width = 600,
            Height = 600
        };

        chart.AssertSnapshotMatches($"{nameof(TextTests)}_{nameof(MultilineTextWithBareLineFeed)}");
    }

    [TestMethod]
    public void MultilineTextInTooltips()
    {
        var label = $"Hi this is a label with {Environment.NewLine}a long text that generates {Environment.NewLine}multi lines";

        var chart = new SKCartesianChart
        {
            Series = [
                new LineSeries<double> { Values = [1, 2, 3] }
            ],
            XAxes = [
                new Axis
                {
                    LabelsRotation = 45,
                    Labels = [
                        label,
                        label,
                        label
                    ],
                }
            ],
            YAxes = [
                new Axis
                {
                }
            ],
            Width = 600,
            Height = 600
        };

        chart.PointerAt(300, 300);
        chart.AssertSnapshotMatches($"{nameof(TextTests)}_{nameof(MultilineTextInTooltips)}");
    }

    [TestMethod]
    public void RenderUnshapedGlyphs()
    {
        var chart = new SKCartesianChart
        {
            Series = [
                new LineSeries<double> { Values = [1, 2, 3] }
            ],
            XAxes = [
                new Axis
                {
                    Labels = [ "王", "赵", "张" ],
                    TextSize = 50,
                }
            ],
            YAxes = [
                new Axis
                {

                }
            ],
            Width = 600,
            Height = 600
        };

        chart.AssertSnapshotMatches($"{nameof(TextTests)}_{nameof(RenderUnshapedGlyphs)}");
    }

    [TestMethod]
    public void RenderShapedGlyphs()
    {
        var label = "مرحبا بالعالم";
        var values = new double[] { 1, 2, 3 };

        var chart = new SKCartesianChart
        {
            Series = [
                new ColumnSeries<double> { Values = values },
            ],
            XAxes = [
                new Axis
                {
                    TextSize = 30,
                    LabelsRotation = 45,
                    Labels = [
                        label,
                        label,
                        label
                    ]
                }
            ],
            Width = 600,
            Height = 600
        };

        chart.AssertSnapshotMatches($"{nameof(TextTests)}_{nameof(RenderShapedGlyphs)}");
    }

    [TestMethod]
    public void RenderShapedGlyphsMultiLine()
    {
        var label =
            "هذا نص طويل" + Environment.NewLine +
            "يحتوي على عدة أسطر" + Environment.NewLine +
            "مكتوب باللغة العربية";
        var values = new double[] { 1, 2, 3 };

        var chart = new SKCartesianChart
        {
            Series = [
                new ColumnSeries<double> { Values = values },
            ],
            XAxes = [
                new Axis
                {
                    TextSize = 30,
                    LabelsRotation = 45,
                    Labels = [
                        label,
                        label,
                        label
                    ]
                }
            ],
            Width = 800,
            Height = 600
        };

        chart.AssertSnapshotMatches($"{nameof(TextTests)}_{nameof(RenderShapedGlyphsMultiLine)}");
    }

    [TestMethod]
    public void RenderShapedGlyphsMultiLineInTooltips()
    {
        var label =
            "هذا نص طويل" + Environment.NewLine +
            "يحتوي على عدة أسطر" + Environment.NewLine +
            "مكتوب باللغة العربية";
        var values = new double[] { 1, 2, 3 };

        var chart = new SKCartesianChart
        {
            Series = [
                new ColumnSeries<double> { Values = values },
            ],
            XAxes = [
                new Axis
                {
                    TextSize = 30,
                    LabelsRotation = 45,
                    Labels = [
                        label,
                        label,
                        label
                    ]
                }
            ],
            Width = 800,
            Height = 600
        };

        chart.PointerAt(200, 100);
        chart.AssertSnapshotMatches($"{nameof(TextTests)}_{nameof(RenderShapedGlyphsMultiLineInTooltips)}");
    }

    [TestMethod]
    public void RenderRtlTextMixedWithLtrNumbers()
    {
        // issue #1229: when a label mixed LTR digits with RTL text (e.g. "60.52 درصد"
        // or "853,432,672 تومان"), the shaper used to reverse characters within the
        // numeric run, so "60.52" rendered as "25.06" and digit groups got jumbled.
        // The fix tokenizes by whitespace, shapes each token independently (preserving
        // per-run directionality), and reverses only token order for RTL display.
        var values = new double[] { 1, 2, 3 };

        var chart = new SKCartesianChart
        {
            Series = [
                new ColumnSeries<double> { Values = values },
            ],
            XAxes = [
                new Axis
                {
                    TextSize = 24,
                    Labels = [
                        "60.52 درصد",
                        "853,432,672 تومان",
                        "12.5 خرید"
                    ]
                }
            ],
            Width = 800,
            Height = 600
        };

        chart.AssertSnapshotMatches($"{nameof(TextTests)}_{nameof(RenderRtlTextMixedWithLtrNumbers)}");
    }

    [TestMethod]
    public void RenderLatinNamesInRtlText()
    {
        // the words of a latin name keep their order inside a right to left text, and a number after the name goes
        // with it: "sales New York", "New York sales", "iPhone 15 phone new", "2 January New York".
        var values = new double[] { 1, 2, 3, 4 };

        var chart = new SKCartesianChart
        {
            Series = [
                new ColumnSeries<double> { Values = values },
            ],
            XAxes = [
                new Axis
                {
                    TextSize = 24,
                    Labels = [
                        "مبيعات New York",
                        "New York مبيعات",
                        "هاتف iPhone 15 جديد",
                        "02 يناير New York"
                    ]
                }
            ],
            Width = 1100,
            Height = 400
        };

        chart.AssertSnapshotMatches($"{nameof(TextTests)}_{nameof(RenderLatinNamesInRtlText)}");
    }

    [TestMethod]
    public void RenderNumbersInRtlText()
    {
        // numbers go from left to right: arabic-indic and persian digits, a date, a decimal, and numbers next to a
        // letter: "price:100", "2026 AD", "100 riyal", and in parentheses "(100 riyal)".
        var values = new double[] { 1, 2, 3, 4, 5, 6, 7, 8 };

        var chart = new SKCartesianChart
        {
            Series = [
                new ColumnSeries<double> { Values = values },
            ],
            XAxes = [
                new Axis
                {
                    TextSize = 24,
                    MinStep = 1,
                    ForceStepToMin = true,
                    Labels = [
                        "١٢٣٤",
                        "ریال ۱۲۳۴",
                        "١٢/٠٥/٢٠٢٦",
                        "١٢٣٤٫٥٠ ريال",
                        "السعر:100",
                        "2026م",
                        "خصم ٥٠٪",
                        "(ريال 100)"
                    ]
                }
            ],
            Width = 1400,
            Height = 400
        };

        chart.AssertSnapshotMatches($"{nameof(TextTests)}_{nameof(RenderNumbersInRtlText)}");
    }

    [TestMethod]
    public void RenderEachWeightOfAFamily()
    {
        // the letters of the bold labels were placed with the widths of the normal font, the first one in use here.
        static SolidColorPaint Text(SKFontStyle style) =>
            new(SKColors.Black) { SKTypeface = SKTypeface.FromFamilyName("Arial", style) };

        var chart = new SKCartesianChart
        {
            Series = [
                new ColumnSeries<double> { Values = [3, 5, 4], ScalesXAt = 0 },
                new ColumnSeries<double> { Values = [3, 5, 4], ScalesXAt = 1 },
                new ColumnSeries<double> { Values = [3, 5, 4], ScalesXAt = 2 }
            ],
            XAxes = [
                new Axis
                {
                    TextSize = 30,
                    LabelsPaint = Text(SKFontStyle.Normal),
                    Labels = ["Chrome", "Edge", "Million mm"]
                },
                new Axis
                {
                    TextSize = 30,
                    LabelsPaint = Text(SKFontStyle.Bold),
                    Labels = ["Chrome", "Edge", "Million mm"]
                },
                new Axis
                {
                    TextSize = 30,
                    LabelsPaint = Text(SKFontStyle.Italic),
                    Labels = ["Chrome", "Edge", "Million mm"]
                }
            ],
            Width = 800,
            Height = 400
        };

        chart.AssertSnapshotMatches($"{nameof(TextTests)}_{nameof(RenderEachWeightOfAFamily)}");
    }
}
