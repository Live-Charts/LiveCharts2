using LiveChartsCore;
using LiveChartsCore.Drawing;
using LiveChartsCore.Measure;

#if DRAW_COMMANDS_LVC
namespace DrawCommandsTests.Commands;
#else
namespace DrawCommandsTests.Skia;
#endif

public static class Texts
{
    private static readonly double[] s_values = [2, 5, 4];

    private static SolidColorPaint Ink => new(new(40, 40, 40));

    public static CartesianChart Axes() => new()
    {
        Series = [new ColumnSeries<double> { Values = s_values }],
        XAxes =
        [
            new Axis
            {
                Labels = ["One", "Two words", "Tres años"],
                LabelsRotation = 30,
                TextSize = 17,
                Name = "The name",
                NamePaint = Ink.BoldItalic()
            }
        ],
        YAxes = [new Axis { Labeler = x => $"{x:N2} USD", Name = "Rotated", LabelsPaint = Ink }]
    };

    public static CartesianChart DataLabels() => new()
    {
        Series =
        [
            new LineSeries<double>
            {
                Values = s_values,
                DataLabelsPaint = Ink,
                DataLabelsSize = 22,
                DataLabelsPosition = DataLabelsPosition.Top,
                DataLabelsFormatter = point => $"P{point.Index}: {point.Coordinate.PrimaryValue} AV fi"
            }
        ]
    };

    // a line break is not here, SkiaSharp moves the next line one pixel to the left, see ViewTests
    // long texts in many lines, their alignment, their padding and their background
    public static CartesianChart Title() => new()
    {
        Title = new DrawnLabelVisual(new LabelGeometry
        {
            Text = "A title that does not fit in a single line, it is split by its words",
            TextSize = 20,
            MaxWidth = 300,
            LinesAlignment = Align.Middle,
            Padding = new Padding(15, 5, 25, 10),
            Background = new LvcColor(255, 235, 59, 120),
            Paint = Ink
        }),
        Series = [new ColumnSeries<double> { Values = s_values }]
    };

    public static CartesianChart RightToLeft() => new()
    {
        // many lines, they start at the right. The words of a name keep their order
        Title = new DrawnLabelVisual(new LabelGeometry
        {
            Text = "\u05E9\u05DC\u05D5\u05DD New York 15 \u05E2\u05D5\u05DC\u05DD \u05E9\u05DC\u05D5\u05DD 50%\u05E9\u05DC \u05E2\u05D5\u05DC\u05DD",
            TextSize = 20,
            MaxWidth = 170,
            Paint = Ink
        }),
        Series = [new ColumnSeries<double> { Values = s_values }],
        XAxes =
        [
            new Axis
            {
                TextSize = 20,
                Labels = ["\u05E9\u05DC\u05D5\u05DD 123 \u05E2\u05D5\u05DC\u05DD", "\u0645\u0631\u062D\u0628\u0627 New York 50%", "(\u05DE\u05D7\u05D9\u05E8 100)"]
            }
        ]
    };

    public static CartesianChart LegendRight() => GetLegend(LegendPosition.Right);

    public static CartesianChart LegendTop() => GetLegend(LegendPosition.Top);

    private static CartesianChart GetLegend(LegendPosition position) => new()
    {
        LegendPosition = position,
        LegendTextSize = 18,
        LegendBackgroundPaint = new SolidColorPaint(new(230, 230, 230)),
        Series =
        [
            new ColumnSeries<double> { Values = s_values, Name = "Columns" },
            new LineSeries<double> { Values = [3, 1, 6], Name = "A line" },
            new ScatterSeries<double> { Values = [5, 2, 3], Name = "Scatter" }
        ]
    };
}
