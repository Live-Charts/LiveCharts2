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
using LiveChartsCore.Kernel;
using LiveChartsCore.Measure;
using LiveChartsCore.Motion;
using LiveChartsCore.Painting;
using LiveChartsCore.Win2D.Painting;

namespace LiveChartsCore.Win2D;

/// <summary>
/// The setup of the Win2D backend.
/// </summary>
public static class LiveChartsWin2D
{
    /// <summary>
    /// Gets or sets whether Win2D draws with its software renderer (WARP), as on a machine without
    /// a usable GPU. It applies to the controls created after it is set and to the in-memory charts.
    /// </summary>
    public static bool ForceSoftwareRenderer { get; set; }

    /// <summary>
    /// Gets the shared Win2D device, in software mode when <see cref="ForceSoftwareRenderer"/> is set.
    /// </summary>
    /// <remarks>
    /// Win2D keeps one shared device per mode and throws when the other mode is requested after one
    /// exists, every shared device in the library comes from here.
    /// </remarks>
    public static Microsoft.Graphics.Canvas.CanvasDevice SharedDevice =>
        Microsoft.Graphics.Canvas.CanvasDevice.GetSharedDevice(ForceSoftwareRenderer);

    /// <summary>
    /// Adds Win2D as the library backend.
    /// </summary>
    public static LiveChartsSettings AddWin2D(this LiveChartsSettings settings)
    {
        // the parsers turn strings (from styles and visual states) into values.
        PropertyDefinition.Parsers[typeof(Paint)] = ParsePaint;
        PropertyDefinition.Parsers[typeof(LvcColor)] = ParseColor;
        PropertyDefinition.Parsers[typeof(Margin)] = value => Parsers.Margin(value);
        PropertyDefinition.Parsers[typeof(Padding)] = value => Parsers.Padding(value);
        PropertyDefinition.Parsers[typeof(LvcPointD)] = value => Parsers.PointD(value);
        PropertyDefinition.Parsers[typeof(LvcPoint)] = value => Parsers.Point(value);

        return settings.HasProvider(new Win2DProvider());
    }

    /// <summary>
    /// Adds the Win2D backend, the default theme and the default mappers when they are not defined.
    /// </summary>
    public static LiveChartsSettings UseWin2DDefaults(this LiveChartsSettings settings)
    {
        if (!LiveCharts.DefaultSettings.HasBackedDefined)
            _ = settings.AddWin2D();

        if (!LiveCharts.DefaultSettings.HasThemeDefined)
            _ = settings.AddWin2DDefaultTheme();

        if (!LiveCharts.DefaultSettings.HasMappersDefined)
            _ = settings.AddDefaultMappers();

        return settings;
    }

    internal static LiveChartsSettings EnsureInitialized()
    {
        LiveCharts.Configure(settings => settings.UseWin2DDefaults());

#if __VSYNC_TRUE__
        LiveCharts.RenderingSettings.TryUseVSync = true;
#endif
#if __VSYNC_FALSE__
        LiveCharts.RenderingSettings.TryUseVSync = false;
#endif
#if __DIAGNOSE__
        LiveCharts.RenderingSettings.ShowFPS = true;
#endif

        return LiveCharts.DefaultSettings;
    }

    private static object ParseColor(string value) =>
        LvcColor.TryParse(value, out var color) ? color : new LvcColor(0, 0, 0, 0);

    private static object ParsePaint(string value) =>
        new SolidColorPaint(LvcColor.TryParse(value, out var color) ? color : new LvcColor(0, 0, 0, 0));
}
