using LiveChartsCore.Defaults;
using LiveChartsCore.Drawing;
using LiveChartsCore.Kernel.Sketches;

#if DRAW_COMMANDS_LVC
namespace DrawCommandsTests.Commands;
#else
namespace DrawCommandsTests.Skia;
#endif

// sankeys and treemaps
public static class Flows
{
    public static SankeyChart Sankey() => new() { Series = [GetSankey()] };

    public static SankeyChart SankeyColors()
    {
        var series = GetSankey();
        series.NodeColors = [new(63, 81, 181), new(0, 150, 136), new(255, 152, 0), new(233, 30, 99)];
        return new() { Series = [series] };
    }

    public static SankeyChart SankeyArc()
    {
        var series = GetSankey();
        series.Layout = SankeyLayoutKind.BipartiteArc;
        series.NodeCornerRadius = 4;
        return new() { Series = [series] };
    }

    public static SankeyChart SankeyArcColors()
    {
        var series = GetSankey();
        series.Layout = SankeyLayoutKind.BipartiteArc;
        series.NodeColors = [new(63, 81, 181), new(0, 150, 136), new(255, 152, 0), new(233, 30, 99)];
        return new() { Series = [series] };
    }

    public static TreemapChart Treemap() => new()
    {
        Series =
        [
            new TreemapSeries<TreemapNode>
            {
                Values =
                [
                    new("Asia", [new(1400, "China"), new(1300, "India"), new(125, "Japan"), new(270, "Indonesia")]),
                    new("Europe", [new(83, "Germany"), new(67, "France"), new(60, "Italy"), new(46, "Spain")]),
                    new("Americas", [new(330, "USA"), new(220, "Brazil"), new(130, "Mexico")])
                ],
                Padding = 4,
                CornerRadius = 6,
                Fill = new SolidColorPaint(new(96, 138, 218)),
                Stroke = new SolidColorPaint(new(255, 255, 255), 2),
                DataLabelsPaint = new SolidColorPaint(new(255, 255, 255)),
                DataLabelsSize = 16
            }
        ]
    };

    private static SankeySeries<SankeyNode> GetSankey()
    {
        SankeyNode bills = new("Bills"), food = new("Food"), rent = new("Rent"), needs = new("Needs"), savings = new("Savings");

        return new()
        {
            Values = [bills, food, rent, needs, savings],
            Links = [new(bills, needs, 320), new(bills, savings, 80), new(food, needs, 420), new(food, savings, 60), new(rent, needs, 950)],
            NodeWidth = 14,
            NodePadding = 10,
            Fill = new SolidColorPaint(new(96, 138, 218)),
            DataLabelsPaint = new SolidColorPaint(new(69, 69, 77)),
            DataLabelsSize = 13
        };
    }
}
