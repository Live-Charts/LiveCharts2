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

using System.Collections;
using System.Text.Json;
using LiveChartsCore.Drawing;
using LiveChartsCore.DrawCommands;
using LiveChartsCore.DrawCommands.Drawing;
using LiveChartsCore.Geo;
using LiveChartsCore.Json;
using LiveChartsCore.Kernel;
using LiveChartsCore.Kernel.Sketches;
using LiveChartsCore.Measure;
using LiveChartsGeneratedCode;

namespace LiveChartsCore.Exports;

/// <summary>
/// What the other languages can do with the charts. A chart is a number here, they can not have the object of C#.
/// </summary>
internal static partial class Charts
{
    private static readonly Dictionary<int, JsonChart> s_charts = [];
    private static readonly CommandsWriter s_writer = new();
    private static int s_lastChart;

    static Charts() => LiveChartsDrawCommands.Configure(config => config.UseDefaults(new HostTexts()));

    /// <summary>Creates a chart.</summary>
    /// <param name="json">The JSON.</param>
    /// <returns>The number of the chart, 0 when it failed.</returns>
    public static int Load(string json)
    {
        try
        {
            var id = ++s_lastChart;
            var chart = JsonChart.Load(json, new HostFunctions(id).Find);

            s_charts.Add(id, chart);
            chart.View.CoreCanvas.Invalidated += _ => Host.RequestFrame(id);
            OnLoading(chart.View);
            chart.View.Load();

            return id;
        }
        catch (Exception e)
        {
            Host.SetError(e.Message);
            return 0;
        }
    }

    /// <summary>The app removed the chart.</summary>
    /// <param name="chart">The chart.</param>
    public static void Unload(int chart)
    {
        if (s_charts.Remove(chart, out var removed)) removed.View.Unload();
    }

    /// <summary>The app starts again.</summary>
    public static void UnloadAll()
    {
        foreach (var chart in new List<int>(s_charts.Keys)) Unload(chart);
    }

    /// <summary>Gets the number of an object of the chart, by its id.</summary>
    /// <param name="chart">The chart.</param>
    /// <param name="id">The id in the JSON, null for the chart.</param>
    public static int GetObject(int chart, string? id) =>
        Try(() => Objects.GetId(id is null ? s_charts[chart].View : s_charts[chart].Get<object>(id)));

    /// <summary>Changes the chart, or reads one of its values, see <see cref="JsonChart.Apply(string)"/>.</summary>
    /// <param name="chart">The chart.</param>
    /// <param name="target">The object of the operations without a "target".</param>
    /// <param name="operations">The operations, in JSON.</param>
    /// <returns>The value of the last "get", in JSON.</returns>
    public static string? Apply(int chart, int target, string operations) =>
        Try(() => s_charts[chart].Apply(operations, Objects.Get(target)));

    /// <summary>Changes a property of an object.</summary>
    /// <param name="chart">The chart.</param>
    /// <param name="target">The object.</param>
    /// <param name="name">The name of the property.</param>
    /// <param name="value">The value, in JSON.</param>
    public static void Write(int chart, int target, string name, string value) =>
        Try(() =>
        {
            s_charts[chart].Set(Objects.Get(target), name, value);
            return true;
        });

    /// <summary>Reads a property of an object.</summary>
    /// <param name="chart">The chart.</param>
    /// <param name="target">The object.</param>
    /// <param name="name">The name of the property.</param>
    /// <param name="index">When the property is a list, one of its items, -1 for the property.</param>
    /// <returns>
    /// A value in JSON, "#5" for an object of the chart, "5{...}" for an object that is data, or "*3" for a list with 3 items; 5 is
    /// the number of the object.
    /// </returns>
    public static string? Read(int chart, int target, string name, int index) =>
        Try(() => s_charts[chart].Read(reader =>
        {
            var source = Objects.Get(target);

            var value = source is ChartPoint point
                ? GetValue(point, name)
                : reader.Read(source, name, index < 0 ? null : index);

            return value switch
            {
                null => null,
                _ when JsonReader.IsData(value) => $"{Objects.GetId(value)}{reader.ToJson(value, markDates: true)}",
                IList list and not Array and not List<object?> => $"*{list.Count}",
                string or ValueType or IEnumerable => reader.ToJson(value, markDates: true),
                _ => $"#{Objects.GetId(value)}"
            };
        }));

    private static object? GetValue(ChartPoint point, string name) => name switch
    {
        "value" => point.Context.Series is null ? null
            : TextTemplate.GetValue(point, name) is var value && value is TimeSpan time ? time.TotalMilliseconds : value,
        "index" => point.Index,
        "model" => point.Context.DataSource is LandDefinition land
            ? new Dictionary<string, object?> { ["name"] = land.Name, ["shortName"] = land.ShortName }
            : point.Context.DataSource,
        "visual" => point.Context.Visual,
        "label" => point.Context.Label,
        "series" => point.Context.Series,
        _ => throw new ArgumentException($"a point has no \"{name}\"")
    };

    /// <summary>Turns on, or off, a visual state of the shape of a point.</summary>
    /// <param name="chart">The chart.</param>
    /// <param name="point">The point.</param>
    /// <param name="isLabel">True for its label.</param>
    /// <param name="name">The name of the state.</param>
    /// <param name="isOn">False to turn it off.</param>
    public static void SetState(int chart, int point, bool isLabel, string name, bool isOn) =>
        Change(chart, () =>
        {
            var context = ((ChartPoint)Objects.Get(point)).Context;
            var element = isLabel ? context.Label : context.Visual;

            if (isOn) context.Series.VisualStates.SetState(name, element);
            else context.Series.VisualStates.ClearState(name, element);
        });

    /// <summary>Sets how an element moves.</summary>
    /// <param name="chart">The chart.</param>
    /// <param name="target">The element.</param>
    /// <param name="properties">The names of the properties, "x,y", all of them when it is empty.</param>
    /// <param name="duration">The milliseconds, negative when it does not move.</param>
    /// <param name="easing">The name of an easing of LiveCharts, null when it is a function.</param>
    /// <param name="function">The number of the function of the app.</param>
    /// <param name="repeatTimes">See <see cref="Animation.RepeatTimes"/>.</param>
    public static void SetTransition(
        int chart, int target, string properties, double duration, string? easing, int function, int repeatTimes) =>
        Change(chart, () =>
        {
            var element = (Animatable)Objects.Get(target);

            var definitions = properties.Length == 0
                ? null
                : Array.ConvertAll(properties.Split(','), name =>
                    element.GetPropertyDefinition($"{char.ToUpperInvariant(name[0])}{name[1..]}") ??
                    throw new ArgumentException($"\"{name}\" does not move"));

            element.SetTransition(
                duration < 0 ? null : new(GetEasing(), TimeSpan.FromMilliseconds(duration), repeatTimes), definitions);

            Func<float, float> GetEasing()
            {
                if (easing is null) return progress => (float)Host.CallEasing(function, progress);
                using var name = JsonDocument.Parse($"\"{JsonEncodedText.Encode(easing)}\"");
                return s_charts[chart].Read(reader => reader.ReadEasing(name.RootElement));
            }
        });

    /// <summary>Gets the points in a place of the chart.</summary>
    /// <returns>The numbers of the points.</returns>
    public static int[]? GetPointsAt(int chart, float x, float y, string strategy, string findPointFor) =>
        Try(() => Objects.GetIds(((IChartView)s_charts[chart].View).GetPointsAt(
            new(x, y), Enum.Parse<FindingStrategy>(strategy, true), Enum.Parse<FindPointFor>(findPointFor, true))));

    /// <summary>Gets the values of the axes in a place of the chart.</summary>
    /// <returns>The two values in JSON, a date axis has dates.</returns>
    public static string? ScalePixelsToData(int chart, double x, double y, int xAxisIndex, int yAxisIndex) =>
        Try(() => s_charts[chart].Read(reader =>
        {
            CheckIsMeasured(chart);
            var view = s_charts[chart].View;
            object[] values;

            if (view is IPolarChartView polar)
            {
                var data = polar.ScalePixelsToData(new(x, y), xAxisIndex, yAxisIndex);
                values = [data.X, data.Y];
            }
            else
            {
                var data = GetCartesian(chart).ScalePixelsToData(new(x, y), xAxisIndex, yAxisIndex);
                var engine = (CartesianChartEngine)((IChartView)view).CoreChart; // it also has the axes that the JSON does not have
                values = [TextTemplate.ToDate(data.X, engine.XAxes[xAxisIndex]), TextTemplate.ToDate(data.Y, engine.YAxes[yAxisIndex])];
            }

            return reader.ToJson(values, markDates: true);
        }));

    /// <summary>Gets the place of two values of the axes.</summary>
    public static double[]? ScaleDataToPixels(int chart, double x, double y, int xAxisIndex, int yAxisIndex) =>
        Try(() =>
        {
            CheckIsMeasured(chart);
            var pixels = s_charts[chart].View is IPolarChartView polar
                ? polar.ScaleDataToPixels(new(x, y), xAxisIndex, yAxisIndex)
                : GetCartesian(chart).ScaleDataToPixels(new(x, y), xAxisIndex, yAxisIndex);

            return (double[])[pixels.X, pixels.Y];
        });

    /// <summary>Shares some axes, they can be in different charts, see <see cref="SharedAxes.Set"/>.</summary>
    /// <param name="axes">The numbers of the axes.</param>
    public static void SetSharedAxes(int[] axes) =>
        Try(() =>
        {
            SharedAxes.Set(Array.ConvertAll(axes, axis =>
                Objects.Get(axis) as ICartesianAxis ?? throw new ArgumentException("it is not an axis of a cartesian chart")));
            return true;
        });

    /// <summary>Turns a globe, see <see cref="GeoMapChart.RotateTo"/>.</summary>
    public static void RotateTo(int chart, double longitude, double latitude, int durationMs) =>
        Change(chart, () =>
        {
            if (s_charts[chart].View is not IGeoMapView map) throw new InvalidOperationException("only a map can rotate");
            map.CoreChart.RotateTo(longitude, latitude, durationMs);
        });

    /// <summary>Gets the drawing commands of a chart.</summary>
    /// <param name="chart">The chart.</param>
    /// <returns>The frame until the next call, empty when the last one is still valid.</returns>
    public static ReadOnlySpan<float> GetFrame(int chart) =>
        s_charts[chart].View.DrawFrame(s_writer) ? s_writer.Frame : default;

    /// <summary>The chart changed its size.</summary>
    public static void Resize(int chart, float width, float height) => s_charts[chart].View.Resize(width, height);

    /// <summary>The pointer moved.</summary>
    public static void PointerMove(int chart, float x, float y) => s_charts[chart].View.PointerMove(x, y);

    /// <summary>A button, or a finger, was pressed.</summary>
    public static void PointerDown(int chart, float x, float y, bool isSecondary) =>
        s_charts[chart].View.PointerDown(x, y, isSecondary);

    /// <summary>The button, or the finger, was released.</summary>
    public static void PointerUp(int chart, float x, float y, bool isSecondary) =>
        s_charts[chart].View.PointerUp(x, y, isSecondary);

    /// <summary>The pointer is out of the chart.</summary>
    public static void PointerLeave(int chart) => s_charts[chart].View.PointerLeave();

    /// <summary>The wheel moved, a negative delta zooms in. It is false when the chart did not use it.</summary>
    public static bool Wheel(int chart, float x, float y, float delta) => s_charts[chart].View.Wheel(x, y, delta);

    /// <summary>Gets whether the fingers zoom or pan the chart, otherwise the app can scroll with them.</summary>
    public static bool UsesTouch(int chart) => s_charts[chart].View.UsesTouch;

    /// <summary>Two fingers moved, a scale greater than 1 zooms in.</summary>
    public static void Pinch(int chart, float x, float y, float scale) => s_charts[chart].View.Pinch(x, y, scale);

    /// <summary>A project can prepare the chart for its platform.</summary>
    static partial void OnLoading(SourceGenDrawnView view);

    private static ICartesianChartView GetCartesian(int chart) =>
        s_charts[chart].View as ICartesianChartView ?? throw new InvalidOperationException("this chart has no axes");

    // LiveCharts finds the axes the first time that it measures the chart
    private static void CheckIsMeasured(int chart)
    {
        if (((IChartView)s_charts[chart].View).CoreChart is CartesianChartEngine { XAxes.Length: 0 } or PolarChartEngine { AngleAxes.Length: 0 })
            throw new InvalidOperationException("the chart is not drawn yet");
    }

    private static void Change(int chart, Action change) =>
        Try(() =>
        {
            var canvas = s_charts[chart].View.CoreCanvas;
            lock (canvas.Sync) change();
            canvas.Invalidate();
            return true;
        });

    private static T? Try<T>(Func<T> action)
    {
        try
        {
            return action();
        }
        catch (Exception e)
        {
            Host.SetError(e.Message);
            return default;
        }
    }
}
