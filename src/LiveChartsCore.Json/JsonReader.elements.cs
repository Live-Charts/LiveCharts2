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

using System.Text.Json;
using LiveChartsCore.Drawing;
using LiveChartsCore.Drawing.Layouts;
using LiveChartsCore.DrawCommands;
using LiveChartsCore.DrawCommands.Drawing;
using LiveChartsCore.DrawCommands.Drawing.Geometries;
using LiveChartsCore.DrawCommands.Drawing.Layouts;
using LiveChartsCore.DrawCommands.Painting;
using LiveChartsCore.Geo;
using LiveChartsCore.Kernel;
using LiveChartsCore.Measure;
using LiveChartsCore.Painting;
using LiveChartsCore.Themes;
using LiveChartsCore.VisualElements;

namespace LiveChartsCore.Json;

// the elements that are drawn: in the chart, in a tooltip, in a legend or in a data label
internal sealed partial class JsonReader
{
    // to find the errors, before there is a chart
    private static readonly SolidColorPaint s_anyPaint = new();
    private static readonly Theme s_anyTheme = new()
    {
        TooltipTextPaint = s_anyPaint,
        TooltipBackgroundPaint = s_anyPaint,
        LegendTextPaint = s_anyPaint,
        LegendBackgroundPaint = s_anyPaint
    };

    // where the elements are created, null for the ones that are always in the chart
    private ElementScope? _scope;

    private IDrawnElement<CommandsDrawingContext> ReadElement(JsonElement v) =>
        ReadObject<IDrawnElement<CommandsDrawingContext>>(v, string.Empty);

    /// <summary>LiveCharts can not measure a text without a paint. When a function returns none it is the one of the theme, or the one of the data label.</summary>
    private LabelGeometry CreateLabel(JsonElement v)
    {
        var label = (LabelGeometry)SetProperties("labelGeometry", new LabelGeometry(), v);

        label.Paint ??= _scope?.TextPaint;

        return label.Paint is null
            ? throw Error("a text needs a \"paint\", a color or a paint of the theme (\"$theme.tooltipTextPaint\")")
            : label;
    }

    #region layouts

    /// <summary>The "children" of a layout, { "type": "items" } is one element for each item.</summary>
    private List<IDrawnElement<CommandsDrawingContext>> ReadChildren(JsonElement v)
    {
        if (v.ValueKind != JsonValueKind.Array) throw NotA("a list", v);

        var children = new List<IDrawnElement<CommandsDrawingContext>>();
        var i = 0;

        foreach (var item in v.EnumerateArray())
        {
            _path.Add((null, i++));
            if (IsItems(item)) children.AddRange(ReadItems(item, ReadElement));
            else children.Add(ReadElement(item));
            _path.RemoveAt(_path.Count - 1);
        }

        return children;
    }

    /// <summary>
    /// The "cells" of a table, { "row": 1, "type": "items" } is one row for each item, and the rows below it move down.
    /// </summary>
    private void ReadCells(TableLayout table, JsonElement v)
    {
        if (v.ValueKind != JsonValueKind.Array) throw NotA("a list", v);

        foreach (var cell in table.Cells) table.RemoveChildAt(cell.Row, cell.Column);

        var i = 0;

        foreach (var item in v.EnumerateArray())
        {
            _path.Add((null, i++));

            if (item.ValueKind != JsonValueKind.Object) throw NotA("a cell, { \"row\", \"column\", \"content\" }", item);
            var row = Read(item, "row", ReadPosition);

            foreach (var other in v.EnumerateArray())
                if (IsItems(other) && other.TryGetProperty("row", out var r) && r.TryGetInt32(out var above) && above < item.GetProperty("row").GetInt32())
                    row += (_scope?.Template?.Items.Count ?? 1) - 1;

            if (IsItems(item))
                foreach (var _ in ReadItems(item, x => ReadRow(table, x, row++), "row")) { }
            else
                ReadCell(table, item, row, "row", "column", "content", "horizontalAlign", "verticalAlign");

            _path.RemoveAt(_path.Count - 1);
        }
    }

    /// <summary>The "itemTemplate" of a table, a { "type": "tableRow" } with the cells of an item.</summary>
    private bool ReadRow(TableLayout table, JsonElement v, int row)
    {
        if (v.ValueKind != JsonValueKind.Object || !v.TryGetProperty("type", out var type) || type.ValueKind != JsonValueKind.String || type.GetString() != "tableRow")
            throw Error("the items of a table are rows, { \"type\": \"tableRow\", \"cells\": [] }");

        CheckNames(v, "cells");

        return Read(v, "cells", cells =>
        {
            if (cells.ValueKind != JsonValueKind.Array) throw NotA("a list", cells);
            var i = 0;

            foreach (var cell in cells.EnumerateArray())
            {
                _path.Add((null, i++));
                ReadCell(table, cell, row, "column", "content", "horizontalAlign", "verticalAlign");
                _path.RemoveAt(_path.Count - 1);
            }

            return true;
        });
    }

    private void ReadCell(TableLayout table, JsonElement v, int row, params string[] names)
    {
        CheckNames(v, names);

        _ = table.AddChild(
            Read(v, "content", ReadElement), row, Read(v, "column", ReadPosition),
            Read(v, "horizontalAlign", x => (Align?)ReadEnum<Align>(x), null), Read(v, "verticalAlign", x => (Align?)ReadEnum<Align>(x), null));
    }

    private int ReadPosition(JsonElement v) => ReadInt(v) is >= 0 and var position ? position : throw NotA("a position, the first one is 0", v);

    private static bool IsItems(JsonElement v) =>
        v.ValueKind == JsonValueKind.Object && v.TryGetProperty("type", out var type) &&
        type.ValueKind == JsonValueKind.String && type.GetString() == "items";

    /// <summary>Reads the "itemTemplate" for each item.</summary>
    private List<T> ReadItems<T>(JsonElement v, Func<JsonElement, T> read, params string[] names)
    {
        CheckNames(v, names);

        if (_scope?.Template is not { } template)
            throw Error("\"items\" is only for the \"content\" of a tooltip or a legend that has an \"itemTemplate\"");

        _scope.AreItemsUsed = true;
        var items = new List<T>();

        foreach (var item in template.Items) items.Add(In(item, template.Path, () => read(template.Json)));

        return items;
    }

    #endregion

    #region tooltips, legends and data labels

    private static readonly string[] s_tooltip = ["id", "content", "itemTemplate", "wedge", "easing", "animationsSpeed"];
    private static readonly string[] s_box = ["fill", "stroke", "wedgeThickness", "borderRadius"];
    private static readonly string[] s_legend = ["id", "content", "itemTemplate", "easing", "animationsSpeed"];

    private JsonTooltip CreateTooltip(JsonElement v)
    {
        CheckNames(v, [.. s_tooltip, .. s_box]);

        // the document of the JSON is not kept
        var (json, path) = (v.Clone(), _path.ToArray());

        SetBox(new PopUpGeometry(), json, path, null);
        _ = ReadContent(json, path, new(ElementSource.Points), [new(ElementSource.Point)]);

        return new(this, json, path);
    }

    private JsonLegend CreateLegend(JsonElement v)
    {
        if (_kind == "map") throw Error("the legend of a map is a \"heatLegend\"");

        CheckNames(v, s_legend);

        var (json, path) = (v.Clone(), _path.ToArray());
        _ = ReadContent(json, path, new(ElementSource.None), [new(ElementSource.Series)]);

        return new(this, json, path);
    }

    /// <summary>Sets the properties of the box of a tooltip, its theme can change later.</summary>
    public void SetBox(PopUpGeometry box, JsonElement v, (string?, int)[] path, Chart? chart) =>
        In(new(ElementSource.None, chart), path, () => { SetProperties(box, v, s_tooltip); return true; });

    /// <summary>What a tooltip shows, null when it is the default content.</summary>
    public Layout<CommandsDrawingContext>? ReadTooltip(JsonElement v, (string?, int)[] path, IEnumerable<ChartPoint> foundPoints, Chart chart)
    {
        var textPaint = chart.GetTheme().TooltipTextPaint;
        var points = new List<ChartPoint>(foundPoints);
        var items = new List<ElementScope>();

        foreach (var point in points)
            items.Add(new(ElementSource.Point, chart) { Values = point, Series = point.Context.Series, TextPaint = textPaint });

        var content = new ElementScope(ElementSource.Points, chart)
        {
            Values = points.Count > 0 ? points[0] : null,
            Points = points,
            TextPaint = textPaint
        };

        return ReadContent(v, path, content, items);
    }

    /// <summary>What a legend shows, null when it is the default content.</summary>
    public Layout<CommandsDrawingContext>? ReadLegend(JsonElement v, (string?, int)[] path, Chart chart)
    {
        var items = new List<ElementScope>();

        foreach (var series in chart.Series)
            if (series.IsVisibleAtLegend)
                items.Add(new(ElementSource.Series, chart) { Values = new LegendItem(series, items.Count), Series = series });

        return ReadContent(v, path, new(ElementSource.None, chart), items);
    }

    private Layout<CommandsDrawingContext>? ReadContent(JsonElement v, (string?, int)[] path, ElementScope content, List<ElementScope> items)
    {
        if (v.TryGetProperty("itemTemplate", out var template))
            content.Template = (template, [.. path, ("itemTemplate", 0)], items);

        return In(content, path, () =>
        {
            if (!v.TryGetProperty("content", out _))
            {
                if (content.Template is null) return null;

                return new StackLayout
                {
                    Orientation = ContainerOrientation.Vertical,
                    HorizontalAlignment = Align.Middle,
                    VerticalAlignment = Align.Middle,
                    Children = ReadItems(JsonDocument.Parse("{}").RootElement, ReadElement)
                };
            }

            var layout = Read(v, "content", x => ReadElement(x) as Layout<CommandsDrawingContext> ??
                throw Error("it is a layout: stackLayout, tableLayout, absoluteLayout, container"));

            return content.Template is null || content.AreItemsUsed
                ? layout
                : throw Error("the \"itemTemplate\" is not used, { \"type\": \"items\" } is the place of the items in the \"content\"");
        });
    }

    /// <summary>The element that a series draws in the place of the text of its labels, and the properties of the labels.</summary>
    private void SetDataLabel(ISeries series, JsonElement v)
    {
        if ((series.SeriesProperties & SeriesProperties.Sankey) != 0 || series is TreemapSeries<object, RoundedRectangleGeometry, PointLabel>)
            throw Error("this series has no \"dataLabel\"");

        var (json, path) = (v.Clone(), _path.ToArray());
        Set(new(), new(ElementSource.Point) { TextPaint = s_anyPaint });

        // as in C#, the labels are created by the series, and changed when its points are measured
        series.PointMeasured += point =>
        {
            if (point.Context.Label is PointLabel label)
                Set(label, new(ElementSource.Point, point.Context.Chart.CoreChart) { Values = point, Series = series, TextPaint = label.Paint });
        };

        void Set(PointLabel label, ElementScope scope) => In(scope, path, () =>
        {
            SetProperties(label, json, "content");
            if (json.TryGetProperty("content", out _)) label.SetContent(Read(json, "content", ReadElement));
            return true;
        });
    }

    /// <summary>The symbol of a series, as in the default tooltip.</summary>
    private object CreateMiniature(JsonElement v)
    {
        if (_scope is null or { Source: ElementSource.None or ElementSource.Points })
            throw Error("a \"miniature\" is the symbol of a series, it is only for the \"itemTemplate\" of a tooltip or a legend, and for a \"dataLabel\"");

        if (_scope.IsCheck)
        {
            var any = new RectangleGeometry();
            SetProperties(any, v);
            return any;
        }

        var miniature = _scope.Series!.GetMiniatureGeometry(_scope.Values as ChartPoint);

        // the names are already checked, but the symbol of a line has no size, for example
        foreach (var property in v.EnumerateObject())
            if (property.Name != "type") _ = TrySetProperty(miniature, property.Name, property.Value);

        return miniature;
    }

    #endregion

    #region values that depend on what is shown

    /// <summary>A text with the values of what is shown, "{series}: {value:N2}", or the function that writes it.</summary>
    private string ReadText(string text, ElementScope scope)
    {
        if (text is ['@', _, ..]) return Call<string>(text[1..], scope) ?? string.Empty;
        if (!text.Contains('{') && !text.Contains('}')) return text;

        var type = scope.Source switch
        {
            ElementSource.Point or ElementSource.Points => typeof(ChartPoint),
            ElementSource.Series => typeof(LegendItem),
            _ => throw Error("there are no values here, the ones of each series are in the \"itemTemplate\"")
        };

        var template = new TextTemplate(text, type, _path[^1].Name ?? string.Empty, this);

        return scope.IsCheck || scope.Values is null ? string.Empty : template.Write(scope.Values, _culture);
    }

    /// <summary>A paint of the theme, "$theme.tooltipTextPaint", or the function that returns it. False when it is other paint.</summary>
    private bool TryReadPaint(string text, ElementScope scope, out Paint? paint)
    {
        paint = null;

        if (text is ['@', _, ..])
        {
            paint = Call<Paint>(text[1..], scope) ?? (scope.IsCheck ? s_anyPaint : null);
            return true;
        }

        const string themePrefix = "$theme.";
        if (!text.StartsWith(themePrefix, StringComparison.Ordinal)) return false;

        var theme = scope.Chart?.GetTheme() ?? s_anyTheme;

        paint = text[themePrefix.Length..] switch
        {
            "tooltipTextPaint" => theme.TooltipTextPaint,
            "tooltipBackgroundPaint" => theme.TooltipBackgroundPaint,
            "legendTextPaint" => theme.LegendTextPaint,
            "legendBackgroundPaint" => theme.LegendBackgroundPaint,
            _ => throw Error($"\"{text}\" is not a paint of the theme: tooltipTextPaint, tooltipBackgroundPaint, legendTextPaint, legendBackgroundPaint")
        };

        return true;
    }

    /// <summary>Calls a function with what is shown: a point, or all the points in the "content" of a tooltip.</summary>
    private T? Call<T>(string name, ElementScope scope)
        where T : class
    {
        switch (scope.Source)
        {
            case ElementSource.Point:
                var ofAPoint = Find(name, typeof(Func<ChartPoint, T>)) as Func<ChartPoint, T?> ?? throw NotThisFunction(name, typeof(Func<ChartPoint, T>));
                return scope.IsCheck ? null : ofAPoint((ChartPoint)scope.Values!);

            case ElementSource.Points:
                var ofAll = Find(name, typeof(Func<IEnumerable<ChartPoint>, T>)) as Func<IEnumerable<ChartPoint>, T?> ??
                    throw NotThisFunction(name, typeof(Func<IEnumerable<ChartPoint>, T>));
                return scope.IsCheck ? null : ofAll(scope.Points);

            default:
                throw Error($"\"@{name}\" can not be here, the functions are for the points of a tooltip or a \"dataLabel\"");
        }
    }

    /// <summary>Reads something in other place, for the values and for the errors.</summary>
    private T In<T>(ElementScope scope, (string?, int)[] path, Func<T> read)
    {
        var (oldScope, oldPath) = (_scope, _path.ToArray());

        _scope = scope;
        SetPath(path);

        try
        {
            return read();
        }
        finally
        {
            _scope = oldScope;
            SetPath(oldPath);
        }

        void SetPath((string?, int)[] value)
        {
            _path.Clear();
            _path.AddRange(value);
        }
    }

    #endregion

    #region visual elements

    private JsonVisual CreateVisual(JsonElement v) =>
        (JsonVisual)SetProperties("visual", new JsonVisual(Read(v, "element", ReadElement)), v, "element");

    /// <summary>A visual in a place of a map.</summary>
    private GeoVisualElement CreateGeoVisual(JsonElement v)
    {
        if (_kind != "map") throw Error($"a \"geoVisual\" needs \"chart\": \"map\", this chart is \"{_kind}\"");

        var visual = Read(v, "visual", x =>
        {
            var result = ReadObject<Visual>(x, string.Empty);
            return x.TryGetProperty("pointerDown", out _) ? throw Error("LiveCharts has no \"pointerDown\" in the places of a map") : result;
        });

        return (GeoVisualElement)SetProperties("geoVisual", new GeoVisualElement(visual), v, "visual");
    }

    #endregion
}
