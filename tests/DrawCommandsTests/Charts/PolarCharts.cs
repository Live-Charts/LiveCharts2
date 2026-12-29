using LiveChartsCore;
using LiveChartsCore.Measure;

#if DRAW_COMMANDS_LVC
namespace DrawCommandsTests.Commands;
#else
namespace DrawCommandsTests.Skia;
#endif

public static class PolarCharts
{
    public static PolarChart Basic() => new()
    {
        Series =
        [
            new PolarLineSeries<double>
            {
                Values = [15, 14, 13, 12, 11, 10, 9, 8, 7, 6, 5, 4, 3, 2, 1],
                DataLabelsPaint = new SolidColorPaint(new(30, 30, 30)),
                DataLabelsSize = 8,
                DataLabelsPosition = PolarLabelsPosition.Middle,
                DataLabelsRotation = LiveCharts.CotangentAngle,
                GeometrySize = 15
            }
        ],
        RadiusAxes = [new PolarAxis { LabelsAngle = -60, MaxLimit = 30 }],
        AngleAxes = [new PolarAxis { LabelsRotation = LiveCharts.TangentAngle }]
    };

    public static PolarChart Areas() => new()
    {
        InitialRotation = -45,
        InnerRadius = 30,
        TotalAngle = 300,
        Series =
        [
            new PolarLineSeries<int>
            {
                Values = [7, 5, 7, 5, 6],
                LineSmoothness = 0,
                GeometrySize = 0,
                Fill = new SolidColorPaint(new(0, 0, 255, 90))
            },
            new PolarLineSeries<int>
            {
                Values = [2, 7, 5, 9, 7],
                IsClosed = false,
                GeometrySize = 10,
                Fill = new SolidColorPaint(new(255, 0, 0, 90))
            }
        ],
        AngleAxes = [new PolarAxis { Labels = ["first", "second", "third", "forth", "fifth"] }]
    };
}
