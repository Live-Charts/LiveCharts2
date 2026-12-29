using LiveChartsCore;
using LiveChartsCore.Defaults;
using LiveChartsCore.Measure;

#if DRAW_COMMANDS_LVC
namespace DrawCommandsTests.Commands;
#else
namespace DrawCommandsTests.Skia;
#endif

public static class PieCharts
{
    public static PieChart Basic() => new()
    {
        InitialRotation = -90,
        LegendPosition = LegendPosition.Right,
        Series = GetSeries((_, series) =>
        {
            series.DataLabelsPaint = new SolidColorPaint(new(255, 255, 255));
            series.DataLabelsFormatter = point => $"{point.StackedValue!.Share:P0}";
            series.Stroke = new SolidColorPaint(new(255, 255, 255), 3);
        })
    };

    public static PieChart Pushout() => new()
    {
        Series = GetSeries((index, series) =>
        {
            series.Pushout = index * 10;
            series.InnerRadius = 50;
        })
    };

    public static PieChart OuterLabels() => new()
    {
        IsClockwise = false,
        Series = GetSeries((index, series) =>
        {
            series.OuterRadiusOffset = index * 15;
            series.DataLabelsPaint = new SolidColorPaint(new(40, 40, 40));
            series.DataLabelsPosition = PolarLabelsPosition.Outer;
        })
    };

    public static PieChart RoundCorners() => new()
    {
        Series = GetSeries((index, series) =>
        {
            series.InnerRadius = 60;
            series.CornerRadius = 12;
            series.Pushout = 6;
            series.InvertedCornerRadius = index == 1;
        })
    };

    // the corners are larger than the ring
    public static PieChart ThinRing() => new()
    {
        Series = GetSeries((_, series) => (series.InnerRadius, series.CornerRadius) = (150, 40))
    };

    // the hole is smaller than the corners, and a slice is too small for them
    public static PieChart RoundCornersWithoutHole() => new()
    {
        Series =
        [
            .. GetSeries((_, series) => (series.InnerRadius, series.CornerRadius) = (8, 20)),
            new PieSeries<double> { Values = [0.2], InnerRadius = 8, CornerRadius = 20 }
        ]
    };

    public static PieChart Gauge() => new()
    {
        InitialRotation = -90,
        MaxAngle = 270,
        MinValue = 0,
        MaxValue = 100,
        Series = GaugeGenerator.BuildSolidGauge(
            new GaugeItem(50, x => (x.Name, x.DataLabelsPosition) = ("North", PolarLabelsPosition.Start)),
            new GaugeItem(80, x => (x.Name, x.DataLabelsPosition) = ("South", PolarLabelsPosition.Start)),
            new GaugeItem(GaugeItem.Background, x => x.Fill = new SolidColorPaint(new(230, 230, 230))))
    };

    public static PieChart AngularGauge() => new()
    {
        InitialRotation = -225,
        MaxAngle = 270,
        MinValue = 0,
        MaxValue = 100,
        Series = GaugeGenerator.BuildAngularGaugeSections(
            new GaugeItem(60, x => (x.OuterRadiusOffset, x.MaxRadialColumnWidth) = (60, 20)),
            new GaugeItem(40, x => (x.OuterRadiusOffset, x.MaxRadialColumnWidth) = (60, 20))),
        VisualElements =
        [
            new AngularTicksVisual { LabelsSize = 16, LabelsOuterOffset = 15, OuterOffset = 65, TicksLength = 20 },
            new NeedleVisual { Value = 45 }
        ]
    };

    private static ISeries[] GetSeries(Action<int, PieSeries<double>> style)
    {
        var values = new[] { 10d, 20, 30, 40 };
        var series = new PieSeries<double>[values.Length];

        for (var i = 0; i < values.Length; i++)
        {
            series[i] = new() { Values = [values[i]], Name = $"Slice {i}" };
            style(i, series[i]);
        }

        return series;
    }
}
