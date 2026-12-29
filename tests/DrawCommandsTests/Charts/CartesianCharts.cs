using LiveChartsCore;
using LiveChartsCore.Defaults;

#if DRAW_COMMANDS_LVC
namespace DrawCommandsTests.Commands;
#else
namespace DrawCommandsTests.Skia;
#endif

// a chart for each series, the numbers are any that show all of its parts.
public static class CartesianCharts
{
    private static readonly double?[] s_line = [2, 5, 4, null, 6, 3, 5];
    private static readonly double[] s_a = [2, 5, 4, 6], s_b = [3, 1, 4, 2];
    private static readonly RangeValue[] s_ranges = [new(6, 2), new(8, 5), new(5, 1), new(9, 4)];
    private static readonly FinancialPoint[] s_prices =
    [
        new(new(2021, 1, 1), 523, 500, 450, 400),
        new(new(2021, 1, 2), 500, 450, 475, 400),
        new(new(2021, 1, 3), 490, 425, 400, 380),
        new(new(2021, 1, 4), 420, 400, 420, 380)
    ];

    private static SolidColorPaint Blue => new(new(33, 150, 243));
    private static SolidColorPaint Pale => new(new(33, 150, 243, 60));
    private static SolidColorPaint Red => new(new(243, 67, 54, 150));
    private static SolidColorPaint Outline => new(new(40, 40, 40), 3);

    public static CartesianChart Line() => Get(new LineSeries<double?>
    {
        Values = s_line,
        Fill = Pale,
        Stroke = Outline,
        GeometryFill = Blue,
        GeometryStroke = Outline,
        GeometrySize = 20
    });

    public static CartesianChart StraightLine() => Get(new LineSeries<double?, RectangleGeometry>
    {
        Values = s_line,
        LineSmoothness = 0,
        Fill = null,
        Stroke = Outline,
        GeometryFill = Red,
        GeometryStroke = Outline,
        GeometrySize = 30
    });

    public static CartesianChart StepLine() => Get(new StepLineSeries<double?>
    {
        Values = s_line,
        Fill = Pale,
        Stroke = Outline,
        GeometryFill = Blue,
        GeometryStroke = Outline
    });

    public static CartesianChart StackedArea() => Get(
        new StackedAreaSeries<double> { Values = s_a, Fill = Pale, Stroke = Outline },
        new StackedAreaSeries<double> { Values = s_b, Fill = Red });

    public static CartesianChart StackedStepArea() => Get(
        new StackedStepAreaSeries<double> { Values = s_a, Fill = Pale, Stroke = Outline },
        new StackedStepAreaSeries<double> { Values = s_b, Fill = Red });

    public static CartesianChart RangeLine() => Get(new RangeLineSeries<RangeValue>
    {
        Values = s_ranges,
        Fill = Pale,
        Stroke = Outline,
        GeometryFill = Blue,
        GeometryStroke = Outline
    });

    public static CartesianChart RangeColumn() =>
        Get(new RangeColumnSeries<RangeValue> { Values = s_ranges, Fill = Blue, Stroke = Outline });

    public static CartesianChart RangeRow() =>
        Get(new RangeRowSeries<RangeValue> { Values = s_ranges, Fill = Blue, Stroke = Outline });

    public static CartesianChart Row() => Get(new RowSeries<double> { Values = s_a, Fill = Blue, Stroke = Outline });

    public static CartesianChart StackedColumn() => Get(
        new StackedColumnSeries<double> { Values = s_a, Fill = Blue },
        new StackedColumnSeries<double> { Values = s_b, Fill = Red });

    public static CartesianChart StackedRow() => Get(
        new StackedRowSeries<double> { Values = s_a, Fill = Blue },
        new StackedRowSeries<double> { Values = s_b, Fill = Red });

    public static CartesianChart Bubbles() => Get(new ScatterSeries<WeightedPoint>
    {
        Values = [new(1, 2, 10), new(2, 5, 90), new(3, 3, 50)],
        Fill = Pale,
        Stroke = Outline,
        GeometrySize = 100,
        MinGeometrySize = 20
    });

    public static CartesianChart Heat() => Get(new HeatSeries<WeightedPoint>
    {
        Values = [new(0, 0, 1), new(0, 1, 4), new(1, 0, 8), new(1, 1, 2), new(2, 0, 5), new(2, 1, 10)],
        HeatMap = [new(255, 241, 118), new(229, 57, 53), new(69, 90, 100)],
        PointPadding = new(4)
    });

    public static CartesianChart Candlesticks() => GetDays(new CandlesticksSeries<FinancialPoint>
    {
        Values = s_prices,
        UpFill = Blue,
        UpStroke = Outline,
        DownFill = Red,
        DownStroke = Outline
    });

    public static CartesianChart Ohlc() => GetDays(new OhlcSeries<FinancialPoint>
    {
        Values = s_prices,
        UpStroke = Outline,
        DownStroke = Red
    });

    public static CartesianChart Box() => Get(new BoxSeries<BoxValue>
    {
        Values = [new(100, 80, 60, 20, 70), new(90, 70, 50, 30, 60), new(80, 60, 40, 10, 50)],
        Fill = Pale,
        Stroke = Outline
    });

    public static CartesianChart SectionsAndFrame()
    {
        var chart = Get(new LineSeries<double> { Values = s_a, Fill = null, Stroke = Blue, GeometrySize = 0 });
        chart.Sections = [new RectangularSection { Xi = 1, Xj = 2, Fill = Pale }, new RectangularSection { Yi = 3, Yj = 3, Stroke = Outline }];
        chart.DrawMarginFrame = new DrawMarginFrame { Fill = Pale, Stroke = Outline };
        return chart;
    }

    public static CartesianChart SpecialAxes()
    {
        var day = new DateTime(2021, 1, 1);
        var chart = Get(new LineSeries<DateTimePoint>
        {
            Values = [new(day, 1), new(day.AddDays(1), 100), new(day.AddDays(2), 1000)],
            Mapping = (point, _) => new(point.DateTime.Ticks, Math.Log10(point.Value ?? 1)),
            Fill = null,
            Stroke = Blue,
            GeometrySize = 0
        });
        chart.XAxes = [new DateTimeAxis(TimeSpan.FromDays(1), x => x.ToString("dd")) { LabelsPaint = null, SeparatorsPaint = Pale }];
        chart.YAxes = [new LogarithmicAxis(10) { LabelsPaint = null, SeparatorsPaint = Pale, SubseparatorsPaint = Pale, SubseparatorsCount = 9 }];
        return chart;
    }

    private static CartesianChart GetDays(ISeries series)
    {
        var chart = Get(series);
        chart.XAxes = [new DateTimeAxis(TimeSpan.FromDays(1), x => x.ToString("dd")) { LabelsPaint = null }];
        return chart;
    }

    private static CartesianChart Get(params ISeries[] series) => new()
    {
        Series = series,
        XAxes = [new Axis { LabelsPaint = null }],
        YAxes = [new Axis { LabelsPaint = null }]
    };
}
