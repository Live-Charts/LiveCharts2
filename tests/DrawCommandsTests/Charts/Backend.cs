// The only difference between the charts of both backends: the namespaces.

#if DRAW_COMMANDS_LVC
global using LiveChartsCore.DrawCommands;
global using LiveChartsCore.DrawCommands.Drawing.Geometries;
global using LiveChartsCore.DrawCommands.Painting;
global using LiveChartsCore.DrawCommands.Painting.Effects;
global using LiveChartsCore.DrawCommands.Painting.ImageFilters;
#else
global using LiveChartsCore.SkiaSharpView;
global using LiveChartsCore.SkiaSharpView.Drawing.Geometries;
global using LiveChartsCore.SkiaSharpView.Painting;
global using LiveChartsCore.SkiaSharpView.Painting.Effects;
global using LiveChartsCore.SkiaSharpView.Painting.ImageFilters;
global using GradientTileMode = SkiaSharp.SKShaderTileMode;
global using CartesianChart = LiveChartsCore.SkiaSharpView.SKCharts.SKCartesianChart;
global using StrokeCap = SkiaSharp.SKStrokeCap;
global using StrokeJoin = SkiaSharp.SKStrokeJoin;
#endif
