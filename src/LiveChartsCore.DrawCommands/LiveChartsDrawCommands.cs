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

using LiveChartsCore.Drawing;
using LiveChartsCore.DrawCommands.Drawing;
using LiveChartsCore.Kernel;
using LiveChartsCore.Kernel.Sketches;
using LiveChartsCore.Measure;
using LiveChartsCore.Themes;

namespace LiveChartsCore.DrawCommands;

/// <summary>
/// The settings of the drawing commands backend.
/// </summary>
public static class LiveChartsDrawCommands
{
    private static ITextMeasurer? s_textMeasurer;

    internal static ITextMeasurer TextMeasurer => s_textMeasurer
        ?? throw new Exception($"The texts can not be measured, please call {nameof(AddDrawCommands)} with a text measurer.");

    /// <summary>
    /// Gets the settings of this backend, its provider and its theme. The settings that do not depend on what draws a
    /// chart, such as the animations or the mappers, are the ones of <see cref="LiveCharts.DefaultSettings"/>.
    /// </summary>
    internal static LiveChartsSettings Settings { get; } =
        new LiveChartsSettings()
            .HasProvider(new DrawCommandsProvider())
            .HasTheme(static theme => theme
                .HasDefaultTooltip(static () => new DefaultTooltip())
                .HasDefaultLegend(static () => new DefaultLegend()));

    /// <summary>
    /// Configures this backend, the charts of other backends in the same app keep theirs.
    /// </summary>
    /// <param name="configuration">The configuration.</param>
    public static void Configure(Action<LiveChartsSettings> configuration) => configuration(Settings);

    /// <summary>Adds the backend, the default theme and the default mappers, call it in <see cref="Configure"/>.</summary>
    /// <param name="settings">The settings.</param>
    /// <param name="textMeasurer">Measures the texts, with the same fonts that the painter draws.</param>
    public static LiveChartsSettings UseDefaults(this LiveChartsSettings settings, ITextMeasurer textMeasurer)
    {
        if (!LiveCharts.DefaultSettings.HasMappersDefined)
            _ = LiveCharts.DefaultSettings.AddDefaultMappers();

        return settings.AddDrawCommands(textMeasurer).AddDefaultTheme();
    }

    /// <summary>Adds the backend, without a theme.</summary>
    /// <param name="settings">The settings.</param>
    /// <param name="textMeasurer">Measures the texts, with the same fonts that the painter draws.</param>
    public static LiveChartsSettings AddDrawCommands(this LiveChartsSettings settings, ITextMeasurer textMeasurer)
    {
        s_textMeasurer = textMeasurer;

        // a map loads its layers before it knows its chart, it needs a backend also when this is the only one
        _ = LiveCharts.DefaultSettings.HasFallbackProvider(settings.GetProvider());

        return settings;
    }

    /// <summary>Returns the color with another opacity.</summary>
    /// <param name="color">The color.</param>
    /// <param name="opacity">The opacity, from 0 to 255.</param>
    public static LvcColor WithOpacity(this LvcColor color, byte opacity) => LvcColor.FromArgb(opacity, color);

    /// <summary>
    /// Calculates the distance in pixels from the target <see cref="ChartPoint"/> to the given location in the UI.
    /// </summary>
    /// <param name="target">The target.</param>
    /// <param name="location">The location.</param>
    /// <returns>The distance in pixels.</returns>
    public static double GetDistanceTo(this ChartPoint target, LvcPoint location)
    {
        double x, y;

        if (target.Context.Chart is ICartesianChartView cartesianChart)
        {
            var cartesianSeries = (ICartesianSeries)target.Context.Series;

            if (target.Context.Series.SeriesProperties.HasFlag(SeriesProperties.PrimaryAxisHorizontalOrientation))
            {
                var primaryAxis = cartesianChart.Core.YAxes[cartesianSeries.ScalesYAt];
                var secondaryAxis = cartesianChart.Core.XAxes[cartesianSeries.ScalesXAt];

                var drawLocation = cartesianChart.Core.DrawMarginLocation;
                var drawMarginSize = cartesianChart.Core.DrawMarginSize;
                var secondaryScale = primaryAxis.GetScaler(cartesianChart.Core, drawLocation, drawMarginSize);
                var primaryScale = secondaryAxis.GetScaler(cartesianChart.Core, drawLocation, drawMarginSize);

                var coordinate = target.Coordinate;

                x = secondaryScale.ToPixels(coordinate.SecondaryValue);
                y = primaryScale.ToPixels(coordinate.PrimaryValue);
            }
            else
            {
                var primaryAxis = cartesianChart.Core.YAxes[cartesianSeries.ScalesXAt];
                var secondaryAxis = cartesianChart.Core.XAxes[cartesianSeries.ScalesYAt];

                var drawLocation = cartesianChart.Core.DrawMarginLocation;
                var drawMarginSize = cartesianChart.Core.DrawMarginSize;

                var secondaryScale = secondaryAxis.GetScaler(cartesianChart.Core, drawLocation, drawMarginSize);
                var primaryScale = primaryAxis.GetScaler(cartesianChart.Core, drawLocation, drawMarginSize);

                var coordinate = target.Coordinate;

                x = secondaryScale.ToPixels(coordinate.SecondaryValue);
                y = primaryScale.ToPixels(coordinate.PrimaryValue);
            }
        }
        else if (target.Context.Chart is IPolarChartView polarChart)
        {
            var polarSeries = (IPolarSeries)target.Context.Series;

            var angleAxis = polarChart.Core.AngleAxes[polarSeries.ScalesAngleAt];
            var radiusAxis = polarChart.Core.RadiusAxes[polarSeries.ScalesRadiusAt];

            var drawLocation = polarChart.Core.DrawMarginLocation;
            var drawMarginSize = polarChart.Core.DrawMarginSize;

            var scaler = new PolarScaler(
                drawLocation, drawMarginSize, angleAxis, radiusAxis,
                polarChart.Core.InnerRadius, polarChart.Core.InitialRotation, polarChart.Core.TotalAnge);

            var scaled = scaler.ToPixels(target);
            x = scaled.X;
            y = scaled.Y;
        }
        else
        {
            throw new NotImplementedException();
        }

        // both the target (x, y via ToPixels) and the pointer location are in pixels — the
        // documented unit; earlier this subtracted ScalePixelsToData(location) (chart values)
        // from the pixel coordinates, mixing units and yielding a meaningless distance.
        var dx = location.X - x;
        var dy = location.Y - y;

        var distance = Math.Sqrt(Math.Pow(dx, 2) + Math.Pow(dy, 2));

        return distance;
    }
}
