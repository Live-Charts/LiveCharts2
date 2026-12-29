// The only difference between the charts of both backends: the namespaces, and the font of a paint.

#if DRAW_COMMANDS_LVC
global using LiveChartsCore.DrawCommands;
global using LiveChartsCore.DrawCommands.Drawing.Geometries;
global using LiveChartsCore.DrawCommands.Extensions;
global using LiveChartsCore.DrawCommands.Painting;
global using LiveChartsCore.DrawCommands.Painting.Effects;
global using LiveChartsCore.DrawCommands.Painting.ImageFilters;
global using LiveChartsCore.DrawCommands.VisualElements;
#else
global using LiveChartsCore.SkiaSharpView;
global using LiveChartsCore.SkiaSharpView.Drawing.Geometries;
global using LiveChartsCore.SkiaSharpView.Extensions;
global using LiveChartsCore.SkiaSharpView.Painting;
global using LiveChartsCore.SkiaSharpView.Painting.Effects;
global using LiveChartsCore.SkiaSharpView.Painting.ImageFilters;
global using LiveChartsCore.SkiaSharpView.VisualElements;
global using GradientTileMode = SkiaSharp.SKShaderTileMode;
global using CartesianChart = LiveChartsCore.SkiaSharpView.SKCharts.SKCartesianChart;
global using PieChart = LiveChartsCore.SkiaSharpView.SKCharts.SKPieChart;
global using PolarChart = LiveChartsCore.SkiaSharpView.SKCharts.SKPolarChart;
global using SankeyChart = LiveChartsCore.SkiaSharpView.SKCharts.SKSankeyChart;
global using TreemapChart = LiveChartsCore.SkiaSharpView.SKCharts.SKTreemapChart;
global using GeoMap = LiveChartsCore.SkiaSharpView.SKCharts.SKGeoMap;
global using StrokeCap = SkiaSharp.SKStrokeCap;
global using StrokeJoin = SkiaSharp.SKStrokeJoin;
#endif

#if DRAW_COMMANDS_LVC
namespace DrawCommandsTests.Commands;

internal static class Fonts
{
    public static SolidColorPaint BoldItalic(this SolidColorPaint paint)
    {
        (paint.FontWeight, paint.FontSlant) = (700, 1);
        return paint;
    }
}
#else
namespace DrawCommandsTests.Skia;

internal static class Fonts
{
    public static SolidColorPaint BoldItalic(this SolidColorPaint paint)
    {
        var family = SkiaSharp.SKTypeface.Default.FamilyName;
        paint.SKTypeface = SkiaSharp.SKTypeface.FromFamilyName(family, SkiaSharp.SKFontStyle.BoldItalic);
        return paint;
    }
}
#endif
