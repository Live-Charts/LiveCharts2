using LiveChartsCore;
using LiveChartsCore.Defaults;
using LiveChartsCore.Measure;

#if DRAW_COMMANDS_LVC
namespace DrawCommandsTests.Commands;
#else
namespace DrawCommandsTests.Skia;
#endif

public static class ColumnCharts
{
    // the shapes of a chart: columns with corners, the lines of the axes, and a clip.
    public static CartesianChart Basic() => new()
    {
        Series = [
            new ColumnSeries<double> { Values = [2, 5, -4, 6, 3], Fill = new SolidColorPaint(new(33, 150, 243)) },
            new ColumnSeries<double> { Values = [3, -1, 2, 4, 5], Fill = new SolidColorPaint(new(243, 67, 54, 120)) }
        ],
        XAxes = [new Axis { LabelsPaint = null, SeparatorsPaint = null }],
        YAxes = [new Axis { LabelsPaint = null, SeparatorsPaint = new SolidColorPaint(new(200, 200, 200), 1) }]
    };

    public static CartesianChart Strokes() => new()
    {
        Series = [
            new ColumnSeries<double>
            {
                Values = [2, 5, 4],
                Rx = 12,
                Ry = 6,
                Fill = null,
                Stroke = new SolidColorPaint(new(30, 30, 30), 5) { StrokeJoin = StrokeJoin.Round }
            }
        ],
        XAxes = [new Axis { LabelsPaint = null }],
        YAxes = [new Axis { LabelsPaint = null }]
    };

    public static CartesianChart OtherShapes() => new()
    {
        Series = [
            new ColumnSeries<double, RectangleGeometry> { Values = [2, 5, 4], Fill = new SolidColorPaint(new(0, 150, 136)) },
            new ColumnSeries<double, CircleGeometry> { Values = [4, 3, 5], Fill = new SolidColorPaint(new(255, 193, 7)) }
        ],
        XAxes = [new Axis { LabelsPaint = null }],
        YAxes = [new Axis { LabelsPaint = null }]
    };

    // the columns are bigger than the axis, and there is a margin around them where they can not be drawn.
    public static CartesianChart Clipped() => new()
    {
        DrawMargin = new Margin(40, 30, 50, 60),
        Series =
        [
            new ColumnSeries<double, RectangleGeometry>
            {
                Values = [20, -20, 3, -3],
                Fill = new SolidColorPaint(new(255, 87, 34))
            }
        ],
        XAxes = [new Axis { LabelsPaint = null, MinLimit = -0.5, MaxLimit = 3.5 }],
        YAxes = [new Axis { LabelsPaint = null, MinLimit = -10, MaxLimit = 10 }]
    };

    // each column has its own opacity and rotation, and its error is a line.
    public static CartesianChart TransformsAndErrors()
    {
        var series = new ColumnSeries<ErrorValue>
        {
            Values = [new(65, 6), new(70, 15, 4), new(35, 4)],
            Fill = new SolidColorPaint(new(103, 58, 183)),
            ErrorPaint = new SolidColorPaint(new(0, 0, 0), 3) { StrokeCap = StrokeCap.Round }
        };

        series.PointMeasured += point =>
        {
            if (point.Visual is null) return;
            point.Visual.Opacity = 0.4f + point.Index * 0.3f;
            point.Visual.RotateTransform = point.Index * 10;
        };

        return new()
        {
            Series = [series],
            XAxes = [new Axis { LabelsPaint = null }],
            YAxes = [new Axis { LabelsPaint = null }]
        };
    }
}
