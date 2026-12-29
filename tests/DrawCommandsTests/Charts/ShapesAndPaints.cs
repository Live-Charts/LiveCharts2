using LiveChartsCore;
using LiveChartsCore.Defaults;
using LiveChartsCore.Drawing;
using LiveChartsCore.Motion;

#if DRAW_COMMANDS_LVC
namespace DrawCommandsTests.Commands;
#else
namespace DrawCommandsTests.Skia;
#endif

public static class ShapesAndPaints
{
    private static readonly double[] s_values = [2, 5, 4];

    public static CartesianChart Shapes() => Get(
        GetShape<DiamondGeometry>(3), GetShape<CrossGeometry>(6), GetShape<HeartGeometry>(9), GetShape<StarGeometry>(12),
        GetShape<OvalGeometry>(15));

    // quadratic curves, arcs, relative commands and repeated numbers
    public static CartesianChart Svg() => Get(
        GetSvg("M0 0Q10-10 20 0T40 0V20H0z", 3),
        GetSvg("m0 80s5-20 10 0t5 0a25 15 30 1 1 40 5l5 5 10-10z", 6),
        GetSvg("M10,30 c0-20 20-20 20,0 s20,20 20,0 L50,60 L10,60 Z M 20 40 h 10 v 10 h -10 z", 9));

    public static CartesianChart Gradients() => Get(
        new ColumnSeries<double>
        {
            Values = s_values,
            Fill = new LinearGradientPaint([new(255, 0, 0), new(255, 255, 0), new(0, 0, 255)], new(0, 0), new(1, 1))
        },
        new ColumnSeries<double>
        {
            Values = s_values,
            Fill = new RadialGradientPaint([new(0, 150, 136), new(255, 193, 7)], new(0.5f, 0.6f), 0.3f, null, GradientTileMode.Mirror)
        },
        new LineSeries<double>
        {
            Values = [4, 6, 5],
            Fill = new LinearGradientPaint([new(0, 0, 0, 90), new(0, 0, 0, 0)], new(0.5f, 0), new(0.5f, 1), [0.2f, 0.7f]),
            Stroke = new LinearGradientPaint([new(255, 0, 0), new(0, 0, 255)]) { StrokeThickness = 8 },
            GeometrySize = 0
        });

    // the opacity and the transform of a shape also change its gradient
    public static CartesianChart TransformedGradients()
    {
        var series = new ColumnSeries<double>
        {
            Values = s_values,
            Fill = new LinearGradientPaint([new(255, 0, 0), new(0, 0, 255)], new(0, 0), new(0, 1))
        };

        series.PointMeasured += point =>
        {
            if (point.Visual is null) return;
            point.Visual.Opacity = 0.4f + point.Index * 0.3f;
            point.Visual.RotateTransform = 20 - point.Index * 10;

            // the area of its own gradient is the chart, seen from the rotated shape
            if (point.Index > 0)
                point.Visual.Fill = new LinearGradientPaint([new(255, 193, 7), new(0, 150, 136)], new(0, 0), new(1, 1));
        };

        return Get(series);
    }

    public static CartesianChart Filters() => Get(
        GetFiltered(new DropShadow(6, 8, 4, 2, new(0, 0, 0, 150))),
        GetFiltered(new Blur(3, 6)),
        GetFiltered(new ImageFiltersMergeOperation([new DropShadow(10, 0, 1, 1, new(255, 0, 0)), new Blur(1, 1)])));

    // the shadow of each shape, alone and over the one of its paint
    public static CartesianChart ShapeShadows()
    {
        var alone = GetFiltered(null);
        var both = GetFiltered(new DropShadow(4, 4, 2, 2, new(0, 0, 0, 150)));

        foreach (var series in new[] { alone, both })
            series.PointMeasured += point =>
            {
                if (point.Visual is null || point.Index == 1) return;
                point.Visual.DropShadow = new LvcDropShadow(2, 2, 8, 8, new(255, 0, 0));
            };

        return Get(alone, both);
    }

    // the paints also move, from these values to the ones they have when they are drawn
    public static CartesianChart AnimatedPaints()
    {
        var animation = new Animation(EasingFunctions.Lineal, TimeSpan.FromMilliseconds(1000));

        var gradient = new LinearGradientPaint([new(255, 0, 0), new(0, 0, 255)], new(0, 0), new(0, 1), [0, 0.5f]);
        gradient.SetTransition(
            animation, LinearGradientPaint.GradientStopsProperty, LinearGradientPaint.EndPointProperty,
            LinearGradientPaint.ColorPosProperty);
        gradient.GradientStops = [new(0, 255, 0), new(255, 255, 0)];
        gradient.EndPoint = new(1, 1);
        gradient.ColorPos = [0.3f, 1];

        var solid = new SolidColorPaint(new(255, 0, 0), 6)
        {
            PathEffect = new DashEffect([20, 5]),
            ImageFilter = new DropShadow(0, 0, 1, 1, new(255, 0, 0))
        };
        solid.SetTransition(
            animation, SolidColorPaint.ColorProperty, SolidColorPaint.PathEffectProperty, SolidColorPaint.ImageFilterProperty);
        solid.Color = new(0, 0, 255);
        solid.PathEffect = new DashEffect([5, 20], 10);
        solid.ImageFilter = new DropShadow(15, 15, 5, 5, new(0, 0, 255));

        return Get(
            new ColumnSeries<double> { Values = s_values, Fill = gradient },
            new LineSeries<double> { Values = [4, 2, 5], Fill = null, Stroke = solid, GeometrySize = 0 });
    }

    public static CartesianChart Dashes() => Get(
        new LineSeries<double>
        {
            Values = s_values,
            Fill = null,
            GeometrySize = 0,
            Stroke = new SolidColorPaint(new(0, 0, 0), 6) { StrokeCap = StrokeCap.Round, PathEffect = new DashEffect([20, 14], 5) }
        },
        new LineSeries<double>
        {
            Values = [4, 2, 5],
            Fill = null,
            GeometrySize = 0,
            Stroke = new LinearGradientPaint([new(255, 0, 0), new(0, 0, 255)])
            {
                StrokeThickness = 4,
                PathEffect = new DashEffect([3, 6, 12, 6])
            }
        });

    private static ColumnSeries<double> GetFiltered(ImageFilter? filter) => new()
    {
        Values = s_values,
        Fill = new SolidColorPaint(new(33, 150, 243)) { ImageFilter = filter }
    };

    private static LineSeries<double, TShape> GetShape<TShape>(double y) where TShape : BoundedDrawnGeometry, new() => new()
    {
        Values = [y, y, y],
        Fill = null,
        Stroke = null,
        GeometrySize = 50,
        GeometryFill = new SolidColorPaint(new(255, 193, 7)),
        GeometryStroke = new SolidColorPaint(new(40, 40, 40), 3)
    };

    private static LineSeries<double, VariableSVGPathGeometry> GetSvg(string path, double y)
    {
        var series = GetShape<VariableSVGPathGeometry>(y);
        series.GeometrySvg = path;
        return series;
    }

    private static CartesianChart Get(params ISeries[] series) => new()
    {
        Series = series,
        XAxes = [new Axis { LabelsPaint = null }],
        YAxes = [new Axis { LabelsPaint = null }]
    };
}
