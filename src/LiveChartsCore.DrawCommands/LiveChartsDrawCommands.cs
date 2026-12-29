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
        return settings;
    }

    /// <summary>Returns the color with another opacity.</summary>
    /// <param name="color">The color.</param>
    /// <param name="opacity">The opacity, from 0 to 255.</param>
    public static LvcColor WithOpacity(this LvcColor color, byte opacity) => LvcColor.FromArgb(opacity, color);
}
