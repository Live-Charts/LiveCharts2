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

using System.Runtime.InteropServices.JavaScript;
using LiveChartsCore.DrawCommands;
using LiveChartsCore.DrawCommands.Drawing;
using LiveChartsCore.Json;

namespace LiveChartsCore.JavaScript;

/// <summary>
/// The functions of the .wasm. A chart is a number here, JavaScript can not have the object of C#.
/// </summary>
public static partial class Charts
{
    private static readonly Dictionary<int, JsonChart> s_charts = [];
    private static readonly CommandsWriter s_writer = new();
    private static int s_lastChart;

    static Charts() => LiveChartsDrawCommands.Configure(config => config.UseDefaults(new PageTexts()));

    /// <summary>Creates a chart.</summary>
    /// <param name="json">The JSON.</param>
    /// <returns>The number of the chart, 0 when it failed.</returns>
    [JSExport]
    public static int Load(string json)
    {
        try
        {
            var chart = JsonChart.Load(json);
            var id = ++s_lastChart;

            s_charts.Add(id, chart);
            chart.View.CoreCanvas.Invalidated += _ => Page.RequestFrame(id);
            chart.View.Load();

            return id;
        }
        catch (Exception e)
        {
            Page.SetError(e.Message);
            return 0;
        }
    }

    /// <summary>The page removed the chart.</summary>
    /// <param name="chart">The chart.</param>
    [JSExport]
    public static void Unload(int chart)
    {
        if (s_charts.Remove(chart, out var removed)) removed.View.Unload();
    }

    /// <summary>Changes a chart, or reads one of its values, see <see cref="JsonChart.Apply(string)"/>.</summary>
    /// <param name="chart">The chart.</param>
    /// <param name="operations">The operations, in JSON.</param>
    /// <returns>The value of the last "get", in JSON.</returns>
    [JSExport]
    public static string? Apply(int chart, string operations)
    {
        try
        {
            return s_charts[chart].Apply(operations);
        }
        catch (Exception e)
        {
            Page.SetError(e.Message);
            return null;
        }
    }

    /// <summary>Gets the drawing commands of a chart.</summary>
    /// <param name="chart">The chart.</param>
    /// <returns>The frame, null when the last one is still valid.</returns>
    [JSExport]
    public static float[]? GetFrame(int chart) =>
        s_charts[chart].View.DrawFrame(s_writer) ? s_writer.Frame.ToArray() : null;

    /// <summary>The chart changed its size.</summary>
    [JSExport]
    public static void Resize(int chart, float width, float height) => s_charts[chart].View.Resize(width, height);

    /// <summary>The pointer moved.</summary>
    [JSExport]
    public static void PointerMove(int chart, float x, float y) => s_charts[chart].View.PointerMove(x, y);

    /// <summary>A button, or a finger, was pressed.</summary>
    [JSExport]
    public static void PointerDown(int chart, float x, float y, bool isSecondary) =>
        s_charts[chart].View.PointerDown(x, y, isSecondary);

    /// <summary>The button, or the finger, was released.</summary>
    [JSExport]
    public static void PointerUp(int chart, float x, float y, bool isSecondary) =>
        s_charts[chart].View.PointerUp(x, y, isSecondary);

    /// <summary>The pointer is out of the chart.</summary>
    [JSExport]
    public static void PointerLeave(int chart) => s_charts[chart].View.PointerLeave();

    /// <summary>The wheel moved, a negative delta zooms in.</summary>
    [JSExport]
    public static void Wheel(int chart, float x, float y, float delta) => s_charts[chart].View.Wheel(x, y, delta);

    /// <summary>Two fingers moved, a scale greater than 1 zooms in.</summary>
    [JSExport]
    public static void Pinch(int chart, float x, float y, float scale) => s_charts[chart].View.Pinch(x, y, scale);
}
