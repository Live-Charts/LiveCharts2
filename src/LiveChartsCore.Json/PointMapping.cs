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
using LiveChartsCore.Kernel;

namespace LiveChartsCore.Json;

/// <summary>
/// The "mapping" of a series, where the objects of the user go in the chart:
/// <code>"mapping": { "x": "index", "y": "model.people" }</code>
/// Each value is a name, "index" or a property of the object, it is not a calculation.
/// </summary>
internal sealed class PointMapping
{
    private const string Model = "model";

    private readonly JsonReader _reader;

    private readonly Func<object, int, double?> _x;
    private readonly Func<object, int, double?>? _y, _weight, _high, _open, _close, _low;

    /// <summary>
    /// Initializes a new instance of the <see cref="PointMapping"/> class.
    /// </summary>
    public PointMapping(JsonElement v, JsonReader reader)
    {
        if (v.ValueKind != JsonValueKind.Object) throw reader.Error("a mapping is an object: { \"x\": \"index\", \"y\": \"model.people\" }");

        _reader = reader;
        _x = static (_, index) => index;

        foreach (var property in v.EnumerateObject())
        {
            var value = GetValue(property, reader);

            switch (property.Name)
            {
                case "x": _x = value; break;
                case "y": _y = value; break;
                case "weight": _weight = value; break;
                case "high": _high = value; break;
                case "open": _open = value; break;
                case "close": _close = value; break;
                case "low": _low = value; break;
                default: throw reader.Error($"\"{property.Name}\" is not one of its names: x, y, weight, high, open, close, low");
            }
        }

        var isFinancial = _high is not null && _open is not null && _close is not null && _low is not null;
        if (_y is null && !isFinancial) throw reader.Error("it needs \"y\", or \"high\", \"open\", \"close\" and \"low\"");
    }

    /// <summary>The place of an object in the chart, empty when it has no value.</summary>
    public Coordinate GetCoordinate(object? model, int index)
    {
        if (model is null || _x(model, index) is not { } x) return Coordinate.Empty;

        if (_y is null)
        {
            return (_high!(model, index), _open!(model, index), _close!(model, index), _low!(model, index)) is ({ } high, { } open, { } close, { } low)
                ? new(x, high, open, close, low)
                : Coordinate.Empty;
        }

        if (_y(model, index) is not { } y) return Coordinate.Empty;

        return _weight is null ? new(x, y) : new(x, y, _weight(model, index) ?? 0);
    }

    private Func<object, int, double?> GetValue(JsonProperty property, JsonReader reader)
    {
        var name = property.Value.ValueKind == JsonValueKind.String ? property.Value.GetString()! : string.Empty;

        if (name == "index") return static (_, index) => index;
        if (name == Model) return (model, _) => ToNumber(model, name);

        if (!name.StartsWith(Model + ".", StringComparison.Ordinal))
            throw reader.Error($"\"{property.Name}\" is {property.Value.GetRawText()}, it must be \"index\", \"model\" or a property of the model, \"model.people\"");

        var path = name.Split('.')[1..];

        return (model, _) =>
        {
            object? value = model;

            // null is a gap, but an object without the property is a mistake in the name
            foreach (var part in path)
            {
                if (value is null) break;
                if (value is not SpecModel x || !x.TryGetValue(part, out value))
                    throw _reader.Error($"it has no \"{part}\", the mapping needs \"{name}\"");
            }

            return ToNumber(value, name);
        };
    }

    // a date is the number that the chart keeps for it
    private double? ToNumber(object? value, string name) => value switch
    {
        null => null,
        double number => number,
        string text when JsonReader.TryParseDate(text, out var date) => date.Ticks,
        _ => throw _reader.Error($"its \"{name}\" is not a number or a date")
    };
}
