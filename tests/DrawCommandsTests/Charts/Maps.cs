using LiveChartsCore.Geo;
using LiveChartsCore.Measure;

#if DRAW_COMMANDS_LVC
namespace DrawCommandsTests.Commands;
#else
namespace DrawCommandsTests.Skia;
#endif

public static class Maps
{
    public static GeoMap Mercator() => new()
    {
        MapProjection = MapProjection.Mercator,
        Stroke = new SolidColorPaint(new(90, 90, 90)),
        Series = GetSeries()
    };

    public static GeoMap Globe() => Rotate(new()
    {
        MapProjection = MapProjection.Orthographic,
        Fill = new SolidColorPaint(new(220, 220, 220)),
        Series = GetSeries()
    });

    // it moves when it has a size, see SamePixelsTests
    public static GeoMap ZoomAndPan() => Mercator();

    // the pointer is over a country, see SamePixelsTests
    public static GeoMap Tooltip() => new() { MapProjection = MapProjection.Mercator, Series = GetSeries() };

    private static GeoMap Rotate(GeoMap map)
    {
        map.CoreChart.RotateTo(-95, 35, 0);
        return map;
    }

    private static IGeoSeries[] GetSeries() =>
    [
        new HeatLandSeries
        {
            Name = "Heat",
            Lands =
            [
                new HeatLand { Name = "bra", Value = 13 },
                new HeatLand { Name = "mex", Value = 10 },
                new HeatLand { Name = "usa", Value = 15 },
                new HeatLand { Name = "can", Value = 8 },
                new HeatLand { Name = "rus", Value = 11 },
                new HeatLand { Name = "zaf", Value = 12 }
            ]
        }
    ];
}
