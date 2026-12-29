using LiveChartsCore;
using LiveChartsCore.Measure;

#if DRAW_COMMANDS_LVC
namespace DrawCommandsTests.Commands;
#else
namespace DrawCommandsTests.Skia;
#endif

// the pointer is over these charts, see SamePixelsTests
public static class Tooltips
{
    public static CartesianChart Top() => Get(TooltipPosition.Top);
    public static CartesianChart Bottom() => Get(TooltipPosition.Bottom);
    public static CartesianChart Left() => Get(TooltipPosition.Left);
    public static CartesianChart Right() => Get(TooltipPosition.Right);

    private static CartesianChart Get(TooltipPosition position) => new()
    {
        TooltipPosition = position,
        Series =
        [
            new ColumnSeries<double> { Values = [2, 5, 4], Name = "Columns" },
            new LineSeries<double> { Values = [3, 1, 6], Name = "A line", YToolTipLabelFormatter = x => $"{x.Coordinate.PrimaryValue:N2} USD" }
        ],
        XAxes = [new Axis { Labels = ["One", "Two", "Three"] }]
    };
}
