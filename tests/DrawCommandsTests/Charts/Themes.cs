using LiveChartsCore;
using LiveChartsCore.Defaults;
using LiveChartsCore.Kernel;
using LiveChartsCore.Measure;
using LiveChartsCore.Themes;

#if DRAW_COMMANDS_LVC
namespace DrawCommandsTests.Commands;
#else
namespace DrawCommandsTests.Skia;
#endif

// Each backend has its own copy of the themes, with its own types. When one changes and the other does not, these fail.
public static class Themes
{
    public static CartesianChart Default() => Get(false, (x, kind) => x.AddDefaultTheme(requestedTheme: kind));
    public static CartesianChart DefaultDark() => Get(true, (x, kind) => x.AddDefaultTheme(requestedTheme: kind));
    public static CartesianChart Clean() => Get(false, (x, kind) => x.AddCleanTheme(requestedTheme: kind));
    public static CartesianChart CleanDark() => Get(true, (x, kind) => x.AddCleanTheme(requestedTheme: kind));
    public static CartesianChart Precise() => Get(false, (x, kind) => x.AddPreciseTheme(requestedTheme: kind));
    public static CartesianChart PreciseDark() => Get(true, (x, kind) => x.AddPreciseTheme(requestedTheme: kind));
    public static CartesianChart Futuristic() => Get(false, (x, kind) => x.AddFuturisticTheme(requestedTheme: kind));
    public static CartesianChart FuturisticDark() => Get(true, (x, kind) => x.AddFuturisticTheme(requestedTheme: kind));
    public static CartesianChart Editorial() => Get(false, (x, kind) => x.AddEditorialTheme(requestedTheme: kind));
    public static CartesianChart EditorialDark() => Get(true, (x, kind) => x.AddEditorialTheme(requestedTheme: kind));
    public static CartesianChart Playful() => Get(false, (x, kind) => x.AddPlayfulTheme(requestedTheme: kind));
    public static CartesianChart PlayfulDark() => Get(true, (x, kind) => x.AddPlayfulTheme(requestedTheme: kind));
    public static CartesianChart Terminal() => Get(false, (x, kind) => x.AddTerminalTheme(requestedTheme: kind));
    public static CartesianChart TerminalDark() => Get(true, (x, kind) => x.AddTerminalTheme(requestedTheme: kind));
    public static CartesianChart Vintage() => Get(false, (x, kind) => x.AddVintageTheme(requestedTheme: kind));
    public static CartesianChart VintageDark() => Get(true, (x, kind) => x.AddVintageTheme(requestedTheme: kind));
    public static CartesianChart Industrial() => Get(false, (x, kind) => x.AddIndustrialTheme(requestedTheme: kind));
    public static CartesianChart IndustrialDark() => Get(true, (x, kind) => x.AddIndustrialTheme(requestedTheme: kind));

    // the rules of a preset for the other charts
    public static GeoMap FuturisticMap()
    {
        var map = Maps.Mercator();
        map.ChartTheme = new LiveChartsSettings().AddFuturisticTheme(requestedTheme: LvcThemeKind.Dark).GetTheme();
        return map;
    }

    public static PolarChart VintagePolar()
    {
        var chart = PolarCharts.Basic();
        chart.ChartTheme = new LiveChartsSettings().AddVintageTheme(requestedTheme: LvcThemeKind.Light).GetTheme();
        return chart;
    }

    public static PieChart TerminalGauge()
    {
        var chart = PieCharts.AngularGauge();
        chart.ChartTheme = new LiveChartsSettings().AddTerminalTheme(requestedTheme: LvcThemeKind.Dark).GetTheme();
        return chart;
    }

    private static CartesianChart Get(bool isDark, Func<LiveChartsSettings, LvcThemeKind, LiveChartsSettings> add) => new()
    {
        ChartTheme = add(new LiveChartsSettings(), isDark ? LvcThemeKind.Dark : LvcThemeKind.Light).GetTheme(),
        LegendPosition = LegendPosition.Bottom,
        Title = new DrawnLabelVisual(new LabelGeometry { Text = "The title" }),
        Series =
        [
            new ColumnSeries<double> { Values = [2, 5, 4], Name = "Columns" },
            new LineSeries<double> { Values = [3, 1, 6], Name = "Line" },
            new StepLineSeries<double> { Values = [1, 2, 1], Name = "Step" },
            new ScatterSeries<double> { Values = [6, 4, 2], Name = "Scatter" },
            new StackedColumnSeries<double> { Values = [1, 1, 2], Name = "Stacked" },
            new StackedAreaSeries<double> { Values = [2, 3, 1], Name = "Area" },
            new BoxSeries<BoxValue> { Values = [new(6, 5, 3, 1, 4)], Name = "Box" },
            new CandlesticksSeries<FinancialPointI> { Values = [new(7, 6, 5, 4), new(6, 4, 5, 3)], Name = "Candles" }
        ],
        XAxes = [new Axis { Name = "X" }],
        YAxes = [new Axis { Name = "Y" }]
    };
}
