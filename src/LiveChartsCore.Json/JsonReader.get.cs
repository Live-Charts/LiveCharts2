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
using System.Globalization;
using System.Text;
using System.Text.Json;
using LiveChartsCore.Defaults;
using LiveChartsCore.Drawing;
using LiveChartsCore.DrawCommands;
using LiveChartsCore.DrawCommands.Drawing.Geometries;
using LiveChartsCore.DrawCommands.Drawing.Layouts;
using LiveChartsCore.DrawCommands.Painting;
using LiveChartsCore.DrawCommands.VisualElements;
using LiveChartsCore.Geo;
using LiveChartsCore.Kernel;
using LiveChartsCore.Kernel.Sketches;
using LiveChartsCore.Measure;
using LiveChartsGeneratedCode;

namespace LiveChartsCore.Json;

// writes the values of a chart, as they are written in its JSON
internal sealed partial class JsonReader
{
    /// <summary>The value of a property, or of a position in a list.</summary>
    private object? Get(object target, (string? Name, int Index) part)
    {
        if (part.Name is not { } name)
        {
            var list = target as IList ?? throw Error("it is not a list");
            return part.Index < list.Count ? list[part.Index] : throw Error($"the list has {list.Count} items");
        }

        if (target is SpecModel model)
            return model.TryGetValue(name, out var field) ? field : throw Error($"it has no \"{name}\"");

        if (name == "count" && target is IList items) return items.Count;
        if (TryGetOther(target, name, out var value)) return value;
        if (target is DrawnLabelVisual label) target = label.Label;

        return FindType(target).Get(target, name, out value) ? value : throw Error("there is no property with this name");
    }

    /// <summary>The names that are not a property in C#, see <see cref="TrySetOther"/>.</summary>
    private bool TryGetOther(object target, string name, out object? value)
    {
        value = null;

        switch (target)
        {
            case var _ when name == "id" && CanHaveId(target):
                foreach (var item in _ids) if (ReferenceEquals(item.Value, target)) value = item.Key;
                return true;

            case CommandsPaint paint when name == "fontWeight":
                value = paint.FontWeight % 100 == 0 && paint.FontWeight is >= 100 and <= 1000
                    ? s_weights[paint.FontWeight / 100 - 1]
                    : paint.FontWeight;
                return true;

            case CommandsPaint paint when name == "fontSlant":
                value = s_slants[paint.FontSlant];
                return true;

            case DrawnLabelVisual label when name == "paint":
                value = label.Paint;
                return true;

            case JsonVisual visual when name == "element":
                value = visual.GetElement();
                return true;

            case GeoVisualElement place when name == "visual":
                value = place.Visual;
                return true;

            case StackLayout stack when name == "children":
                value = stack.Children;
                return true;

            case AbsoluteLayout absolute when name == "children":
                value = absolute.Children;
                return true;

            case Container container when name is "content" or "geometry":
                value = name == "content" ? container.Content : container.Geometry;
                return true;

            case BoxValue box when name == "firstQuartile":
                value = box.FirtQuartile;
                return true;

            case ISeries series when name == "values":
                CheckIsNotGauge(series);
                value = series.Values;
                return true;

            case ISeries series when name == "gaugeValue" && GetData(series).GaugeValue is { } gauge:
                value = gauge.Value;
                return true;

            case ISeries series when name is "geometry" or "geometrySvg" && HasShapes(series):
                var shape = ShapeGeometry.GetName(series.GeometrySvg);
                value = name == "geometry" ? shape : shape is null ? series.GeometrySvg : null;
                return true;

            default:
                return false;
        }
    }

    /// <summary>A date axis keeps the dates as numbers, but they are written as dates in the JSON.</summary>
    private object? ToDates(object target, string? name, object? value)
    {
        var axis = (target, name) switch
        {
            (DateTimeAxis x, "minLimit" or "maxLimit" or "customSeparators") => x,
            (RectangularSection x, "xi" or "xj") when View is CartesianChart chart => At(chart.XAxes, x.ScalesXAt),
            (RectangularSection x, "yi" or "yj") when View is CartesianChart chart => At(chart.YAxes, x.ScalesYAt),
            _ => null
        };

        if (axis is not DateTimeAxis) return value;
        if (value is not IEnumerable<double> all) return ToDate(value);

        var dates = new List<object?>();
        foreach (var number in all) dates.Add(ToDate(number));
        return dates;

        static ICartesianAxis? At(IEnumerable<ICartesianAxis> axes, int index) =>
            axes is IList list && index < list.Count ? (ICartesianAxis?)list[index] : null;

        // a double can not have all the digits of a date, the milliseconds are exact
        static object? ToDate(object? value) =>
            value is double ticks && ticks >= 0 && ticks < DateTime.MaxValue.Ticks
                ? new DateTime((long)Math.Round(ticks / TimeSpan.TicksPerMillisecond) * TimeSpan.TicksPerMillisecond)
                : value;
    }

    /// <summary>
    /// The value of a property, or of an item of its list when there is an index. It is the object of C#, for the languages that
    /// can keep one.
    /// </summary>
    public object? Read(object target, string name, int? index) =>
        Apart(() =>
        {
            _path.Add((name, 0));
            var value = Get(target, (name, 0));

            if (index is not null)
            {
                _path.Add((null, index.Value));
                value = Get(value ?? throw Error("it is null"), (null, index.Value));
            }

            return ToDates(target, name, value);
        });

    /// <summary>Writes a value as in the JSON.</summary>
    /// <param name="value">A value that is data: a number, a list, an object of the user...</param>
    /// <param name="markDates">See <see cref="IsMarked(string)"/>.</param>
    public string ToJson(object? value, bool markDates = false)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream)) Write(writer, value, markDates);

        return Encoding.UTF8.GetString(stream.GetBuffer(), 0, (int)stream.Length);
    }

    /// <summary>True for the objects that are data, as an <see cref="ObservableValue"/> or an object of the user.</summary>
    public static bool IsData(object value) => value is IReadOnlyDictionary<string, object?> || GetNames(value) is not null;

    private void Write(Utf8JsonWriter writer, object? value, bool markDates)
    {
        switch (value)
        {
            case null: writer.WriteNullValue(); break;
            case bool x: writer.WriteBooleanValue(x); break;
            case int x: writer.WriteNumberValue(x); break;
            case double x: if (double.IsFinite(x)) writer.WriteNumberValue(x); else writer.WriteNullValue(); break;
            case float x: if (float.IsFinite(x)) writer.WriteNumberValue(x); else writer.WriteNullValue(); break;
            case string x: writer.WriteStringValue(x); break;
            case DateTime x:
                writer.WriteStringValue((markDates ? "@" : "") + x.ToString("yyyy-MM-ddTHH:mm:ss.FFFFFFF", CultureInfo.InvariantCulture));
                break;
            case TimeSpan x: writer.WriteStringValue(x.ToString("c", CultureInfo.InvariantCulture)); break;
            case Enum x: writer.WriteStringValue(ToName(x)); break;
            case LvcColor x: writer.WriteStringValue(x.A == 255 ? $"#{x.R:x2}{x.G:x2}{x.B:x2}" : $"#{x.A:x2}{x.R:x2}{x.G:x2}{x.B:x2}"); break;
            case LvcPoint x: WriteAll(writer, x.X, x.Y); break;
            case Padding x: WriteAll(writer, x.Left, x.Top, x.Right, x.Bottom); break;
            case Margin x: WriteAll(writer, x.Left, x.Top, x.Right, x.Bottom); break;

            case IReadOnlyDictionary<string, object?> x:
                writer.WriteStartObject();
                foreach (var item in x) { writer.WritePropertyName(item.Key); Write(writer, item.Value, markDates); }
                writer.WriteEndObject();
                break;

            case IEnumerable x:
                writer.WriteStartArray();
                foreach (var item in x) Write(writer, item, markDates);
                writer.WriteEndArray();
                break;

            default:
                var names = GetNames(value) ??
                    throw Error($"it is an object ({value.GetType().Name.Split('`')[0]}), only its properties can be read");

                writer.WriteStartObject();
                foreach (var name in names) { writer.WritePropertyName(name); Write(writer, Get(value, (name, 0)), markDates); }
                writer.WriteEndObject();
                break;
        }

        static void WriteAll(Utf8JsonWriter writer, params float[] values)
        {
            writer.WriteStartArray();
            foreach (var x in values) if (float.IsFinite(x)) writer.WriteNumberValue(x); else writer.WriteNullValue();
            writer.WriteEndArray();
        }

        // X, NoFit is "x|noFit"
        static string ToName(Enum value) =>
            string.Join('|', Array.ConvertAll(value.ToString().Split(", "), JsonNamingPolicy.CamelCase.ConvertName));
    }

    /// <summary>The names of the objects that are data, null for the others, that can only be read property by property.</summary>
    private static string[]? GetNames(object value) => value switch
    {
        ObservableValue => ["value"],
        ObservablePoint => ["x", "y"],
        WeightedPoint => ["x", "y", "weight"],
        DateTimePoint => ["dateTime", "value"],
        TimeSpanPoint => ["timeSpan", "value"],
        FinancialPoint => ["date", "high", "open", "close", "low"],
        FinancialPointI => ["high", "open", "close", "low"],
        ErrorValue => ["y", "yErrorI", "yErrorJ"],
        ErrorPoint => ["x", "y", "xErrorI", "xErrorJ", "yErrorI", "yErrorJ"],
        ErrorDateTimePoint => ["dateTime", "y", "xErrorI", "xErrorJ", "yErrorI", "yErrorJ"],
        BoxValue => ["max", "thirdQuartile", "firstQuartile", "min", "median"],
        ObservablePolarPoint => ["angle", "radius"],
        RangeValue => ["low", "high"],
        TreemapNode => ["name", "value", "children"],
        SankeyNode => ["name"],
        HeatLand => ["name", "value"],
        _ => null
    };
}
