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
using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;
using System.Text.Json;
using LiveChartsCore.Defaults;
using LiveChartsCore.Drawing;
using LiveChartsCore.DrawCommands;
using LiveChartsCore.DrawCommands.Drawing;
using LiveChartsCore.DrawCommands.Drawing.Geometries;
using LiveChartsCore.Kernel;

namespace LiveChartsCore.Json;

// the series and their data
internal sealed partial class JsonReader
{
    // what a series needs to read more values later
    private readonly ConditionalWeakTable<ISeries, SeriesData> _series = [];

    private SeriesData GetData(ISeries series) => _series.GetOrCreateValue(series);

    private static bool HasShapes(ISeries series) => (series.SeriesProperties & SeriesProperties.IsSVGPath) != 0;

    private ISeries ReadSeries(string type, ISeries series, JsonElement v)
    {
        if (series is SankeySeries<SankeyNode, ColoredRoundedRectangleGeometry, PointLabel> sankey)
        {
            _ = SetProperties(type, series, v, "values", "links");
            ReadSankey(sankey, v);
            return series;
        }

        if (HasShapes(series))
        {
            var isBar = (series.SeriesProperties & SeriesProperties.Bar) != 0;
            series.GeometrySvg = ShapeGeometry.GetPath(isBar ? "roundedRectangle" : "circle");

            if (v.TryGetProperty("geometry", out _) && v.TryGetProperty("geometrySvg", out _))
                throw Error("a shape is a \"geometry\" or a \"geometrySvg\", not both");
        }

        // the values need the other properties
        _ = SetProperties(type, series, v, "values");
        if (v.TryGetProperty("values", out _)) _ = Read(v, "values", x => TrySetSeries(series, "values", x));

        return series;
    }

    /// <summary>The names of a series that are not a property in C#.</summary>
    private bool TrySetSeries(ISeries series, string name, JsonElement v)
    {
        var data = GetData(series);

        switch (name)
        {
            // the name of a shape, or a SVG path
            case "geometry" when HasShapes(series):
                series.GeometrySvg = ShapeGeometry.Create(ReadString(v)) is null
                    ? throw NotA("a geometry: circle, cross, diamond, heart, oval, rectangle, roundedRectangle, star", v)
                    : ShapeGeometry.GetPath(v.GetString()!);
                return true;

            case "geometrySvg" when HasShapes(series):
                series.GeometrySvg = CommandsPath.Parse(ReadString(v)) is null ? throw NotA("a SVG path", v) : v.GetString()!;
                return true;

            case "gaugeValue" when data.GaugeValue is not null:
                data.GaugeValue.Value = ReadDouble(v);
                return true;

            case "values" or "links" when series is SankeySeries<SankeyNode, ColoredRoundedRectangleGeometry, PointLabel>:
                throw Error("the links of a sankey need its nodes, set a new series");

            case "values":
                CheckIsNotGauge(series);
                var values = IsNull(v) ? null : ReadValues(series, data, v);
                if (data.Key is not null && values is not null) KeepObjects(series.Values, values, data.Key);
                series.Values = values;
                return true;

            case "modelType":
                data.ModelType = ReadString(v);
                return true;

            case "mapping":
                data.Mapping = ReadMapping(v);
                return true;

            // the events of a series in C#
            case "pointMeasured":
                if (data.PointMeasured is null) series.PointMeasured += point => data.PointMeasured!(point);
                data.PointMeasured = IsNull(v) ? static _ => { } : ReadFunction<Action<ChartPoint>>(v);
                return true;

            case "pointCreated":
                if (data.PointCreated is null) series.PointCreated += point => data.PointCreated!(point);
                data.PointCreated = IsNull(v) ? static _ => { } : ReadFunction<Action<ChartPoint>>(v);
                return true;

            case "dataLabel":
                SetDataLabel(series, v);
                return true;

            case "visualStates":
                ReadVisualStates(series, v);
                return true;

            case "valueMapper" or "childrenMapper" or "labelMapper" when series is TreemapSeries<object, RoundedRectangleGeometry, PointLabel>:
                throw Error("the values of a treemap are nodes, { \"name\", \"value\", \"children\" }, they do not need it");

            case "key":
                data.Key = ReadString(v);
                return true;

            default:
                return false;
        }
    }

    /// <summary>
    /// The new values use the objects that the series already has, the ones with the same "key", so each shape goes to the new
    /// place of its object. It is what sorting the same objects does in C#.
    /// </summary>
    private void KeepObjects(IEnumerable? current, IEnumerable values, string key)
    {
        var list = values as IList<SpecModel?> ?? throw Error("a \"key\" is only for your own objects");
        var old = new Dictionary<object, SpecModel>();
        var used = new HashSet<object>();

        if (current is IList<SpecModel?> all)
            foreach (var item in all) if (item is not null && item.TryGetValue(key, out var id) && id is not null) old[id] = item;

        // first all of them are checked, then nothing changes when there is an error
        for (var i = 0; i < list.Count; i++)
        {
            if (list[i] is not { } item) continue;

            _path.Add((null, i));
            if (!item.TryGetValue(key, out var name) || name is null) throw Error($"it has no \"{key}\", the \"key\" of the series");
            if (!used.Add(name)) throw Error($"there are two objects with the same \"{key}\"");
            _path.RemoveAt(_path.Count - 1);
        }

        for (var i = 0; i < list.Count; i++)
        {
            if (list[i] is not { } item || !old.TryGetValue(item[key]!, out var same)) continue;
            same.TakeValues(item);
            list[i] = same;
        }
    }

    /// <summary>
    /// The data. A number is a value, [x, y] is a point, and an object is a LiveCharts type, with its name in "modelType", or
    /// an object of the user, with a "mapping". What an object is, is never guessed from its names.
    /// </summary>
    private IEnumerable ReadValues(ISeries series, SeriesData data, JsonElement v)
    {
        if (v.ValueKind != JsonValueKind.Array) throw NotA("a list", v);

        var (modelType, mapping) = (data.ModelType, data.Mapping);

        if (series is TreemapSeries<object, RoundedRectangleGeometry, PointLabel> treemap)
        {
            if (modelType is not (null or "treemapNode") || mapping is not null) throw Error("the values of a treemap are nodes, { \"name\", \"value\", \"children\" }");

            treemap.ValueMapper = static x => ((TreemapNode)x).Value;
            treemap.ChildrenMapper = static x => ((TreemapNode)x).Children;
            treemap.LabelMapper = static x => ((TreemapNode)x).Name;

            return ReadList(static (r, x) => r.ReadTreemapNode(x), v);
        }

        if (modelType is not null)
        {
            if (mapping is not null) throw Error($"a \"{modelType}\" already has its coordinates, it does not need a \"mapping\"");
            return ReadModels(modelType, v);
        }

        // the first item says what they are
        var kind = JsonValueKind.Number;
        var length = 2;

        foreach (var item in v.EnumerateArray())
        {
            if (IsNull(item)) continue;
            kind = item.ValueKind;
            if (kind == JsonValueKind.Array) length = item.GetArrayLength();
            break;
        }

        switch (kind)
        {
            case JsonValueKind.Number when mapping is not null:
                ((ISeries<object>)series).Mapping = mapping!;
                return ReadList(static (r, x) => IsNull(x) ? null : (object?)r.ReadDouble(x), v);

            case JsonValueKind.Number:
                // a null, a gap, can be added later
                return ReadModels("number", v);

            case JsonValueKind.Array:
                if (mapping is not null) throw Error("a point already has its coordinates, it does not need a \"mapping\"");
                return ReadModels(length == 3 ? "weightedPoint" : "observablePoint", v);

            case JsonValueKind.Object:
                if (mapping is null)
                    throw Error("an object needs the \"modelType\" of the series, for the types of LiveCharts, or a \"mapping\", for your own objects");
                return ReadList((r, x) => IsNull(x) ? null : new SpecModel(x, mapping), v);

            default:
                throw Error("the values are numbers, [x, y] points or objects");
        }
    }

    /// <summary>The types of LiveCharts, their names are the ones of the C# properties.</summary>
    private IEnumerable ReadModels(string modelType, JsonElement v)
    {
        return modelType switch
        {
            "number" => ReadList(static (r, x) => IsNull(x) ? null : (double?)r.ReadDouble(x), v),
            "observableValue" => ReadItems(static (r, x) => x.ValueKind == JsonValueKind.Object
                ? new ObservableValue(r.Fields(x, "value").Get("value"))
                : new ObservableValue(r.ReadDouble(x))),
            "observablePoint" => ReadItems(static (r, x) =>
            {
                var o = r.Point(x, "x", "y");
                return new ObservablePoint(o.Get("x"), o.Get("y"));
            }),
            "weightedPoint" => ReadItems(static (r, x) =>
            {
                var o = r.Point(x, "x", "y", "weight");
                return new WeightedPoint(o.Get("x"), o.Get("y"), o.Get("weight"));
            }),
            "dateTimePoint" => ReadItems(static (r, x) =>
                new DateTimePoint(r.Read(x, "dateTime", r.ReadDate), r.Fields(x, "dateTime", "value").Get("value"))),
            "timeSpanPoint" => ReadItems(static (r, x) =>
                new TimeSpanPoint(r.Read(x, "timeSpan", r.ReadTime), r.Fields(x, "timeSpan", "value").Get("value"))),
            "financialPoint" => ReadItems(static (r, x) =>
            {
                var o = r.Fields(x, "date", "high", "open", "close", "low");
                return new FinancialPoint(r.Read(x, "date", r.ReadDate), o.Need("high"), o.Need("open"), o.Need("close"), o.Need("low"));
            }),
            "financialPointI" => ReadItems(static (r, x) =>
            {
                var o = r.Fields(x, "high", "open", "close", "low");
                return new FinancialPointI(o.Need("high"), o.Need("open"), o.Need("close"), o.Need("low"));
            }),
            "errorValue" => ReadItems(static (r, x) =>
            {
                var o = r.Fields(x, "y", "yError", "yErrorI", "yErrorJ");
                var (i, j) = o.Error("yError");
                return new ErrorValue(o.Need("y"), i, j);
            }),
            "errorPoint" => ReadItems(static (r, x) =>
            {
                var o = r.Fields(x, "x", "y", "xError", "xErrorI", "xErrorJ", "yError", "yErrorI", "yErrorJ");
                var ((xi, xj), (yi, yj)) = (o.Error("xError"), o.Error("yError"));
                return new ErrorPoint(o.Need("x"), o.Need("y"), xi, xj, yi, yj);
            }),
            "errorDateTimePoint" => ReadItems(static (r, x) =>
            {
                var o = r.Fields(x, "dateTime", "y", "xError", "xErrorI", "xErrorJ", "yError", "yErrorI", "yErrorJ");
                var ((xi, xj), (yi, yj)) = (o.Error("xError"), o.Error("yError"));
                return new ErrorDateTimePoint(r.Read(x, "dateTime", r.ReadDate), o.Need("y"), xi, xj, yi, yj);
            }),
            "boxValue" => ReadItems(static (r, x) =>
            {
                var o = r.Fields(x, "max", "thirdQuartile", "firstQuartile", "min", "median");
                return new BoxValue(o.Need("max"), o.Need("thirdQuartile"), o.Need("firstQuartile"), o.Need("min"), o.Need("median"));
            }),
            "observablePolarPoint" => ReadItems(static (r, x) =>
            {
                var o = r.Fields(x, "angle", "radius");
                return new ObservablePolarPoint(o.Get("angle"), o.Get("radius"));
            }),
            "rangeValue" => ReadItems(static (r, x) =>
            {
                var o = r.Fields(x, "low", "high");
                return new RangeValue { Low = o.Get("low"), High = o.Get("high") };
            }),
            _ => throw Error(
                $"\"{modelType}\" is not a \"modelType\": number, observableValue, observablePoint, weightedPoint, dateTimePoint, " +
                "timeSpanPoint, financialPoint, financialPointI, errorValue, errorPoint, errorDateTimePoint, boxValue, " +
                "observablePolarPoint, rangeValue")
        };

        // null is a gap
        JsonList<T?> ReadItems<T>(Func<JsonReader, JsonElement, T> read) where T : class =>
            ReadList((r, x) => IsNull(x) ? null : read(r, x), v);
    }

    /// <summary>An object with only these names.</summary>
    private ModelFields Fields(JsonElement v, params string[] names)
    {
        CheckNames(v, names);
        return new(this, v, null);
    }

    /// <summary>As <see cref="Fields"/>, but it can also be an array: [x, y].</summary>
    private ModelFields Point(JsonElement v, params string[] names)
    {
        if (v.ValueKind != JsonValueKind.Array) return Fields(v, names);
        if (v.GetArrayLength() != names.Length) throw NotA($"a point ([{string.Join(", ", names)}])", v);
        return new(this, v, names);
    }

    /// <summary>The numbers of a point.</summary>
    /// <param name="Reader">The reader.</param>
    /// <param name="Json">The object, or the array.</param>
    /// <param name="Positions">The name of each position, when it is an array.</param>
    private readonly record struct ModelFields(JsonReader Reader, JsonElement Json, string[]? Positions)
    {
        /// <summary>A number, null when it is not there.</summary>
        public double? Get(string name)
        {
            JsonElement value;

            if (Positions is not null) value = Json[Array.IndexOf(Positions, name)];
            else if (!Json.TryGetProperty(name, out value)) return null;

            return IsNull(value) ? null : Reader.ReadDouble(value);
        }

        /// <summary>A number that must be there.</summary>
        public double Need(string name) => Get(name) ?? throw Reader.Error($"it needs \"{name}\"");

        /// <summary>The same error in both sides, "yError", or one for each side, "yErrorI" and "yErrorJ".</summary>
        public (double I, double J) Error(string name) =>
            Get(name) is { } both ? (both, both) : (Need(name + "I"), Need(name + "J"));
    }

    public TreemapNode ReadTreemapNode(JsonElement v)
    {
        var fields = Fields(v, "name", "value", "children");

        return new TreemapNode
        {
            Name = Read(v, "name", ReadString, null!),
            Value = fields.Get("value") ?? 0, // the sum of its children
            Children = Read(v, "children", x => ReadList(static (r, y) => r.ReadTreemapNode(y), x), null!)
        };
    }

    /// <summary>The nodes, and the links between them: { "source", "target", "weight" }, a node is named by its "id" or its "name".</summary>
    private void ReadSankey(SankeySeries<SankeyNode, ColoredRoundedRectangleGeometry, PointLabel> series, JsonElement v)
    {
        var nodes = new Dictionary<string, SankeyNode>();

        if (v.TryGetProperty("values", out _))
        {
            series.Values = Read(v, "values", list => ReadList((r, x) =>
            {
                r.CheckNames(x, "id", "name");
                var node = new SankeyNode(r.Read(x, "name", r.ReadString, null!));
                var key = r.Read(x, "id", r.ReadString, node.Name ?? string.Empty);
                return nodes.TryAdd(key, node) ? node : throw r.Error($"there are two nodes \"{key}\", give them an \"id\"");
            }, list));
        }

        if (v.TryGetProperty("links", out _))
        {
            series.Links = Read(v, "links", list => ReadList((r, x) =>
            {
                r.CheckNames(x, "source", "target", "weight");
                return new SankeyLink<SankeyNode>(r.Read(x, "source", Node), r.Read(x, "target", Node), r.Read(x, "weight", r.ReadDouble));
            }, list));
        }

        SankeyNode Node(JsonElement x) =>
            nodes.TryGetValue(ReadString(x), out var node) ? node : throw Error($"there is no node \"{x.GetString()}\"");
    }

    #region gauges

    /// <summary>
    /// The gauges are pie series, as in XAML: "gauge" is a ring, "gaugeBackground" is behind the rings, and "angularGauge" is a
    /// section of an angular gauge.
    /// </summary>
    private ISeries CreateGauge(string type, JsonElement v)
    {
        var series = new PieSeries<object, DoughnutGeometry, PointLabel>(isGauge: true, isGaugeFill: type == "gaugeBackground");

        if (type == "gaugeBackground")
        {
            series.ZIndex = -1;
            series.IsFillSeries = true;
            series.IsVisibleAtLegend = false;
            GetData(series).IsGaugeBackground = true;

            return (ISeries)SetProperties(type, series, v);
        }

        var value = GetData(series).GaugeValue = new ObservableValue(0);

        if (type == "gauge")
        {
            GetData(series).IsRing = true;
        }
        else
        {
            ((ISeries)series).Values = new ObservableCollection<ObservableValue> { value };
            series.HoverPushout = 0;
            series.IsHoverable = false;
            series.DataLabelsPaint = null;
            series.AnimationsSpeed = TimeSpan.Zero;
            series.IsRelativeToMinValue = true;
        }

        return (ISeries)SetProperties(type, series, v);
    }

    /// <summary>The value of each ring is in its own position, and the background has all the positions.</summary>
    private void SetGaugeRings(PieChart chart)
    {
        var (count, position) = (0, 0);
        foreach (var series in chart.Series) if (GetData(series).IsRing) count++;

        foreach (var series in chart.Series)
        {
            var data = GetData(series);
            if (!data.IsRing && !data.IsGaugeBackground) continue;

            var values = new ObservableCollection<ObservableValue?>();
            for (var i = 0; i < count; i++) values.Add(data.IsGaugeBackground ? new(0) : i == position ? data.GaugeValue : null);
            if (data.IsRing) position++;

            series.Values = values;
        }
    }

    #endregion

    /// <summary>A series of other kind of chart is an error, LiveCharts only finds it later, when it draws.</summary>
    private void CheckSeries(ISeries series)
    {
        var needs = series.SeriesProperties switch
        {
            var x when (x & SeriesProperties.PieSeries) != 0 => "pie",
            var x when (x & SeriesProperties.Polar) != 0 => "polar",
            var x when (x & SeriesProperties.Sankey) != 0 => "sankey",
            _ => series is Kernel.Sketches.ICartesianSeries ? "cartesian" : "treemap"
        };

        if (needs != _kind)
            throw Error($"a {needs} series{(series.Name is { Length: > 0 } name ? $" (\"{name}\")" : string.Empty)} needs \"chart\": \"{needs}\", this chart is \"{_kind}\"");
    }

    private void CheckIsNotGauge(ISeries series)
    {
        if ((series.SeriesProperties & SeriesProperties.Gauge) != 0) throw Error("the value of a gauge is its \"gaugeValue\"");
    }

    private sealed class SeriesData
    {
        public string? ModelType { get; set; }

        public Func<object?, int, Coordinate>? Mapping { get; set; }

        public Action<ChartPoint>? PointMeasured { get; set; }

        public Action<ChartPoint>? PointCreated { get; set; }

        /// <summary>The property that says which object is which, see <see cref="KeepObjects"/>.</summary>
        public string? Key { get; set; }

        /// <summary>The value of a gauge, or of an angular gauge.</summary>
        public ObservableValue? GaugeValue { get; set; }

        /// <summary>A gauge that is a ring, see <see cref="SetGaugeRings"/>.</summary>
        public bool IsRing { get; set; }

        public bool IsGaugeBackground { get; set; }
    }
}
