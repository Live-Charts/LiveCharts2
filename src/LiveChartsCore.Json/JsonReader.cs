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
using LiveChartsCore.DrawCommands.Painting;
using LiveChartsCore.DrawCommands.VisualElements;
using LiveChartsCore.Measure;
using LiveChartsCore.Painting;

namespace LiveChartsCore.Json;

/// <summary>
/// Reads the values of a JSON. The generated code (see <see cref="JsonTypes"/>) uses the Read method that returns the type of
/// each property, so a property of a new type needs a new method here.
/// </summary>
internal sealed partial class JsonReader
{
    private readonly JsonElement _root;
    private readonly Func<JsonReader, string, Type, Delegate?>? _findFunction;
    private readonly Dictionary<string, JsonElement> _defaults = [];

    // where the reader is, for the errors: the name of a property, or a position in a list
    private readonly List<(string? Name, int Index)> _path = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="JsonReader"/> class.
    /// </summary>
    public JsonReader(JsonElement root, Func<JsonReader, string, Type, Delegate?>? findFunction = null)
    {
        _root = root;
        _findFunction = findFunction;
    }

    public static bool IsNull(JsonElement v) => v.ValueKind == JsonValueKind.Null;

    /// <summary>An error in the place that is being read.</summary>
    public JsonChartException Error(string message)
    {
        var path = string.Empty;

        foreach (var (name, index) in _path)
            path += name is null ? $"[{index}]" : path.Length == 0 ? name : $".{name}";

        return new(path, message);
    }

    /// <summary>A property that C# has, but its values can not be written in a JSON.</summary>
    public JsonChartException NotInJson(string name, string type) =>
        Error(type == "ICommand"
            ? $"the function of a command is \"{name.Replace("Command", string.Empty)}\""
            : $"\"{name}\" is a {type}, it can not be written in a JSON");

    #region simple values

    public bool ReadBool(JsonElement v) =>
        v.ValueKind is JsonValueKind.True or JsonValueKind.False ? v.GetBoolean() : throw NotA("true or false", v);

    /// <summary>A number, or a date, that a chart keeps as a number.</summary>
    public double ReadDouble(JsonElement v)
    {
        if (v.ValueKind == JsonValueKind.Number) return v.GetDouble();
        if (v.ValueKind != JsonValueKind.String) throw NotA("a number", v);

        var text = v.GetString()!;

        return text switch
        {
            "tangent" => LiveCharts.TangentAngle,
            "cotangent" => LiveCharts.CotangentAngle,
            _ => TryParseDate(text, out var date) ? date.Ticks : throw NotA("a number or a date", v)
        };
    }

    public float ReadFloat(JsonElement v) =>
        v.ValueKind == JsonValueKind.Number ? v.GetSingle() : throw NotA("a number", v);

    public int ReadInt(JsonElement v) =>
        v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var value) ? value : throw NotA("an integer number", v);

    public string ReadString(JsonElement v) =>
        v.ValueKind != JsonValueKind.String ? throw NotA("a text", v)
        : _scope is null ? v.GetString()!
        : ReadText(v.GetString()!, _scope);

    public DateTime ReadDate(JsonElement v) =>
        v.ValueKind == JsonValueKind.String && TryParseDate(v.GetString()!, out var date)
            ? date
            : throw NotA("a date (\"2026-01-31\" or \"2026-01-31T18:30:00\")", v);

    /// <summary>A text as "1.12:30:00", 1 day, 12 hours and 30 minutes, or a number of milliseconds.</summary>
    public TimeSpan ReadTime(JsonElement v)
    {
        if (v.ValueKind == JsonValueKind.Number) return TimeSpan.FromMilliseconds(v.GetDouble());

        return v.ValueKind == JsonValueKind.String && TimeSpan.TryParse(v.GetString(), CultureInfo.InvariantCulture, out var time)
            ? time
            : throw NotA("a time (\"1.12:30:00\", or a number of milliseconds)", v);
    }

    /// <summary>The name of a value, "bottom", or many of them, "x|y".</summary>
    public T ReadEnum<T>(JsonElement v)
        where T : struct, Enum
    {
        // Enum.Parse also takes the numbers and the commas, that are not the names of a value
        return v.ValueKind == JsonValueKind.String &&
            v.GetString() is { Length: > 0 } text && char.IsLetter(text[0]) && !text.Contains(',') &&
            Enum.TryParse<T>(text.Replace('|', ','), ignoreCase: true, out var value)
                ? value
                : throw NotA(string.Join(", ", Array.ConvertAll(Enum.GetNames<T>(), JsonNamingPolicy.CamelCase.ConvertName)), v);
    }

    #endregion

    #region values of LiveCharts

    /// <summary>"#f00", "#ff0000", or with the opacity first, "#80ff0000".</summary>
    public LvcColor ReadColor(JsonElement v) =>
        v.ValueKind == JsonValueKind.String && v.GetString() is ['#', ..] text && LvcColor.TryParse(text, out var color)
            ? color
            : throw NotA("a color (\"#2196f3\")", v);

    public LvcPoint ReadPoint(JsonElement v)
    {
        var x = ReadNumbers(v, "a point ([x, y])", 2);
        return new(x[0], x[1]);
    }

    public Padding ReadPadding(JsonElement v)
    {
        var x = ReadSides(v);
        return new(x[0], x[1], x[2], x[3]);
    }

    /// <summary>As a <see cref="ReadPadding"/>, null is a side that the chart calculates.</summary>
    public Margin ReadMargin(JsonElement v)
    {
        var x = ReadSides(v, Margin.Auto);
        return new(x[0], x[1], x[2], x[3]);
    }

    public LvcDropShadow ReadDropShadow(JsonElement v)
    {
        CheckNames(v, "dx", "dy", "sigmaX", "sigmaY", "color");
        return new(
            Read(v, "dx", ReadFloat), Read(v, "dy", ReadFloat), Read(v, "sigmaX", ReadFloat), Read(v, "sigmaY", ReadFloat),
            Read(v, "color", ReadColor));
    }

    /// <summary>A color, or an object with its "type".</summary>
    public Paint ReadPaint(JsonElement v)
    {
        // no paint is also valid there
        if (_scope is not null && v.ValueKind == JsonValueKind.String && TryReadPaint(v.GetString()!, _scope, out var paint)) return paint!;

        return v.ValueKind == JsonValueKind.Object
            ? ReadObject<Paint>(v, string.Empty)
            : v.ValueKind == JsonValueKind.String
                ? new SolidColorPaint(ReadColor(v))
                : throw NotA("a color (\"#2196f3\") or a paint", v);
    }

    #endregion

    #region lists and objects

    /// <summary>A list, the chart sees the items that are added to it later, see <see cref="Apply"/>.</summary>
    public JsonList<T> ReadList<T>(Func<JsonReader, JsonElement, T> read, JsonElement v)
    {
        if (v.ValueKind != JsonValueKind.Array) throw NotA("a list", v);

        var list = new JsonList<T>(this, read);

        foreach (var item in v.EnumerateArray())
        {
            _path.Add((null, list.Count));
            list.Add(read(this, item));
            _path.RemoveAt(_path.Count - 1);
        }

        return list;
    }

    public T[] ReadArray<T>(Func<JsonReader, JsonElement, T> read, JsonElement v)
    {
        var list = ReadList(read, v);
        var array = new T[list.Count];
        list.CopyTo(array, 0);

        return array;
    }

    /// <summary>
    /// An object of the "type" it says.
    /// </summary>
    /// <param name="v">The value.</param>
    /// <param name="property">The property that has the object, some of them do not need the "type".</param>
    public T ReadObject<T>(JsonElement v, string property)
        where T : class
    {
        if (v.ValueKind != JsonValueKind.Object) throw NotA("an object", v);

        var type = v.TryGetProperty("type", out var t) ? Read(v, "type", ReadString) : property switch
        {
            "xAxes" or "yAxes" => "axis",
            "angleAxes" or "radiusAxes" => "polarAxis",
            "sections" => "rectangularSection",
            "drawMarginFrame" => "drawMarginFrame",
            "tooltip" => "tooltip",
            "legend" => "legend",
            _ => null
        };

        object? result;

        if (type is not null)
        {
            result = Create(type, v);
        }
        else
        {
            result = JsonTypes.Create(typeof(T)) ?? throw Error("it needs a \"type\"");
            SetProperties(result, v);
        }

        if (result is not T) throw Error($"a \"{type}\" can not be here");
        if (result is ISeries series) CheckSeries(series);

        return (T)result;
    }

    /// <summary>Sets the properties of an object, a name that it does not have is an error.</summary>
    /// <param name="target">The object.</param>
    /// <param name="v">The JSON of the object.</param>
    /// <param name="others">The names that are not properties, who calls this method reads them.</param>
    public void SetProperties(object target, JsonElement v, params string[] others)
    {
        if (v.ValueKind != JsonValueKind.Object) throw NotA("an object", v);


        foreach (var property in v.EnumerateObject())
        {
            var name = property.Name;
            if (name == "type" || Array.IndexOf(others, name) >= 0) continue;

            _path.Add((name, 0));

            try
            {
                if (!TrySetProperty(target, name, property.Value))
                    throw Error($"there is no property with this name{(v.TryGetProperty("type", out var type) ? $" in \"{type}\"" : string.Empty)}");
            }
            catch (Exception e) when (e is not JsonChartException)
            {
                // LiveCharts does not accept the value
                throw Error(e.Message);
            }

            _path.RemoveAt(_path.Count - 1);
        }
    }

    /// <summary>Sets a property, false when the object does not have it.</summary>
    private bool TrySetProperty(object target, string name, JsonElement v)
    {
        if (TrySetOther(target, name, v)) return true;
        if (target is DrawnLabelVisual label) target = label.Label;

        return FindType(target).Set(target, name, v, this);
    }

    private JsonTypes.Accessors FindType(object target) =>
        JsonTypes.Find(target) ?? throw Error($"a {target.GetType().Name.Split('`')[0]} is not from the JSON, set a new one");

    /// <summary>A property that must be there.</summary>
    private T Read<T>(JsonElement v, string name, Func<JsonElement, T> read)
    {
        if (v.ValueKind != JsonValueKind.Object) throw NotA("an object", v);
        if (!v.TryGetProperty(name, out var value)) throw Error($"it needs \"{name}\"");

        _path.Add((name, 0));
        var result = read(value);
        _path.RemoveAt(_path.Count - 1);

        return result;
    }

    /// <summary>A property that can be missing.</summary>
    private T Read<T>(JsonElement v, string name, Func<JsonElement, T> read, T missing) =>
        v.TryGetProperty(name, out _) ? Read(v, name, read) : missing;

    private void CheckNames(JsonElement v, params string[] names)
    {
        if (v.ValueKind != JsonValueKind.Object) throw NotA("an object", v);

        foreach (var property in v.EnumerateObject())
            if (property.Name != "type" && Array.IndexOf(names, property.Name) < 0)
                throw Error($"\"{property.Name}\" is not one of its names: {string.Join(", ", names)}");
    }

    #endregion

    private JsonChartException NotA(string expected, JsonElement v)
    {
        if (v.ValueKind == JsonValueKind.String && v.GetString() is ['$', .. var resource])
            return Error($"there is no \"{resource}\" in the resources");

        var text = v.GetRawText();
        return Error($"{(text.Length > 60 ? text[..60] + "..." : text)} is not {expected}");
    }

    /// <summary>A number for the four sides, [horizontal, vertical], or [left, top, right, bottom].</summary>
    private float[] ReadSides(JsonElement v, float? missing = null)
    {
        const string expected = "a number, [horizontal, vertical] or [left, top, right, bottom]";

        if (v.ValueKind == JsonValueKind.Number)
        {
            var all = v.GetSingle();
            return [all, all, all, all];
        }

        if (v.ValueKind != JsonValueKind.Array) throw NotA(expected, v);

        var x = ReadNumbers(v, expected, v.GetArrayLength() == 2 ? 2 : 4, missing);
        return x.Length == 2 ? [x[0], x[1], x[0], x[1]] : x;
    }

    private float[] ReadNumbers(JsonElement v, string expected, int count, float? missing = null)
    {
        if (v.ValueKind != JsonValueKind.Array || v.GetArrayLength() != count) throw NotA(expected, v);

        var numbers = new float[count];
        var i = 0;

        foreach (var item in v.EnumerateArray())
            numbers[i++] =
                item.ValueKind == JsonValueKind.Number ? item.GetSingle()
                : IsNull(item) && missing is not null ? missing.Value
                : throw NotA(expected, v);

        return numbers;
    }

    /// <summary>An ISO 8601 date. A chart has no time zones, it shows the hour that is written.</summary>
    internal static bool TryParseDate(string text, out DateTime date) =>
        DateTime.TryParseExact(
            IsMarked(text) ? text[1..] : text, ["yyyy-MM-dd", "yyyy-MM-ddTHH:mm", "yyyy-MM-ddTHH:mm:ss", "yyyy-MM-ddTHH:mm:ss.FFFFFFF"],
            CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

    /// <summary>
    /// A language with its own dates writes "@2026-01-31T18:30:00", to know which texts of an object of the user are dates when it
    /// reads them again.
    /// </summary>
    internal static bool IsMarked(string text) => text is ['@', >= '0' and <= '9', ..];

    /// <summary>
    /// Runs something that is not part of what is being read: a function that LiveCharts calls while it reads can use the chart.
    /// </summary>
    private T Apart<T>(Func<T> action)
    {
        var (scope, path) = (_scope, _path.ToArray());
        _scope = null;
        _path.Clear();

        try
        {
            return action();
        }
        finally
        {
            _scope = scope;
            _path.Clear();
            _path.AddRange(path);
        }
    }
}
