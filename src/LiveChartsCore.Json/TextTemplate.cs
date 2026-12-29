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
using System.Text;
using LiveChartsCore.Defaults;
using LiveChartsCore.DrawCommands;
using LiveChartsCore.Geo;
using LiveChartsCore.Kernel;
using LiveChartsCore.Kernel.Sketches;

namespace LiveChartsCore.Json;

/// <summary>
/// A text with values, "{series}: {value:N2} kg". A value is a name, and it can have a format of .NET, it is not a calculation.
/// </summary>
internal sealed class TextTemplate
{
    private const string Model = "model.";

    private static readonly string[] s_ofAPoint =
    [
        "value", "label", "valueLabel", "index", "series", "model", "stacked.share", "stacked.total", "stacked.start", "stacked.end"
    ];

    // a part without a name is only text
    private readonly List<(string? Name, string? Text)> _parts = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="TextTemplate"/> class.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="source">The type of the object that has the values.</param>
    /// <param name="property">The property that has the text.</param>
    /// <param name="reader">The reader.</param>
    public TextTemplate(string text, Type source, string property, JsonReader reader)
    {
        var literal = new StringBuilder();

        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] is '{' or '}' && i + 1 < text.Length && text[i + 1] == text[i])
            {
                _ = literal.Append(text[i++]);
                continue;
            }

            if (text[i] != '{')
            {
                _ = literal.Append(text[i]);
                continue;
            }

            var end = text.IndexOf('}', i);
            if (end < 0) throw reader.Error($"a \"}}\" is missing in \"{text}\"");

            var part = text[(i + 1)..end];
            var colon = part.IndexOf(':');
            var name = colon < 0 ? part : part[..colon];
            var format = colon < 0 ? null : part[(colon + 1)..];

            CheckName(name, source, property, reader);
            if (format is not null) CheckFormat(format, source, reader);

            if (literal.Length > 0) _parts.Add((null, literal.ToString()));
            _ = literal.Clear();
            _parts.Add((name, format));
            i = end;
        }

        if (literal.Length > 0) _parts.Add((null, literal.ToString()));
    }

    /// <summary>Writes the text.</summary>
    public string Write(object source, CultureInfo culture)
    {
        // the point of a null value, the chart does not show its text
        if (source is ChartPoint { Context.Series: null }) return string.Empty;

        var text = new StringBuilder();

        foreach (var (name, content) in _parts)
            _ = text.Append(name is null ? content : Format(GetValue(source, name), content, culture));

        return text.ToString();
    }

    private static void CheckName(string name, Type source, string property, JsonReader reader)
    {
        string[] names = source == typeof(ChartPoint) ? s_ofAPoint : source == typeof(GeoTooltipValue) ? ["value", "series"] : source == typeof(LegendItem) ? ["series", "visible", "index"] : ["value"];

        if (Array.IndexOf(names, name) < 0 && !(source == typeof(ChartPoint) && name.StartsWith(Model, StringComparison.Ordinal)))
            throw reader.Error($"\"{{{name}}}\" is not one of its values: {string.Join(", ", names)}. A calculation is a function, \"@myFunction\"");

        // the text would need itself
        if ((name is "label" && property == "xToolTipLabelFormatter") ||
            (name is "valueLabel" && property is "xToolTipLabelFormatter" or "yToolTipLabelFormatter" or "toolTipLabelFormatter"))
            throw reader.Error($"\"{{{name}}}\" can not be here, it is the text that this property writes");
    }

    // the type of the value of a point is not known yet, it is a date when its axis has dates
    private static void CheckFormat(string format, Type source, JsonReader reader)
    {
        // "c" is also how .NET writes a time
        var canBeATime = format == "c" && (source == typeof(TimeSpan) || source == typeof(ChartPoint));

        if (!canBeATime && format is ['C' or 'c', .. var digits] && (digits.Length == 0 || int.TryParse(digits, NumberStyles.None, null, out _)))
            throw reader.Error($"the format \"{format}\" does not say which currency, write its symbol: \"${{value:N2}}\"");

        var isValid =
            source == typeof(DateTime) ? IsValid(DateTime.UnixEpoch)
            : source == typeof(TimeSpan) ? IsValid(TimeSpan.Zero)
            : IsValid(1.5) || (source == typeof(ChartPoint) && (IsValid(DateTime.UnixEpoch) || IsValid(TimeSpan.Zero)));

        if (!isValid) throw reader.Error($"\"{format}\" is not a format");

        bool IsValid(IFormattable value)
        {
            try
            {
                _ = value.ToString(format, CultureInfo.InvariantCulture);
                return true;
            }
            catch (FormatException)
            {
                return false;
            }
        }
    }

    private static string Format(object? value, string? format, CultureInfo culture)
    {
        // a date of an object of the user
        if (format is not null && value is string text && JsonReader.TryParseDate(text, out var date)) value = date;

        try
        {
            return value is IFormattable formattable ? formattable.ToString(format, culture) : value?.ToString() ?? string.Empty;
        }
        catch (FormatException)
        {
            throw new FormatException($"the format \"{format}\" can not write {value}");
        }
    }

    private static object? GetValue(object source, string name) => source switch
    {
        ChartPoint point => GetValue(point, name),
        LegendItem item => name == "series" ? item.Series.Name : name == "index" ? item.Index : item.Series.IsVisible,
        GeoTooltipValue land => name == "series" ? land.Series.Name : land.Value,
        _ => source
    };

    /// <summary>A value of a point, by its name.</summary>
    public static object? GetValue(ChartPoint point, string name)
    {
        var series = point.Context.Series;

        return name switch
        {
            "value" => ToDate(point.Coordinate.PrimaryValue, GetAxis(point, isPrimary: true)),
            "label" => GetToolTipText(series.GetSecondaryToolTipText(point)),
            "valueLabel" => GetToolTipText(series.GetPrimaryToolTipText(point)),
            "index" => point.Index,
            "series" => series.Name,
            "model" => point.Context.DataSource,
            "stacked.share" => point.StackedValue?.Share,
            "stacked.total" => point.StackedValue?.Total,
            "stacked.start" => point.StackedValue?.Start,
            "stacked.end" => point.StackedValue?.End,
            _ => GetMember(point, name[Model.Length..])
        };
    }

    /// <summary>"model.address.city", it is empty when the object does not have it.</summary>
    private static object? GetMember(ChartPoint point, string path)
    {
        var value = point.Context.DataSource;

        foreach (var name in path.Split('.'))
        {
            if (value is null) return null;

            if (value is SpecModel model) _ = model.TryGetValue(name, out value);
            else if (JsonTypes.Find(value) is { } type) _ = type.Get(value, name, out value);
            else return null;
        }

        // the types of LiveCharts have a date as a number
        return value is double number && point.Context.DataSource is ObservablePoint or WeightedPoint or RangeValue
            ? path == "weight" ? number : ToDate(number, GetAxis(point, isPrimary: path != "x"))
            : value;
    }

    // the default tooltip does not show it
    private static string? GetToolTipText(string? text) => text == LiveCharts.IgnoreToolTipLabel ? null : text;

    private static ICartesianAxis? GetAxis(ChartPoint point, bool isPrimary)
    {
        if (point.Context.Series is not ICartesianSeries series || point.Context.Chart.CoreChart is not CartesianChartEngine chart) return null;

        var isHorizontal = (series.SeriesProperties & SeriesProperties.PrimaryAxisHorizontalOrientation) != 0;

        return isPrimary == isHorizontal ? chart.XAxes[series.ScalesXAt] : chart.YAxes[series.ScalesYAt];
    }

    public static object ToDate(double value, ICartesianAxis? axis) => axis switch
    {
        DateTimeAxis when value >= 0 && value <= DateTime.MaxValue.Ticks => new DateTime((long)value),
        TimeSpanAxis when Math.Abs(value) < long.MaxValue => new TimeSpan((long)value),
        _ => value
    };
}
