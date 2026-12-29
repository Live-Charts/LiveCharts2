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

using System.Globalization;
using System.Text.Json;
using LiveChartsCore.Defaults;
using LiveChartsCore.Drawing;
using LiveChartsCore.DrawCommands;
using LiveChartsCore.DrawCommands.Drawing;
using LiveChartsCore.DrawCommands.Drawing.Geometries;
using LiveChartsCore.DrawCommands.Drawing.Layouts;
using LiveChartsCore.DrawCommands.Painting;
using LiveChartsCore.DrawCommands.Painting.Effects;
using LiveChartsCore.DrawCommands.Painting.ImageFilters;
using LiveChartsCore.DrawCommands.VisualElements;
using LiveChartsCore.Geo;
using LiveChartsCore.Measure;
using LiveChartsCore.Painting;
using LiveChartsCore.VisualElements;
using LiveChartsGeneratedCode;

namespace LiveChartsCore.Json;

// the chart, and the objects that need something more than a new object and its properties
internal sealed partial class JsonReader
{
    private static readonly string[] s_weights =
        ["thin", "extraLight", "light", "normal", "medium", "semiBold", "bold", "extraBold", "black", "extraBlack"];

    private static readonly string[] s_slants = ["upright", "italic", "oblique"];

    // the document of the JSON is not kept, these are copies
    private JsonElement? _resources;
    private string _kind = string.Empty;

    /// <summary>The chart.</summary>
    public SourceGenDrawnView? View { get; private set; }

    /// <summary>Creates the chart.</summary>
    public SourceGenDrawnView ReadChart()
    {
        if (_root.ValueKind != JsonValueKind.Object) throw NotA("an object", _root);

        if (_root.TryGetProperty("resources", out var resources)) _resources = resources.Clone();

        var root = ReplaceResources(_root);
        _kind = Read(root, "chart", ReadString, "cartesian");

        SourceGenDrawnView chart = _kind switch
        {
            "cartesian" => new CartesianChart(),
            "pie" => new PieChart(),
            "polar" => new PolarChart(),
            "map" => new GeoMap(),
            "treemap" => new TreemapChart(),
            "sankey" => new SankeyChart(),
            _ => throw Error($"\"{_kind}\" is not a kind of chart: cartesian, pie, polar, map, treemap, sankey")
        };

        chart.Culture = _culture;

        // a chart has a "chart", not a "type"; SetProperties skips that name in the other objects
        if (root.TryGetProperty("type", out var type))
            throw Error($"a chart has no \"type\", its kind is \"chart\": {type.GetRawText()}");

        if (root.TryGetProperty("defaults", out var defaults))
        {
            if (defaults.ValueKind != JsonValueKind.Object) throw NotA("an object", defaults);
            foreach (var item in defaults.EnumerateObject()) _defaults[item.Name] = item.Value.Clone();
        }

        SetProperties(chart, root, "chart", "resources", "defaults");

        if (chart is PieChart pie) SetGaugeRings(pie);

        View = chart;
        SetIds();

        return chart;
    }

    private JsonElement ReplaceResources(JsonElement v) =>
        _resources is { } resources ? Resources.Replace(v, resources, this) : v;

    private object Create(string type, JsonElement v)
    {
        switch (type)
        {
            case "dateTimeAxis":
                return SetProperties(type, new DateTimeAxis(
                    Read(v, "interval", ReadTime, TimeSpan.FromDays(1)),
                    Read(v, "dateFormatter", ReadFunction<Func<DateTime, string>>, date => date.ToString("d", _culture))),
                    v, "interval", "dateFormatter");

            case "timeSpanAxis":
                return SetProperties(type, new TimeSpanAxis(
                    Read(v, "interval", ReadTime, TimeSpan.FromMilliseconds(1)),
                    Read(v, "timeFormatter", ReadFunction<Func<TimeSpan, string>>, static time => time.ToString("fff", CultureInfo.InvariantCulture) + "ms")),
                    v, "interval", "timeFormatter");

            case "logarithmicAxis":
                return SetProperties(type, new LogarithmicAxis(Read(v, "logBase", ReadDouble, 10)), v, "logBase");

            case "label":
                // as the label of XAML, its properties are the ones of the geometry
                return SetProperties(type, new DrawnLabelVisual(), v);

            case "linearGradient":
            case "radialGradient":
                if (!v.TryGetProperty("gradientStops", out _)) throw Error("it needs \"gradientStops\", its colors");
                // the only property that can not change later
                var tileMode = Read(v, "tileMode", ReadEnum<GradientTileMode>, GradientTileMode.Clamp);
                Paint gradient = type == "linearGradient"
                    ? new LinearGradientPaint([], LinearGradientPaint.DefaultStartPoint, LinearGradientPaint.DefaultEndPoint, tileMode: tileMode)
                    : new RadialGradientPaint([], tileMode: tileMode);
                return SetProperties(type, gradient, v, "tileMode");

            case "dash":
                CheckNames(v, "array", "phase");
                return new DashEffect(
                    Read(v, "array", x => ReadArray(static (r, y) => r.ReadFloat(y), x)), Read(v, "phase", ReadFloat, 0));

            case "dropShadow":
                CheckNames(v, "dx", "dy", "sigmaX", "sigmaY", "color");
                return new DropShadow(
                    Read(v, "dx", ReadFloat), Read(v, "dy", ReadFloat), Read(v, "sigmaX", ReadFloat), Read(v, "sigmaY", ReadFloat),
                    Read(v, "color", ReadColor));

            case "blur":
                CheckNames(v, "sigmaX", "sigmaY");
                return new Blur(Read(v, "sigmaX", ReadFloat), Read(v, "sigmaY", ReadFloat));

            case "geoJson":
                CheckNames(v, "data");
                return Maps.GetMapFromGeoJson(Read(v, "data", static x => x.GetRawText()));

            case "tooltip":
                return SetProperties(type, CreateTooltip(v), v, ["content", "itemTemplate", .. s_box]);

            case "legend":
                return SetProperties(type, CreateLegend(v), v, "content", "itemTemplate");

            case "visual":
                return CreateVisual(v);

            case "geoVisual":
                return CreateGeoVisual(v);

            case "labelGeometry":
                return CreateLabel(v);

            case "miniature":
                return CreateMiniature(v);

            case "container":
                if (!v.TryGetProperty("content", out _)) throw Error("it needs \"content\"");
                return SetProperties(type, new Container(), v);

            case "items":
                throw Error("\"items\" is one of the \"children\" of a layout, or of the \"cells\" of a table");

            case "tableRow":
                throw Error("a \"tableRow\" is the \"itemTemplate\" when the \"items\" are in a \"tableLayout\"");

            case "gauge":
            case "gaugeBackground":
            case "angularGauge":
                return CreateGauge(type, v);

            default:
                var result = JsonTypes.Create(type) ?? throw Error($"there is no \"{type}\" type");
                return result is ISeries series ? ReadSeries(type, series, v) : SetProperties(type, result, v);
        }
    }

    /// <summary>Sets the "defaults" of a type, and then the properties of the object.</summary>
    private object SetProperties(string type, object target, JsonElement v, params string[] others)
    {
        if (target is ISeries) SetDefaults("series");
        SetDefaults(type);
        SetProperties(target, v, others);

        return target;

        void SetDefaults(string name)
        {
            if (!_defaults.TryGetValue(name, out var defaults)) return;

            // an error here is in the defaults, not in the object
            (string?, int)[] path = [.. _path];
            _path.Clear();
            _path.Add(("defaults", 0));
            _path.Add((name, 0));
            SetProperties(target, defaults);
            _path.Clear();
            _path.AddRange(path);
        }
    }

    /// <summary>The names that are not a property in C#, or that are written in other way.</summary>
    private bool TrySetOther(object target, string name, JsonElement v)
    {
        switch (target)
        {
            case var _ when name == "id" && CanHaveId(target):
                AddId(target, v);
                return true;

            // the weight and the slant are numbers in C#, in the JSON they are the names that XAML has
            case CommandsPaint paint when name == "fontWeight":
                var text = v.ValueKind == JsonValueKind.String ? v.GetString() : null;
                paint.FontWeight =
                    Array.IndexOf(s_weights, text) is >= 0 and var index ? (index + 1) * 100
                    : v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var weight) && weight is >= 1 and <= 1000 ? weight
                    : throw NotA($"{string.Join(", ", s_weights)}, or a number from 1 to 1000", v);
                return true;

            case CommandsPaint paint when name == "fontSlant":
                paint.FontSlant = v.ValueKind == JsonValueKind.String && Array.IndexOf(s_slants, v.GetString()) is >= 0 and var slant
                    ? slant
                    : throw NotA(string.Join(", ", s_slants), v);
                return true;

            // the theme paints a label when its visual has no paint, the other properties are the ones of the geometry
            case DrawnLabelVisual label when name == "paint":
                label.Paint = IsNull(v) ? null : ReadPaint(v);
                return true;

            // the name in C# is not well written
            case BoxValue box when name == "firstQuartile":
                box.FirtQuartile = ReadDouble(v);
                return true;

            case IInteractable visual when name == "pointerDown":
                SetPointerDown(visual, v);
                return true;

            case StackLayout stack when name == "children":
                stack.Children = ReadChildren(v);
                return true;

            case AbsoluteLayout absolute when name == "children":
                absolute.Children = ReadChildren(v);
                return true;

            case TableLayout table when name == "cells":
                ReadCells(table, v);
                return true;

            case Container container when name == "content":
                container.Content = ReadElement(v);
                return true;

            case Container container when name == "geometry":
                SetProperties(container.Geometry, v);
                return true;

            // a wrong path draws nothing, the one of a template is not known yet
            case VariableSVGPathGeometry when name == "svgPath" && v.ValueKind == JsonValueKind.String:
                var svg = v.GetString()!;
                if (_scope is not null && (svg.Contains('{') || svg.StartsWith('@'))) return false;
                return CommandsPath.Parse(svg) is null ? throw NotA("a SVG path", v) : false;

            case JsonVisual when name == "locationUnit" && _kind != "cartesian" && ReadEnum<MeasureUnit>(v) == MeasureUnit.ChartValues:
                throw Error($"the values of a chart are a place only in a cartesian chart, this one is \"{_kind}\"");

            case SourceGenDrawnView chart when name == "culture":
                (_culture, chart.StartsAtTheRight) = ReadCulture(v);
                chart.Culture = _culture;
                return true;

            case SourceGenChart chart:
                return TrySetCommand(chart, name, v);

            case SourceGenMapChart map:
                return TrySetEvent(map, name, v);

            case ISeries series:
                return TrySetSeries(series, name, v);

            default:
                return false;
        }
    }
}
