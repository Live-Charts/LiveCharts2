// The MIT License(MIT)
//
// Copyright(c) 2021 Alberto Rodriguez Orozco & LiveCharts Contributors
//
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
//
// The above copyright notice and this permission notice shall be included in all
// copies or substantial portions of the Software.
//
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
// SOFTWARE.


using System;
using LiveChartsCore.Defaults;
using LiveChartsCore.Drawing;
using LiveChartsCore.Geo;
using LiveChartsCore.Kernel;
using LiveChartsCore.Kernel.Sketches;
using LiveChartsCore.Measure;
using LiveChartsCore.Painting;
using LiveChartsCore.SkiaSharpView.Painting;
using LiveChartsCore.SkiaSharpView.Painting.Effects;
using LiveChartsCore.SkiaSharpView.Painting.ImageFilters;
using LiveChartsCore.SkiaSharpView.VisualElements;
using LiveChartsCore.SkiaSharpView.Drawing.Geometries;
using LiveChartsCore.Themes;
using LiveChartsCore.VisualElements;
using SkiaSharp;

namespace LiveChartsCore.SkiaSharpView;

/// <summary>
/// Ready-made themes, the feelings: each one is the default theme with a look of its own, in a light and a dark
/// variant: its own palette, shape, guides, effects, motion and density, on every chart type. Set your own colors
/// in the theme settings (<c>theme.Colors</c> in <c>OnInitialized</c>) and the rest of the
/// feeling stays.
/// </summary>
public static class ThemePresetsExtensions
{
    /// <summary>
    /// Adds the clean feeling. Use it for dashboards and product UI: quiet axes, a grid only where values are read,
    /// lines without markers and an area that fades, rounded bars, slices apart.
    /// </summary>
    /// <param name="settings">The settings.</param>
    /// <param name="themeSettings">Rules of your own, they run after the feeling's.</param>
    /// <param name="requestedTheme">Light, dark, or <see cref="LvcThemeKind.Unknown"/> to follow the app.</param>
    /// <returns>The current LiveCharts settings.</returns>
    public static LiveChartsSettings AddCleanTheme(
        this LiveChartsSettings settings,
        Action<Theme>? themeSettings = null,
        LvcThemeKind requestedTheme = LvcThemeKind.Unknown)
    {
        return settings.AddDefaultTheme(theme =>
        {
            // indigo first, then sky, teal, amber, rose, violet, lime and pink: cool and modern
            var light = new[] { "#4F46E5", "#0EA5E9", "#14B8A6", "#F59E0B", "#F43F5E", "#8B5CF6", "#84CC16", "#EC4899" };
            var dark = new[] { "#818CF8", "#38BDF8", "#2DD4BF", "#FBBF24", "#FB7185", "#A78BFA", "#A3E635", "#F472B6" };

            SKColor Surface() => theme.IsDark ? SKColor.Parse("#0F172A") : SKColors.White;
            SKColor Labels() => theme.IsDark ? SKColor.Parse("#94A3B8") : SKColor.Parse("#64748B");
            SKColor Names() => theme.IsDark ? SKColor.Parse("#CBD5E1") : SKColor.Parse("#334155");
            SKColor Grid() => theme.IsDark ? SKColor.Parse("#1E293B") : SKColor.Parse("#E2E8F0");
            SKColor Ink() => theme.IsDark ? SKColor.Parse("#E2E8F0") : SKColor.Parse("#0F172A");

            _ = theme
                .OnInitialized(() =>
                {
                    theme.Colors = Palette(theme.IsDark ? dark : light);
                    Background(theme, Surface());
                    theme.TooltipBackgroundPaint = new SolidColorPaint(theme.IsDark ? SKColor.Parse("#1E293B") : SKColors.White)
                    {
                        ImageFilter = new DropShadow(0, 4, 12, 12, theme.IsDark ? new(0, 0, 0, 160) : new(15, 23, 42, 40))
                    };
                    theme.TooltipTextPaint = new SolidColorPaint(Ink());
                    theme.TooltipTextSize = 14;
                    theme.LegendTextPaint = new SolidColorPaint(Names());
                    theme.LegendTextSize = 14;
                })
                .HasRuleForAxes(axis =>
                {
                    axis.TextSize = 13;
                    axis.NameTextSize = 13;
                    axis.LabelsPaint = new SolidColorPaint(Labels());
                    axis.NamePaint = new SolidColorPaint(Names());
                    axis.SeparatorsPaint = ValueAxisOnly(axis, new SolidColorPaint(Grid(), 1));
                })
                .HasRuleForLineSeries(line =>
                {
                    var color = theme.GetSeriesColor(line).AsSKColor();
                    line.Stroke = new SolidColorPaint(color, 3);
                    line.Fill = Fade(color, 70);
                    line.GeometrySize = 0;
                    line.GeometryFill = null;
                    line.GeometryStroke = null;
                })
                .HasRuleForStepLineSeries(line =>
                {
                    var color = theme.GetSeriesColor(line).AsSKColor();
                    line.Stroke = new SolidColorPaint(color, 3);
                    line.Fill = Fade(color, 70);
                    line.GeometrySize = 0;
                    line.GeometryFill = null;
                    line.GeometryStroke = null;
                })
                .HasRuleForBarSeries(bar =>
                {
                    bar.Rx = 6;
                    bar.Ry = 6;
                    bar.MaxBarWidth = 36;
                })
                // a gap of the surface between the stacked parts and between slices
                .HasRuleForStackedBarSeries(bar => bar.Stroke = new SolidColorPaint(Surface(), 2))
                .HasRuleForStackedLineSeries(area => area.Stroke = new SolidColorPaint(Surface(), 2))
                .HasRuleForStackedStepLineSeries(area => area.Stroke = new SolidColorPaint(Surface(), 2))
                .HasRuleForPieSeries(pie =>
                {
                    pie.Stroke = new SolidColorPaint(Surface(), 3);
                    pie.CornerRadius = 6;
                })
                .HasRuleForGaugeSeries(gauge => gauge.CornerRadius = 12)
                .HasRuleForFinancialSeries(financial =>
                    UpDown(financial, theme.IsDark ? "#22C55E" : "#16A34A", theme.IsDark ? "#F43F5E" : "#E11D48", 2));

            _ = theme.HasRuleForPolarLineSeries(line =>
            {
                var color = theme.GetSeriesColor(line).AsSKColor();
                line.Stroke = new SolidColorPaint(color, 3);
                line.Fill = new SolidColorPaint(color.WithAlpha(40));
                line.GeometrySize = 0;
                line.GeometryFill = null;
                line.GeometryStroke = null;
            });
            Reach(theme, Surface, Ink, Grid, () => theme.IsDark
                ? ["#1E293B", "#4F46E5", "#A5B4FC"]
                : ["#E0E7FF", "#818CF8", "#3730A3"]);

            themeSettings?.Invoke(theme);
        }, requestedTheme);
    }

    /// <summary>
    /// Adds the precise feeling. Use it for science, engineering and measurement: a graph paper grid on both axes,
    /// a line at zero, ticks, a frame around the plot, thin lines with markers, square bars, no area fills, the
    /// Okabe-Ito palette of scientific figures, and no animations.
    /// </summary>
    /// <param name="settings">The settings.</param>
    /// <param name="themeSettings">Rules of your own, they run after the feeling's.</param>
    /// <param name="requestedTheme">Light, dark, or <see cref="LvcThemeKind.Unknown"/> to follow the app.</param>
    /// <returns>The current LiveCharts settings.</returns>
    public static LiveChartsSettings AddPreciseTheme(
        this LiveChartsSettings settings,
        Action<Theme>? themeSettings = null,
        LvcThemeKind requestedTheme = LvcThemeKind.Unknown)
    {
        return settings.AddDefaultTheme(theme =>
        {
            // Okabe-Ito, the palette of scientific figures, deeper blue and gold first
            var light = new[] { "#0072B2", "#009E73", "#D55E00", "#3A8FC4", "#B07D00", "#CC79A7" };
            var dark = new[] { "#3A93D0", "#009E73", "#D55E00", "#7A86E0", "#B58300", "#C66FA0" };

            SKColor Surface() => theme.IsDark ? SKColor.Parse("#111111") : SKColors.White;
            SKColor Labels() => theme.IsDark ? SKColor.Parse("#C8C8C8") : SKColor.Parse("#3C3C3C");
            SKColor Zero() => theme.IsDark ? SKColor.Parse("#EBEBEB") : SKColor.Parse("#232323");
            SKColor Frame() => theme.IsDark ? SKColor.Parse("#9A9A9A") : SKColor.Parse("#5A5A5A");
            SKColor Grid() => theme.IsDark ? SKColor.Parse("#333333") : SKColor.Parse("#DCDCDC");
            SKColor Subgrid() => theme.IsDark ? SKColor.Parse("#222222") : SKColor.Parse("#F0F0F0");

            _ = theme
                .OnInitialized(() =>
                {
                    theme.Colors = Palette(theme.IsDark ? dark : light);
                    Background(theme, Surface());
                    theme.TooltipBackgroundPaint = new SolidColorPaint(theme.IsDark ? SKColor.Parse("#1B1B1B") : SKColors.White);
                    theme.TooltipTextPaint = new SolidColorPaint(Zero());
                    theme.TooltipTextSize = 13;
                    theme.LegendTextPaint = new SolidColorPaint(Labels());
                    theme.LegendTextSize = 13;
                })
                .HasRuleForChart(chart =>
                {
                    // values are read, not watched
                    chart.AnimationsSpeed = TimeSpan.Zero;

                    // a frame around a plot that has axes; a sparkline (no visible axis) stays bare
                    if (chart is ICartesianChartView cartesian &&
                        (HasVisible(cartesian.XAxes) || HasVisible(cartesian.YAxes)))
                        cartesian.DrawMarginFrame = new DrawMarginFrame { Stroke = new SolidColorPaint(Frame(), 1) };
                })
                .HasRuleForAxes(axis =>
                {
                    axis.TextSize = 13;
                    axis.NameTextSize = 13;
                    axis.LabelsPaint = new SolidColorPaint(Labels());
                    axis.NamePaint = new SolidColorPaint(Labels());
                    axis.ShowSeparatorLines = true;
                    axis.SeparatorsPaint = new SolidColorPaint(Grid(), 1);

                    if (axis is ICartesianAxis cartesian)
                    {
                        cartesian.SubseparatorsPaint = new SolidColorPaint(Subgrid(), 1);
                        // a line at zero on a numeric Y axis; categories have no zero, and an X axis is often an
                        // index whose zero is the first category
                        cartesian.ZeroPaint = cartesian.Orientation == AxisOrientation.Y && axis.Labels is null
                            ? new SolidColorPaint(Zero(), 2)
                            : null;
                        cartesian.TicksPaint = new SolidColorPaint(Frame(), 1);
                        cartesian.SubticksPaint = new SolidColorPaint(Frame(), 1);
                    }
                })
                .HasRuleForLineSeries(line =>
                {
                    var color = theme.GetSeriesColor(line).AsSKColor();
                    line.Stroke = new SolidColorPaint(color, 2);
                    line.Fill = null;
                    line.LineSmoothness = 0;
                    line.GeometrySize = 7;
                    line.GeometryStroke = new SolidColorPaint(color, 2);
                    line.GeometryFill = new SolidColorPaint(Surface());
                })
                .HasRuleForStepLineSeries(line =>
                {
                    var color = theme.GetSeriesColor(line).AsSKColor();
                    line.Stroke = new SolidColorPaint(color, 2);
                    line.Fill = null;
                    line.GeometrySize = 7;
                    line.GeometryStroke = new SolidColorPaint(color, 2);
                    line.GeometryFill = new SolidColorPaint(Surface());
                })
                .HasRuleForBarSeries(bar =>
                {
                    bar.Rx = 0;
                    bar.Ry = 0;
                    bar.MaxBarWidth = 40;
                })
                .HasRuleForStackedBarSeries(bar => bar.Stroke = new SolidColorPaint(Surface(), 1))
                .HasRuleForScatterSeries(scatter =>
                {
                    var color = theme.GetSeriesColor(scatter).AsSKColor();
                    scatter.Fill = new SolidColorPaint(color.WithAlpha(150));
                    scatter.Stroke = new SolidColorPaint(color, 1);
                })
                .HasRuleForPieSeries(pie => pie.Stroke = new SolidColorPaint(Surface(), 1))
                .HasRuleForGaugeSeries(gauge => gauge.CornerRadius = 0)
                .HasRuleForFinancialSeries(financial => UpDown(financial, "#009E73", "#D55E00", 1));

            _ = theme.HasRuleForPolarLineSeries(line =>
            {
                var color = theme.GetSeriesColor(line).AsSKColor();
                line.Stroke = new SolidColorPaint(color, 2);
                line.Fill = null;
                line.LineSmoothness = 0;
                line.GeometrySize = 7;
                line.GeometryStroke = new SolidColorPaint(color, 2);
                line.GeometryFill = new SolidColorPaint(Surface());
            });
            // viridis: even steps of lightness, readable in gray and by color blind readers
            Reach(theme, Surface, Zero, Grid, () => ["#440154", "#3B528B", "#21918C", "#5EC962", "#FDE725"]);

            themeSettings?.Invoke(theme);
        }, requestedTheme);
    }

    /// <summary>
    /// Adds the futuristic feeling. Use it for showcase dashboards, live displays and presentations: a deep navy
    /// surface, lines and points that glow in their own color, fills that fade to the surface, rounded bars with a
    /// gradient. Its light variant keeps the gradients and trades the glow for a soft shadow.
    /// </summary>
    /// <param name="settings">The settings.</param>
    /// <param name="themeSettings">Rules of your own, they run after the feeling's.</param>
    /// <param name="requestedTheme">Light, dark, or <see cref="LvcThemeKind.Unknown"/> to follow the app.</param>
    /// <returns>The current LiveCharts settings.</returns>
    public static LiveChartsSettings AddFuturisticTheme(
        this LiveChartsSettings settings,
        Action<Theme>? themeSettings = null,
        LvcThemeKind requestedTheme = LvcThemeKind.Unknown)
    {
        return settings.AddDefaultTheme(theme =>
        {
            // neon: cyan, hot pink, violet, mint and amber, deeper in the light variant
            var light = new[] { "#0891B2", "#DB2777", "#7C3AED", "#059669", "#D97706", "#2563EB", "#EA580C", "#C026D3" };
            var dark = new[] { "#22D3EE", "#F472B6", "#A78BFA", "#34D399", "#FBBF24", "#60A5FA", "#FB923C", "#E879F9" };

            SKColor Surface() => theme.IsDark ? SKColor.Parse("#0B1020") : SKColors.White;
            SKColor Labels() => theme.IsDark ? SKColor.Parse("#8B93B8") : SKColor.Parse("#64748B");
            SKColor Names() => theme.IsDark ? SKColor.Parse("#C9CFEA") : SKColor.Parse("#334155");
            SKColor Grid() => theme.IsDark ? SKColor.Parse("#1B2341") : SKColor.Parse("#EEF0F6");

            // the glow of the dark variant (a drop shadow of the paint's own color, centered), a soft shadow in the
            // light one
            void Light(SolidColorPaint paint, float radius) =>
                paint.ImageFilter = theme.IsDark
                    ? new DropShadow(0, 0, radius, radius, paint.Color)
                    : new DropShadow(radius * 0.3f, radius * 0.3f, radius * 0.6f, radius * 0.6f, new SKColor(15, 23, 42, 40));

            _ = theme
                .OnInitialized(() =>
                {
                    theme.Colors = Palette(theme.IsDark ? dark : light);
                    Background(theme, Surface());
                    theme.TooltipBackgroundPaint = new SolidColorPaint(theme.IsDark ? SKColor.Parse("#151C35") : SKColors.White)
                    {
                        ImageFilter = new DropShadow(0, 6, 16, 16, theme.IsDark ? new(0, 0, 0, 200) : new(15, 23, 42, 45))
                    };
                    theme.TooltipTextPaint = new SolidColorPaint(theme.IsDark ? SKColor.Parse("#E6E9F8") : SKColor.Parse("#0F172A"));
                    theme.TooltipTextSize = 14;
                    theme.LegendTextPaint = new SolidColorPaint(Names());
                    theme.LegendTextSize = 14;
                })
                .HasRuleForAxes(axis =>
                {
                    axis.TextSize = 13;
                    axis.NameTextSize = 13;
                    axis.LabelsPaint = new SolidColorPaint(Labels());
                    axis.NamePaint = new SolidColorPaint(Names());
                    axis.SeparatorsPaint = ValueAxisOnly(axis, new SolidColorPaint(Grid(), 1));
                })
                .HasRuleForLineSeries(line =>
                {
                    var color = theme.GetSeriesColor(line).AsSKColor();
                    var stroke = new SolidColorPaint(color, 3);
                    Light(stroke, 8);
                    line.Stroke = stroke;
                    line.Fill = Fade(color, theme.IsDark ? (byte)110 : (byte)70);
                    line.GeometrySize = 9;
                    line.GeometryFill = new SolidColorPaint(Surface());
                    var marker = new SolidColorPaint(color, 3);
                    Light(marker, 6);
                    line.GeometryStroke = marker;
                })
                .HasRuleForStepLineSeries(line =>
                {
                    var color = theme.GetSeriesColor(line).AsSKColor();
                    var stroke = new SolidColorPaint(color, 3);
                    Light(stroke, 8);
                    line.Stroke = stroke;
                    line.Fill = Fade(color, theme.IsDark ? (byte)110 : (byte)70);
                    line.GeometrySize = 9;
                    line.GeometryFill = new SolidColorPaint(Surface());
                    line.GeometryStroke = new SolidColorPaint(color, 3);
                })
                .HasRuleForBarSeries(bar =>
                {
                    var color = theme.GetSeriesColor(bar).AsSKColor();
                    bar.Fill = Shade(color);
                    bar.Rx = 6;
                    bar.Ry = 6;
                    bar.MaxBarWidth = 36;
                })
                .HasRuleForStackedBarSeries(bar =>
                {
                    var color = theme.GetSeriesColor(bar).AsSKColor();
                    bar.Fill = Shade(color);
                    bar.Stroke = new SolidColorPaint(Surface(), 2);
                })
                .HasRuleForStackedLineSeries(area =>
                {
                    var color = theme.GetSeriesColor(area).AsSKColor();
                    area.Fill = Shade(color);
                    area.Stroke = new SolidColorPaint(Surface(), 2);
                })
                .HasRuleForScatterSeries(scatter =>
                {
                    var color = theme.GetSeriesColor(scatter).AsSKColor();
                    var fill = new SolidColorPaint(color.WithAlpha(210));
                    Light(fill, 6);
                    scatter.Fill = fill;
                })
                .HasRuleForPieSeries(pie =>
                {
                    var color = theme.GetSeriesColor(pie).AsSKColor();
                    var fill = new SolidColorPaint(color);
                    Light(fill, 10);
                    pie.Fill = fill;
                    pie.Stroke = new SolidColorPaint(Surface(), 3);
                    pie.CornerRadius = 6;
                })
                .HasRuleForGaugeSeries(gauge =>
                {
                    var color = theme.GetSeriesColor(gauge).AsSKColor();
                    var fill = new SolidColorPaint(color);
                    Light(fill, 10);
                    gauge.Fill = fill;
                    gauge.CornerRadius = 12;
                })
                .HasRuleForGaugeFillSeries(fill => fill.Fill = new SolidColorPaint(Grid()))
                .HasRuleForFinancialSeries(financial => UpDown(financial, "#00BFA5", "#FF4081", 2));

            _ = theme.HasRuleForPolarLineSeries(line =>
            {
                var color = theme.GetSeriesColor(line).AsSKColor();
                var stroke = new SolidColorPaint(color, 3);
                Light(stroke, 8);
                line.Stroke = stroke;
                line.Fill = new SolidColorPaint(color.WithAlpha(theme.IsDark ? (byte)60 : (byte)40));
                line.GeometrySize = 9;
                line.GeometryFill = new SolidColorPaint(Surface());
                line.GeometryStroke = new SolidColorPaint(color, 3);
            });
            Reach(theme, Surface, Names, Grid, () => theme.IsDark
                ? ["#1B2341", "#0E7490", "#22D3EE", "#F472B6"]
                : ["#ECFEFF", "#22D3EE", "#0891B2", "#DB2777"]);

            themeSettings?.Invoke(theme);
        }, requestedTheme);
    }

    /// <summary>
    /// Adds the editorial feeling. Use it for reports, articles and data stories: the look of a chart in a
    /// newspaper, flat marks, a light horizontal grid and nothing else, no axis lines or ticks, larger labels,
    /// lines without markers or fills, and short animations.
    /// </summary>
    /// <param name="settings">The settings.</param>
    /// <param name="themeSettings">Rules of your own, they run after the feeling's.</param>
    /// <param name="requestedTheme">Light, dark, or <see cref="LvcThemeKind.Unknown"/> to follow the app.</param>
    /// <returns>The current LiveCharts settings.</returns>
    public static LiveChartsSettings AddEditorialTheme(
        this LiveChartsSettings settings,
        Action<Theme>? themeSettings = null,
        LvcThemeKind requestedTheme = LvcThemeKind.Unknown)
    {
        return settings.AddDefaultTheme(theme =>
        {
            // printed ink: navy first, then brick, ochre, sage, plum, steel blue and a gray
            var light = new[] { "#1F4E79", "#C8553D", "#E0A458", "#4F7C6B", "#8C6BB1", "#5E9FD8", "#7A7A7A" };
            var dark = new[] { "#6FA8DC", "#E07A5F", "#F2CC8F", "#81B29A", "#B39DDB", "#9CC5EB", "#B0B0B0" };

            SKColor Surface() => theme.IsDark ? SKColor.Parse("#141414") : SKColors.White;
            SKColor Labels() => theme.IsDark ? SKColor.Parse("#B4B4B4") : SKColor.Parse("#505050");
            SKColor Ink() => theme.IsDark ? SKColor.Parse("#F0F0F0") : SKColor.Parse("#121212");
            SKColor Grid() => theme.IsDark ? SKColor.Parse("#3A3A3A") : SKColor.Parse("#CBCBCB");

            _ = theme
                .OnInitialized(() =>
                {
                    theme.Colors = Palette(theme.IsDark ? dark : light);
                    Background(theme, Surface());
                    theme.TooltipBackgroundPaint = new SolidColorPaint(theme.IsDark ? SKColor.Parse("#262626") : SKColor.Parse("#FFFFFF"))
                    {
                        ImageFilter = new DropShadow(0, 1, 3, 3, theme.IsDark ? new(0, 0, 0, 180) : new(0, 0, 0, 60))
                    };
                    theme.TooltipTextPaint = new SolidColorPaint(Ink());
                    theme.TooltipTextSize = 15;
                    theme.LegendTextPaint = new SolidColorPaint(Ink());
                    theme.LegendTextSize = 15;
                })
                .HasRuleForChart(chart => chart.AnimationsSpeed = TimeSpan.FromMilliseconds(300))
                .HasRuleForAxes(axis =>
                {
                    axis.TextSize = 15;
                    axis.NameTextSize = 15;
                    axis.LabelsPaint = new SolidColorPaint(Labels());
                    axis.NamePaint = new SolidColorPaint(Ink());
                    axis.SeparatorsPaint = ValueAxisOnly(axis, new SolidColorPaint(Grid(), 1));

                    // the value axis carries the grid, nothing else draws a line
                    if (axis is ICartesianAxis cartesian)
                    {
                        cartesian.TicksPaint = null;
                        cartesian.ZeroPaint = null;
                    }
                })
                .HasRuleForLineSeries(line =>
                {
                    var color = theme.GetSeriesColor(line).AsSKColor();
                    line.Stroke = new SolidColorPaint(color, 3);
                    line.Fill = null;
                    line.LineSmoothness = 0;
                    line.GeometrySize = 0;
                    line.GeometryFill = null;
                    line.GeometryStroke = null;
                })
                .HasRuleForStepLineSeries(line =>
                {
                    var color = theme.GetSeriesColor(line).AsSKColor();
                    line.Stroke = new SolidColorPaint(color, 3);
                    line.Fill = null;
                    line.GeometrySize = 0;
                    line.GeometryFill = null;
                    line.GeometryStroke = null;
                })
                .HasRuleForBarSeries(bar =>
                {
                    bar.Rx = 0;
                    bar.Ry = 0;
                    bar.MaxBarWidth = 44;
                })
                .HasRuleForStackedBarSeries(bar => bar.Stroke = new SolidColorPaint(Surface(), 1))
                .HasRuleForStackedLineSeries(area => area.Stroke = new SolidColorPaint(Surface(), 1))
                .HasRuleForPieSeries(pie => pie.Stroke = new SolidColorPaint(Surface(), 2))
                .HasRuleForGaugeSeries(gauge => gauge.CornerRadius = 0)
                .HasRuleForFinancialSeries(financial =>
                    UpDown(financial, theme.IsDark ? "#4CAF50" : "#2E7D32", theme.IsDark ? "#EF5350" : "#C62828", 1));

            _ = theme.HasRuleForPolarLineSeries(line =>
            {
                var color = theme.GetSeriesColor(line).AsSKColor();
                line.Stroke = new SolidColorPaint(color, 3);
                line.Fill = null;
                line.LineSmoothness = 0;
                line.GeometrySize = 0;
                line.GeometryFill = null;
                line.GeometryStroke = null;
            });
            Reach(theme, Surface, Ink, Grid, () => theme.IsDark
                ? ["#23303D", "#4A7AA8", "#9CC5EB"]
                : ["#E8EEF4", "#6E95BD", "#1F4E79"]);

            themeSettings?.Invoke(theme);
        }, requestedTheme);
    }

    /// <summary>
    /// Adds the playful feeling. Use it for consumer, fitness, education and kids' apps: thick smooth lines with
    /// big round points, pill shaped bars, a dotted grid, fills that fade, larger text, and animations that
    /// overshoot a little before they settle.
    /// </summary>
    /// <param name="settings">The settings.</param>
    /// <param name="themeSettings">Rules of your own, they run after the feeling's.</param>
    /// <param name="requestedTheme">Light, dark, or <see cref="LvcThemeKind.Unknown"/> to follow the app.</param>
    /// <returns>The current LiveCharts settings.</returns>
    public static LiveChartsSettings AddPlayfulTheme(
        this LiveChartsSettings settings,
        Action<Theme>? themeSettings = null,
        LvcThemeKind requestedTheme = LvcThemeKind.Unknown)
    {
        return settings.AddDefaultTheme(theme =>
        {
            // candy: coral, turquoise, sunflower, grape, pink, green, blue and orange
            var light = new[] { "#FF6B6B", "#4ECDC4", "#FFC93C", "#845EF7", "#F06595", "#51CF66", "#339AF0", "#FF922B" };
            var dark = new[] { "#FF8787", "#63E6BE", "#FFD43B", "#9775FA", "#F783AC", "#69DB7C", "#4DABF7", "#FFA94D" };

            SKColor Surface() => theme.IsDark ? SKColor.Parse("#1C1830") : SKColors.White;
            SKColor Labels() => theme.IsDark ? SKColor.Parse("#A9A3C7") : SKColor.Parse("#6B6485");
            SKColor Names() => theme.IsDark ? SKColor.Parse("#E4E0F7") : SKColor.Parse("#2E2A44");
            SKColor Grid() => theme.IsDark ? SKColor.Parse("#3A3456") : SKColor.Parse("#D9D5EA");

            _ = theme
                .OnInitialized(() =>
                {
                    theme.Colors = Palette(theme.IsDark ? dark : light);
                    Background(theme, Surface());
                    theme.TooltipBackgroundPaint = new SolidColorPaint(theme.IsDark ? SKColor.Parse("#2A2545") : SKColors.White)
                    {
                        ImageFilter = new DropShadow(0, 6, 18, 18, theme.IsDark ? new(0, 0, 0, 180) : new(46, 42, 68, 50))
                    };
                    theme.TooltipTextPaint = new SolidColorPaint(Names());
                    theme.TooltipTextSize = 16;
                    theme.LegendTextPaint = new SolidColorPaint(Names());
                    theme.LegendTextSize = 16;
                })
                .HasRuleForChart(chart =>
                {
                    chart.AnimationsSpeed = TimeSpan.FromMilliseconds(700);
                    chart.EasingFunction = EasingFunctions.BackOut;
                })
                .HasRuleForAxes(axis =>
                {
                    axis.TextSize = 15;
                    axis.NameTextSize = 15;
                    axis.LabelsPaint = new SolidColorPaint(Labels());
                    axis.NamePaint = new SolidColorPaint(Names());

                    // a dotted grid: round dots, two pixels apart from the next
                    axis.SeparatorsPaint = ValueAxisOnly(axis, new SolidColorPaint(Grid(), 2)
                    {
                        StrokeCap = SKStrokeCap.Round,
                        PathEffect = new DashEffect([0.1f, 7])
                    });
                })
                .HasRuleForLineSeries(line =>
                {
                    var color = theme.GetSeriesColor(line).AsSKColor();
                    line.Stroke = new SolidColorPaint(color, 5) { StrokeCap = SKStrokeCap.Round, StrokeJoin = SKStrokeJoin.Round };
                    line.Fill = Fade(color, 90);
                    line.LineSmoothness = 1;
                    line.GeometrySize = 14;
                    line.GeometryFill = new SolidColorPaint(Surface());
                    line.GeometryStroke = new SolidColorPaint(color, 4);
                })
                .HasRuleForStepLineSeries(line =>
                {
                    var color = theme.GetSeriesColor(line).AsSKColor();
                    line.Stroke = new SolidColorPaint(color, 5) { StrokeCap = SKStrokeCap.Round, StrokeJoin = SKStrokeJoin.Round };
                    line.Fill = Fade(color, 90);
                    line.GeometrySize = 14;
                    line.GeometryFill = new SolidColorPaint(Surface());
                    line.GeometryStroke = new SolidColorPaint(color, 4);
                })
                .HasRuleForBarSeries(bar =>
                {
                    // as round as the bar is wide: pills
                    bar.Rx = 100;
                    bar.Ry = 100;
                    bar.MaxBarWidth = 28;
                    bar.Padding = 6;
                })
                .HasRuleForStackedBarSeries(bar => bar.Stroke = new SolidColorPaint(Surface(), 3))
                .HasRuleForStackedLineSeries(area => area.Stroke = new SolidColorPaint(Surface(), 3))
                .HasRuleForStackedStepLineSeries(area => area.Stroke = new SolidColorPaint(Surface(), 3))
                .HasRuleForScatterSeries(scatter =>
                {
                    var color = theme.GetSeriesColor(scatter).AsSKColor();
                    scatter.Fill = new SolidColorPaint(color.WithAlpha(220));
                    scatter.Stroke = new SolidColorPaint(Surface(), 2);
                })
                .HasRuleForPieSeries(pie =>
                {
                    pie.Stroke = new SolidColorPaint(Surface(), 5);
                    pie.CornerRadius = 14;
                })
                .HasRuleForGaugeSeries(gauge => gauge.CornerRadius = 100)
                .HasRuleForGaugeFillSeries(fill => fill.Fill = new SolidColorPaint(Grid().WithAlpha(120)))
                .HasRuleForFinancialSeries(financial => UpDown(financial, "#22C55E", "#F43F5E", 2));

            _ = theme.HasRuleForPolarLineSeries(line =>
            {
                var color = theme.GetSeriesColor(line).AsSKColor();
                line.Stroke = new SolidColorPaint(color, 5) { StrokeCap = SKStrokeCap.Round, StrokeJoin = SKStrokeJoin.Round };
                line.Fill = new SolidColorPaint(color.WithAlpha(60));
                line.LineSmoothness = 1;
                line.GeometrySize = 14;
                line.GeometryFill = new SolidColorPaint(Surface());
                line.GeometryStroke = new SolidColorPaint(color, 4);
            });
            Reach(theme, Surface, Names, Grid, () => theme.IsDark
                ? ["#2E2848", "#9775FA", "#FF8787", "#FFD43B"]
                : ["#FFF3BF", "#FFC93C", "#FF6B6B", "#845EF7"]);

            themeSettings?.Invoke(theme);
        }, requestedTheme);
    }

    /// <summary>
    /// Adds the terminal feeling. Use it for trading, real-time monitoring and instruments: dark first, a faint
    /// grid on both axes, a crosshair, thin lines, square bars, small monospaced labels, and no animations, values
    /// change the moment the data does.
    /// </summary>
    /// <param name="settings">The settings.</param>
    /// <param name="themeSettings">Rules of your own, they run after the feeling's.</param>
    /// <param name="requestedTheme">Light, dark, or <see cref="LvcThemeKind.Unknown"/> to follow the app.</param>
    /// <returns>The current LiveCharts settings.</returns>
    public static LiveChartsSettings AddTerminalTheme(
        this LiveChartsSettings settings,
        Action<Theme>? themeSettings = null,
        LvcThemeKind requestedTheme = LvcThemeKind.Unknown)
    {
        return settings.AddDefaultTheme(theme =>
        {
            // the channels of an oscilloscope: yellow, cyan, magenta, green, orange, blue; phosphor bright in dark
            var light = new[] { "#C79100", "#0097A7", "#D81B60", "#43A047", "#E65100", "#2962FF", "#AA00FF", "#00897B" };
            var dark = new[] { "#FFD600", "#00E5FF", "#FF4081", "#76FF03", "#FF9100", "#448AFF", "#E040FB", "#1DE9B6" };

            SKColor Surface() => theme.IsDark ? SKColor.Parse("#0A0A0A") : SKColors.White;
            SKColor Labels() => theme.IsDark ? SKColor.Parse("#8C8C8C") : SKColor.Parse("#5C5C5C");
            SKColor Ink() => theme.IsDark ? SKColor.Parse("#E6E6E6") : SKColor.Parse("#141414");
            SKColor Grid() => theme.IsDark ? SKColor.Parse("#1E1E1E") : SKColor.Parse("#EDEDED");
            SKColor Cross() => theme.IsDark ? SKColor.Parse("#6E6E6E") : SKColor.Parse("#9E9E9E");

            SolidColorPaint Text(SKColor color) => new(color) { SKTypeface = Mono() };

            _ = theme
                .OnInitialized(() =>
                {
                    theme.Colors = Palette(theme.IsDark ? dark : light);
                    Background(theme, Surface());
                    theme.TooltipBackgroundPaint = new SolidColorPaint(theme.IsDark ? SKColor.Parse("#161616") : SKColor.Parse("#FAFAFA"));
                    theme.TooltipTextPaint = Text(Ink());
                    theme.TooltipTextSize = 12;
                    theme.LegendTextPaint = Text(Labels());
                    theme.LegendTextSize = 12;
                })
                // data updates are drawn at once
                .HasRuleForChart(chart => chart.AnimationsSpeed = TimeSpan.Zero)
                .HasRuleForAxes(axis =>
                {
                    axis.TextSize = 11;
                    axis.NameTextSize = 11;
                    axis.LabelsPaint = Text(Labels());
                    axis.NamePaint = Text(Labels());
                    axis.ShowSeparatorLines = true;
                    axis.SeparatorsPaint = new SolidColorPaint(Grid(), 1);

                    if (axis is ICartesianAxis cartesian)
                    {
                        cartesian.CrosshairPaint = new SolidColorPaint(Cross(), 1) { PathEffect = new DashEffect([4, 4]) };
                        cartesian.CrosshairLabelsPaint = Text(Surface());
                        cartesian.CrosshairLabelsBackground = Cross().AsLvcColor();
                        cartesian.CrosshairSnapEnabled = true;
                    }
                })
                .HasRuleForLineSeries(line =>
                {
                    var color = theme.GetSeriesColor(line).AsSKColor();
                    line.Stroke = new SolidColorPaint(color, 1.5f);
                    line.Fill = null;
                    line.LineSmoothness = 0;
                    line.GeometrySize = 0;
                    line.GeometryFill = null;
                    line.GeometryStroke = null;
                })
                .HasRuleForStepLineSeries(line =>
                {
                    var color = theme.GetSeriesColor(line).AsSKColor();
                    line.Stroke = new SolidColorPaint(color, 1.5f);
                    line.Fill = null;
                    line.GeometrySize = 0;
                    line.GeometryFill = null;
                    line.GeometryStroke = null;
                })
                .HasRuleForBarSeries(bar =>
                {
                    bar.Rx = 0;
                    bar.Ry = 0;
                    bar.MaxBarWidth = 24;
                    bar.Padding = 2;
                })
                .HasRuleForStackedBarSeries(bar => bar.Stroke = new SolidColorPaint(Surface(), 1))
                .HasRuleForScatterSeries(scatter =>
                {
                    var color = theme.GetSeriesColor(scatter).AsSKColor();
                    scatter.Fill = new SolidColorPaint(color.WithAlpha(200));
                    scatter.Stroke = null;
                })
                .HasRuleForPieSeries(pie => pie.Stroke = new SolidColorPaint(Surface(), 1))
                .HasRuleForGaugeSeries(gauge => gauge.CornerRadius = 0)
                .HasRuleForFinancialSeries(financial => UpDown(financial, "#26A69A", "#EF5350", 1))
                .HasRuleFor<DrawnLabelVisual>(label => label.Paint = Text(Ink()));

            _ = theme.HasRuleForPolarLineSeries(line =>
            {
                var color = theme.GetSeriesColor(line).AsSKColor();
                line.Stroke = new SolidColorPaint(color, 1.5f);
                line.Fill = null;
                line.LineSmoothness = 0;
                line.GeometrySize = 0;
                line.GeometryFill = null;
                line.GeometryStroke = null;
            });
            Reach(theme, Surface, Ink, Grid, () => theme.IsDark
                ? ["#1E1E1E", "#7A6500", "#FFD600"]
                : ["#FFF8D6", "#FFD600", "#C79100"]);

            themeSettings?.Invoke(theme);
        }, requestedTheme);
    }

    /// <summary>
    /// Adds the vintage feeling. Use it for storytelling, history, culture and editorial features: the look of an old
    /// print, cream paper, earth tones, serif labels, straight lines with small inked points, flat bars with an ink
    /// edge, and calm animations.
    /// </summary>
    /// <param name="settings">The settings.</param>
    /// <param name="themeSettings">Rules of your own, they run after the feeling's.</param>
    /// <param name="requestedTheme">Light, dark, or <see cref="LvcThemeKind.Unknown"/> to follow the app.</param>
    /// <returns>The current LiveCharts settings.</returns>
    public static LiveChartsSettings AddVintageTheme(
        this LiveChartsSettings settings,
        Action<Theme>? themeSettings = null,
        LvcThemeKind requestedTheme = LvcThemeKind.Unknown)
    {
        return settings.AddDefaultTheme(theme =>
        {
            // earth tones of an old print: rust, teal ink, mustard, olive, plum, sienna, slate blue and taupe
            var light = new[] { "#9C3D2A", "#2F6266", "#A87A1E", "#5F6F35", "#6E4A6E", "#8A5A3C", "#3F5A78", "#7A6C55" };
            var dark = new[] { "#E0896B", "#7DB8B8", "#E3BE6A", "#AFC07E", "#C49BC4", "#D9A57E", "#94B1CF", "#C2B49A" };

            SKColor Surface() => theme.IsDark ? SKColor.Parse("#2A2521") : SKColor.Parse("#F4EDDF");
            SKColor Labels() => theme.IsDark ? SKColor.Parse("#B8AA96") : SKColor.Parse("#6B5D4F");
            SKColor Ink() => theme.IsDark ? SKColor.Parse("#EDE3D3") : SKColor.Parse("#3B3026");
            SKColor Grid() => theme.IsDark ? SKColor.Parse("#423A33") : SKColor.Parse("#DDD0BA");

            SolidColorPaint Text(SKColor color) => new(color) { SKTypeface = Serif() };

            // the edge of a mark, the color a little darker, as if inked
            SolidColorPaint Edge(SKColor color, float width)
            {
                color.ToHsl(out var h, out var sat, out var l);
                return new(SKColor.FromHsl(h, sat, Math.Max(0, l - 15)), width);
            }

            _ = theme
                .OnInitialized(() =>
                {
                    theme.Colors = Palette(theme.IsDark ? dark : light);
                    Background(theme, Surface());
                    theme.TooltipBackgroundPaint = new SolidColorPaint(theme.IsDark ? SKColor.Parse("#38312B") : SKColor.Parse("#FBF7EE"))
                    {
                        ImageFilter = new DropShadow(0, 2, 6, 6, theme.IsDark ? new(0, 0, 0, 160) : new(59, 48, 38, 50))
                    };
                    theme.TooltipTextPaint = Text(Ink());
                    theme.TooltipTextSize = 15;
                    theme.LegendTextPaint = Text(Ink());
                    theme.LegendTextSize = 15;
                })
                .HasRuleForChart(chart =>
                {
                    chart.AnimationsSpeed = TimeSpan.FromMilliseconds(600);
                    chart.EasingFunction = EasingFunctions.SinInOut;
                })
                .HasRuleForAxes(axis =>
                {
                    axis.TextSize = 14;
                    axis.NameTextSize = 15;
                    axis.LabelsPaint = Text(Labels());
                    axis.NamePaint = Text(Ink());
                    axis.SeparatorsPaint = ValueAxisOnly(axis, new SolidColorPaint(Grid(), 1));

                    if (axis is ICartesianAxis cartesian)
                    {
                        cartesian.TicksPaint = null;
                        cartesian.ZeroPaint = null;
                    }
                })
                .HasRuleForLineSeries(line =>
                {
                    var color = theme.GetSeriesColor(line).AsSKColor();
                    line.Stroke = new SolidColorPaint(color, 2.5f);
                    line.Fill = null;
                    line.LineSmoothness = 0;
                    line.GeometrySize = 8;
                    line.GeometryFill = new SolidColorPaint(color);
                    line.GeometryStroke = new SolidColorPaint(Surface(), 2);
                })
                .HasRuleForStepLineSeries(line =>
                {
                    var color = theme.GetSeriesColor(line).AsSKColor();
                    line.Stroke = new SolidColorPaint(color, 2.5f);
                    line.Fill = null;
                    line.GeometrySize = 8;
                    line.GeometryFill = new SolidColorPaint(color);
                    line.GeometryStroke = new SolidColorPaint(Surface(), 2);
                })
                .HasRuleForPolarLineSeries(line =>
                {
                    var color = theme.GetSeriesColor(line).AsSKColor();
                    line.Stroke = new SolidColorPaint(color, 2.5f);
                    line.Fill = new SolidColorPaint(color.WithAlpha(35));
                    line.LineSmoothness = 0;
                    line.GeometrySize = 8;
                    line.GeometryFill = new SolidColorPaint(color);
                    line.GeometryStroke = new SolidColorPaint(Surface(), 2);
                })
                .HasRuleForBarSeries(bar =>
                {
                    var color = theme.GetSeriesColor(bar).AsSKColor();
                    bar.Stroke = Edge(color, 1.5f);
                    bar.Rx = 0;
                    bar.Ry = 0;
                    bar.MaxBarWidth = 40;
                })
                .HasRuleForStackedBarSeries(bar => bar.Stroke = new SolidColorPaint(Surface(), 1.5f))
                .HasRuleForStackedLineSeries(area => area.Stroke = new SolidColorPaint(Surface(), 1.5f))
                .HasRuleForStackedStepLineSeries(area => area.Stroke = new SolidColorPaint(Surface(), 1.5f))
                .HasRuleForScatterSeries(scatter =>
                {
                    var color = theme.GetSeriesColor(scatter).AsSKColor();
                    scatter.Fill = new SolidColorPaint(color.WithAlpha(190));
                    scatter.Stroke = Edge(color, 1);
                })
                .HasRuleForPieSeries(pie =>
                {
                    pie.Stroke = new SolidColorPaint(Surface(), 2);
                    pie.CornerRadius = 0;
                })
                .HasRuleForGaugeSeries(gauge => gauge.CornerRadius = 0)
                .HasRuleForGaugeFillSeries(fill => fill.Fill = new SolidColorPaint(Grid()))
                .HasRuleForFinancialSeries(financial =>
                    UpDown(financial, theme.IsDark ? "#AFC07E" : "#5F6F35", theme.IsDark ? "#E0896B" : "#9C3D2A", 1.5f))
                .HasRuleFor<DrawnLabelVisual>(label => label.Paint = Text(Ink()));

            Reach(theme, Surface, Ink, Grid, () => theme.IsDark
                ? ["#3E3731", "#9C5A35", "#E8B07A"]
                : ["#EFE3C8", "#C98B4E", "#7A2E1F"]);

            themeSettings?.Invoke(theme);
        }, requestedTheme);
    }

    /// <summary>
    /// Adds the industrial feeling. Use it for HMI, SCADA, operator and process screens: a gray surface, muted
    /// dark series so that bright color is left for alarms, a plain grid on both axes, a frame around the plot,
    /// thin lines without markers, square bars, compact labels, and no animations.
    /// </summary>
    /// <param name="settings">The settings.</param>
    /// <param name="themeSettings">Rules of your own, they run after the feeling's.</param>
    /// <param name="requestedTheme">Light, dark, or <see cref="LvcThemeKind.Unknown"/> to follow the app.</param>
    /// <returns>The current LiveCharts settings.</returns>
    public static LiveChartsSettings AddIndustrialTheme(
        this LiveChartsSettings settings,
        Action<Theme>? themeSettings = null,
        LvcThemeKind requestedTheme = LvcThemeKind.Unknown)
    {
        return settings.AddDefaultTheme(theme =>
        {
            // "gray is good" (ISA-101): dark blue, dark green, graphite, muted violet, ochre, petrol; no red, no
            // bright yellow, those mean an alarm
            var light = new[] { "#1F4E8C", "#2E6B3A", "#4A4A4A", "#5B4A8A", "#7A6420", "#2B6F77", "#6E6E6E", "#3D3D7A" };
            var dark = new[] { "#7FA7D9", "#7DB88A", "#B4B4B4", "#A898D0", "#CDB46A", "#73B5BD", "#8C8C8C", "#9090D0" };

            SKColor Surface() => theme.IsDark ? SKColor.Parse("#2B2E33") : SKColor.Parse("#DCDDDF");
            SKColor Labels() => theme.IsDark ? SKColor.Parse("#B5B9C0") : SKColor.Parse("#3A3D42");
            SKColor Ink() => theme.IsDark ? SKColor.Parse("#E8EAED") : SKColor.Parse("#1A1C1F");
            SKColor Grid() => theme.IsDark ? SKColor.Parse("#3D4148") : SKColor.Parse("#C4C6CA");
            SKColor Frame() => theme.IsDark ? SKColor.Parse("#5A5F67") : SKColor.Parse("#8D9096");

            _ = theme
                .OnInitialized(() =>
                {
                    theme.Colors = Palette(theme.IsDark ? dark : light);
                    Background(theme, Surface());
                    theme.TooltipBackgroundPaint = new SolidColorPaint(theme.IsDark ? SKColor.Parse("#383C42") : SKColor.Parse("#F0F1F2"));
                    theme.TooltipTextPaint = new SolidColorPaint(Ink());
                    theme.TooltipTextSize = 12;
                    theme.LegendTextPaint = new SolidColorPaint(Labels());
                    theme.LegendTextSize = 12;
                })
                .HasRuleForChart(chart =>
                {
                    // the screen shows the process as it is now
                    chart.AnimationsSpeed = TimeSpan.Zero;

                    if (chart is ICartesianChartView cartesian &&
                        (HasVisible(cartesian.XAxes) || HasVisible(cartesian.YAxes)))
                        cartesian.DrawMarginFrame = new DrawMarginFrame { Stroke = new SolidColorPaint(Frame(), 1) };
                })
                .HasRuleForAxes(axis =>
                {
                    axis.TextSize = 12;
                    axis.NameTextSize = 12;
                    axis.LabelsPaint = new SolidColorPaint(Labels());
                    axis.NamePaint = new SolidColorPaint(Labels());
                    axis.ShowSeparatorLines = true;
                    axis.SeparatorsPaint = new SolidColorPaint(Grid(), 1);
                })
                .HasRuleForLineSeries(line =>
                {
                    var color = theme.GetSeriesColor(line).AsSKColor();
                    line.Stroke = new SolidColorPaint(color, 2);
                    line.Fill = null;
                    line.LineSmoothness = 0;
                    line.GeometrySize = 0;
                    line.GeometryFill = null;
                    line.GeometryStroke = null;
                })
                .HasRuleForStepLineSeries(line =>
                {
                    var color = theme.GetSeriesColor(line).AsSKColor();
                    line.Stroke = new SolidColorPaint(color, 2);
                    line.Fill = null;
                    line.GeometrySize = 0;
                    line.GeometryFill = null;
                    line.GeometryStroke = null;
                })
                .HasRuleForPolarLineSeries(line =>
                {
                    var color = theme.GetSeriesColor(line).AsSKColor();
                    line.Stroke = new SolidColorPaint(color, 2);
                    line.Fill = null;
                    line.LineSmoothness = 0;
                    line.GeometrySize = 0;
                    line.GeometryFill = null;
                    line.GeometryStroke = null;
                })
                .HasRuleForBarSeries(bar =>
                {
                    bar.Rx = 0;
                    bar.Ry = 0;
                    bar.MaxBarWidth = 32;
                })
                .HasRuleForStackedBarSeries(bar => bar.Stroke = new SolidColorPaint(Surface(), 1))
                .HasRuleForStackedLineSeries(area => area.Stroke = new SolidColorPaint(Surface(), 1))
                .HasRuleForScatterSeries(scatter =>
                {
                    var color = theme.GetSeriesColor(scatter).AsSKColor();
                    scatter.Fill = new SolidColorPaint(color.WithAlpha(220));
                    scatter.Stroke = null;
                })
                .HasRuleForPieSeries(pie => pie.Stroke = new SolidColorPaint(Surface(), 2))
                .HasRuleForGaugeSeries(gauge => gauge.CornerRadius = 0)
                .HasRuleForGaugeFillSeries(fill => fill.Fill = new SolidColorPaint(Grid()))
                // down is the one place the alarm red shows
                .HasRuleForFinancialSeries(financial =>
                    UpDown(financial, theme.IsDark ? "#7DB88A" : "#2E6B3A", theme.IsDark ? "#FF5252" : "#C62828", 1));

            Reach(theme, Surface, Ink, Grid, () => theme.IsDark
                ? ["#3D4148", "#4F6F99", "#9DBDE6"]
                : ["#C9CCD1", "#7C93B5", "#1F4E8C"]);

            themeSettings?.Invoke(theme);
        }, requestedTheme);
    }

    private static void Background(Theme theme, SKColor surface) =>
        theme.VirtualBackroundColor = new(surface.Red, surface.Green, surface.Blue);

    // a grid only on the axis the values are read from: the numeric Y axis of a cartesian chart; polar axes keep it
    private static Paint? ValueAxisOnly(IPlane axis, Paint paint) =>
        axis is ICartesianAxis cartesian
            ? cartesian.Orientation == AxisOrientation.Y && axis.Labels is null ? paint : null
            : paint;

    private static void UpDown(IFinancialSeries financial, string up, string down, float stroke)
    {
        var u = SKColor.Parse(up);
        var d = SKColor.Parse(down);
        financial.UpFill = new SolidColorPaint(u);
        financial.UpStroke = new SolidColorPaint(u, stroke);
        financial.DownFill = new SolidColorPaint(d);
        financial.DownStroke = new SolidColorPaint(d, stroke);
    }

    // a bar lit from the top: the color, a little darker at its base
    private static LinearGradientPaint Shade(SKColor color)
    {
        color.ToHsl(out var h, out var s, out var l);
        return new(color, SKColor.FromHsl(h, s, Math.Max(0, l - 14)), new SKPoint(0.5f, 0), new SKPoint(0.5f, 1));
    }

    // an area that fades from the color to nothing at the bottom of the plot, as opaque as asked at the top
    private static LinearGradientPaint Fade(SKColor color, byte alpha) =>
        new(color.WithAlpha(alpha), color.WithAlpha(0), new SKPoint(0.5f, 0), new SKPoint(0.5f, 1));

    private static LvcColor[] Palette(string[] hex)
    {
        var colors = new LvcColor[hex.Length];
        for (var i = 0; i < hex.Length; i++)
        {
            var c = SKColor.Parse(hex[i]);
            colors[i] = new LvcColor(c.Red, c.Green, c.Blue, c.Alpha);
        }
        return colors;
    }

    // a feeling never ships a font file: it takes the first family of its list that the machine has (Windows,
    // macOS, Linux), else the generic one; LiveCharts draws text with SkiaSharp, so this is the same on every UI
    // framework
    private static readonly System.Collections.Generic.Dictionary<string, SKTypeface> s_families = [];

    private static SKTypeface Family(string generic, params string[] families)
    {
        lock (s_families)
        {
            if (s_families.TryGetValue(generic, out var found)) return found;

            foreach (var family in families)
            {
                // a missing family can come back as the system's default one (Helvetica on macOS), check the name
                var typeface = SKFontManager.Default.MatchFamily(family);
                if (typeface is not null && string.Equals(typeface.FamilyName, family, StringComparison.OrdinalIgnoreCase))
                    return s_families[generic] = typeface;
            }

            return s_families[generic] = SKTypeface.FromFamilyName(generic);
        }
    }

    private static bool HasVisible(IEnumerable<ICartesianAxis>? axes)
    {
        foreach (var axis in axes ?? [])
            if (axis.IsVisible) return true;
        return false;
    }

    private static SKTypeface Mono() =>
        Family("monospace", "Cascadia Mono", "Consolas", "SF Mono", "Menlo", "JetBrains Mono", "DejaVu Sans Mono", "Liberation Mono");

    private static SKTypeface Serif() =>
        Family("serif", "Georgia", "Iowan Old Style", "Palatino Linotype", "Palatino", "Book Antiqua", "Cambria", "DejaVu Serif", "Liberation Serif", "Noto Serif");

    // the charts beyond lines and bars, so a feeling reaches every chart: polar labels on the surface, the heat
    // scale, the land of maps, box whiskers and the needle and ticks of gauges
    private static void Reach(Theme theme, Func<SKColor> surface, Func<SKColor> ink, Func<SKColor> land, Func<string[]> heat)
    {
        LvcColor[] Heat() => Array.ConvertAll(heat(), h => SKColor.Parse(h).AsLvcColor());

        _ = theme
            .HasRuleForChart(chart =>
            {
                if (chart is not IGeoMapView map) return;

                // a map applies the theme on every measure and a paint can not be shared by two maps, so each one gets
                // its own paints, replaced only when the colors change
                if (map.Fill is not SolidColorPaint fill || fill.Color != land())
                    map.Fill = new SolidColorPaint(land());
                if (map.Stroke is not SolidColorPaint stroke || stroke.Color != surface())
                    map.Stroke = new SolidColorPaint(surface());

                // the map does not theme its series: the heat of the lands follows the feeling while it is the
                // library's own
                foreach (var series in map.Series ?? [])
                    if (series is CoreHeatLandSeries<HeatLand> lands && IsLibraryHeat(lands.HeatMap))
                        lands.HeatMap = Heat();
            })
            .HasRuleForAxes(axis =>
            {
                if (axis is IPolarAxis polar) polar.LabelsBackground = surface().AsLvcColor();
            })
            .HasRuleForHeatSeries(series => series.HeatMap = Heat())
            .HasRuleForBoxSeries(box => box.Stroke = new SolidColorPaint(ink(), 1.5f))
            .HasRuleForGaugeSeries(gauge => gauge.DataLabelsPaint = new SolidColorPaint(ink()))
            .HasRuleFor<BaseNeedleVisual>(needle => needle.Fill = new SolidColorPaint(ink()))
            .HasRuleFor<BaseAngularTicksVisual>(ticks =>
            {
                ticks.Stroke = new SolidColorPaint(ink());
                ticks.LabelsPaint = new SolidColorPaint(ink());
            });
    }

    // the two colors HeatLandSeries starts with
    private static bool IsLibraryHeat(LvcColor[] heat) =>
        heat.Length == 2 &&
        heat[0] == LvcColor.FromArgb(255, 179, 229, 252) &&
        heat[1] == LvcColor.FromArgb(255, 2, 136, 209);
}
