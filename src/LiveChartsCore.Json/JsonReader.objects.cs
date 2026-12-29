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
using LiveChartsCore.Drawing;
using LiveChartsCore.DrawCommands;
using LiveChartsCore.DrawCommands.Drawing.Geometries;
using LiveChartsCore.DrawCommands.Painting;
using LiveChartsCore.DrawCommands.Painting.Effects;
using LiveChartsCore.DrawCommands.Painting.ImageFilters;
using LiveChartsCore.DrawCommands.VisualElements;
using LiveChartsCore.Geo;
using LiveChartsCore.Kernel.Sketches;
using LiveChartsCore.Painting;
using LiveChartsGeneratedCode;

namespace LiveChartsCore.Json;

// the chart, and the objects that need something more than a new object and its properties
internal sealed partial class JsonReader
{
    private static readonly string[] s_weights =
        ["thin", "extraLight", "light", "normal", "medium", "semiBold", "bold", "extraBold", "black", "extraBlack"];

    /// <summary>Creates the chart.</summary>
    public SourceGenDrawnView ReadChart()
    {
        if (_root.ValueKind != JsonValueKind.Object) throw NotA("an object", _root);

        var root = Resources.Replace(_root, this);
        var kind = Read(root, "chart", ReadString, "cartesian");

        SourceGenDrawnView chart = kind switch
        {
            "cartesian" => new CartesianChart(),
            "pie" => new PieChart(),
            "polar" => new PolarChart(),
            "map" => new GeoMap(),
            "treemap" => new TreemapChart(),
            "sankey" => new SankeyChart(),
            _ => throw Error($"\"{kind}\" is not a kind of chart: cartesian, pie, polar, map, treemap, sankey")
        };

        // a chart has a "chart", not a "type"; SetProperties skips that name in the other objects
        if (root.TryGetProperty("type", out var type))
            throw Error($"a chart has no \"type\", its kind is \"chart\": {type.GetRawText()}");

        if (root.TryGetProperty("defaults", out var defaults))
        {
            if (defaults.ValueKind != JsonValueKind.Object) throw NotA("an object", defaults);
            foreach (var item in defaults.EnumerateObject()) _defaults[item.Name] = item.Value;
        }

        SetProperties(chart, root, "chart", "resources", "defaults");

        if (chart is IChartView { Series: { } all }) CheckSeries(kind, all);
        if (chart is PieChart pie) SetGaugeRings(pie);

        return chart;
    }

    private object Create(string type, JsonElement v)
    {
        switch (type)
        {
            case "dateTimeAxis":
                return SetProperties(type, new DateTimeAxis(
                    Read(v, "interval", ReadTime, TimeSpan.FromDays(1)),
                    static date => date.ToString("d", CultureInfo.InvariantCulture)), v, "interval");

            case "timeSpanAxis":
                return SetProperties(type, new TimeSpanAxis(
                    Read(v, "interval", ReadTime, TimeSpan.FromMilliseconds(1)),
                    static time => time.ToString("fff", CultureInfo.InvariantCulture) + "ms"), v, "interval");

            case "logarithmicAxis":
                return SetProperties(type, new LogarithmicAxis(Read(v, "logBase", ReadDouble, 10)), v, "logBase");

            case "label":
                // as the label of XAML, its properties are the ones of the geometry
                var label = new DrawnLabelVisual();
                _ = SetProperties(type, label.Label, v);
                // the theme paints a label when its visual has no paint
                if (label.Label.Paint is { } paint) label.Paint = paint;
                return label;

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

    /// <summary>The weight and the slant are numbers in C#, in the JSON they are the names that XAML has.</summary>
    private bool TrySetFont(CommandsPaint paint, string name, JsonElement v)
    {
        if (name is not ("fontWeight" or "fontSlant")) return false;

        var text = v.ValueKind == JsonValueKind.String ? v.GetString() : null;

        if (name == "fontSlant")
        {
            paint.FontSlant = Array.IndexOf(["upright", "italic", "oblique"], text) is >= 0 and var slant
                ? slant
                : throw NotA("upright, italic, oblique", v);
            return true;
        }

        paint.FontWeight =
            Array.IndexOf(s_weights, text) is >= 0 and var index ? (index + 1) * 100
            : v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var weight) && weight is >= 1 and <= 1000 ? weight
            : throw NotA($"{string.Join(", ", s_weights)}, or a number from 1 to 1000", v);

        return true;
    }
}
