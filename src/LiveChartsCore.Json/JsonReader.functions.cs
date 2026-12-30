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

using System.Text;
using System.Text.Json;
using System.Windows.Input;
using LiveChartsCore.Drawing;
using LiveChartsCore.DrawCommands.Drawing.Geometries;
using LiveChartsCore.Kernel;
using LiveChartsCore.Kernel.Events;
using LiveChartsCore.VisualElements;
using LiveChartsCore.VisualStates;
using LiveChartsGeneratedCode;

namespace LiveChartsCore.Json;

// the functions, a JSON only has their names: "labeler": "@money"
internal sealed partial class JsonReader
{
    private readonly Dictionary<string, Delegate?> _mapEvents = [];

    /// <summary>
    /// The function that a "@name" is, or the one that writes a text, "{value:N2}". It is the same delegate that the property takes in C#. A function of a
    /// <see cref="ChartPoint"/> is also a function of any of its generic types.
    /// </summary>
    public T ReadFunction<T>(JsonElement v)
        where T : Delegate
    {
        // a text is a function that writes it
        if (v.ValueKind == JsonValueKind.String && v.GetString() is not ['@', ..] and { } text && ReadText(text, typeof(T)) is T write)
            return write;

        return Find<T>(ReadFunctionName(v));
    }

    /// <summary>The name of an easing of LiveCharts, "bounceOut", or a function.</summary>
    public Func<float, float> ReadEasing(JsonElement v)
    {
        if (v.ValueKind == JsonValueKind.String && v.GetString() is ['@', ..]) return ReadFunction<Func<float, float>>(v);

        return (v.ValueKind == JsonValueKind.String ? v.GetString() : null) switch
        {
            "backIn" => EasingFunctions.BackIn,
            "backOut" => EasingFunctions.BackOut,
            "backInOut" => EasingFunctions.BackInOut,
            "bounceIn" => EasingFunctions.BounceIn,
            "bounceOut" => EasingFunctions.BounceOut,
            "bounceInOut" => EasingFunctions.BounceInOut,
            "circleIn" => EasingFunctions.CircleIn,
            "circleOut" => EasingFunctions.CircleOut,
            "circleInOut" => EasingFunctions.CircleInOut,
            "cubicIn" => EasingFunctions.CubicIn,
            "cubicOut" => EasingFunctions.CubicOut,
            "cubicInOut" => EasingFunctions.CubicInOut,
            "ease" => EasingFunctions.Ease,
            "easeIn" => EasingFunctions.EaseIn,
            "easeOut" => EasingFunctions.EaseOut,
            "easeInOut" => EasingFunctions.EaseInOut,
            "elasticIn" => EasingFunctions.ElasticIn,
            "elasticOut" => EasingFunctions.ElasticOut,
            "elasticInOut" => EasingFunctions.ElasticInOut,
            "exponentialIn" => EasingFunctions.ExponentialIn,
            "exponentialOut" => EasingFunctions.ExponentialOut,
            "exponentialInOut" => EasingFunctions.ExponentialInOut,
            "lineal" => EasingFunctions.Lineal,
            "polinominalIn" => EasingFunctions.PolinominalIn,
            "polinominalOut" => EasingFunctions.PolinominalOut,
            "polinominalInOut" => EasingFunctions.PolinominalInOut,
            "quadraticIn" => EasingFunctions.QuadraticIn,
            "quadraticOut" => EasingFunctions.QuadraticOut,
            "quadraticInOut" => EasingFunctions.QuadraticInOut,
            "sinIn" => EasingFunctions.SinIn,
            "sinOut" => EasingFunctions.SinOut,
            "sinInOut" => EasingFunctions.SinInOut,
            _ => throw NotA("an easing of LiveCharts (\"bounceOut\") or a function (\"@myEasing\")", v)
        };
    }

    /// <summary>The names, { "x": "model.day", "y": "model.people" }, or a function of the object and its index.</summary>
    private Func<object?, int, Coordinate> ReadMapping(JsonElement v)
    {
        if (v.ValueKind != JsonValueKind.String) return new PointMapping(v, this).GetCoordinate;

        var name = ReadFunctionName(v);

        // LiveCharts does not map a null, it is a gap
        return Find(name, typeof(Func<SpecModel, int, Coordinate>)) switch
        {
            Func<object?, int, Coordinate> x => x,
            Func<SpecModel, int, Coordinate> x => (model, index) => x((SpecModel)model!, index),
            Func<double, int, Coordinate> x => (model, index) => x((double)model!, index),
            _ => throw Error($"the function \"@{name}\" must be a Func<SpecModel, int, Coordinate>, or a Func<double, int, Coordinate> for numbers")
        };
    }

    /// <summary>The events of a chart have the name of its command: "pointerPressed" is PointerPressedCommand.</summary>
    private bool TrySetCommand(SourceGenChart chart, string name, JsonElement v)
    {
        switch (name)
        {
            case "pointerPressed": chart.PointerPressedCommand = Read<PointerCommandArgs>(); return true;
            case "pointerMove": chart.PointerMoveCommand = Read<PointerCommandArgs>(); return true;
            case "pointerReleased": chart.PointerReleasedCommand = Read<PointerCommandArgs>(); return true;
            case "dataPointerDown": chart.DataPointerDownCommand = Read<IEnumerable<ChartPoint>>(); return true;
            case "hoveredPointsChanged": chart.HoveredPointsChangedCommand = Read<HoverCommandArgs>(); return true;
            case "updateStarted": chart.UpdateStartedCommand = Read<ChartCommandArgs>(); return true;
            case "visualElementsPointerDown": chart.VisualElementsPointerDownCommand = Read<VisualElementsEventArgs>(); return true;
            default: return false;
        }

        ICommand Read<T>() => IsNull(v) ? null! : new Command<T>(ReadFunction<Action<T>>(v));
    }

    /// <summary>A map has no commands in C#, it has the events. The names, and what a function receives, are the ones of the other charts.</summary>
    private bool TrySetEvent(SourceGenMapChart map, string name, JsonElement v)
    {
        switch (name)
        {
            case "dataPointerDown":
                Set<IEnumerable<ChartPoint>>(raise => map.DataPointerDown += (_, points) => raise(points));
                return true;
            case "hoveredPointsChanged":
                Set<HoverCommandArgs>(raise => map.HoveredPointsChanged += (chart, added, removed) => raise(new(chart, added, removed)));
                return true;
            case "visualElementsPointerDown":
                Set<VisualElementsEventArgs>(raise => map.VisualElementsPointerDown += (_, args) => raise(args));
                return true;
            default:
                return false;
        }

        // the map is subscribed once, then a new function takes the place of the old one
        void Set<T>(Action<Action<T>> subscribe)
        {
            var function = IsNull(v) ? null : ReadFunction<Action<T>>(v);
            if (_mapEvents.TryAdd(name, function)) subscribe(args => ((Action<T>?)_mapEvents[name])?.Invoke(args));
            else _mapEvents[name] = function;
        }
    }

    /// <summary>
    /// The states of the shapes, or of the labels, as { "Danger": { "set": { "fill": "#f00" } } }. The chart uses the "Hover"
    /// one, and a function can use any of them: point.Context.Series.VisualStates.SetState("Danger", point.Context.Visual).
    /// </summary>
    private void ReadVisualStates(ISeries series, JsonElement v)
    {
        if (v.ValueKind != JsonValueKind.Object) throw NotA("an object, { \"Danger\": { \"set\": { \"fill\": \"#f00\" } } }", v);

        foreach (var state in v.EnumerateObject())
        {
            _path.Add((state.Name, 0));
            CheckNames(state.Value, "element", "set");

            var element = Read(state.Value, "element", ReadString, "visual") switch
            {
                "visual" => CreateShape(series),
                "label" => new LabelGeometry(),
                var other => throw Error($"\"{other}\" is not an \"element\": visual, label")
            };

            series.VisualStates[state.Name] = new(Read(state.Value, "set", x => ReadSetters(element, x)), false);
            _path.RemoveAt(_path.Count - 1);
        }
    }

    // the element is only used to read the values with their types
    private Dictionary<string, DrawnPropertySetter> ReadSetters(Animatable element, JsonElement v)
    {
        SetProperties(element, v);
        var setters = new Dictionary<string, DrawnPropertySetter>();

        foreach (var property in v.EnumerateObject())
        {
            var name = char.ToUpperInvariant(property.Name[0]) + property.Name[1..];
            if (element.GetPropertyDefinition(name) is null) throw Error($"\"{property.Name}\" can not be in a visual state");

            _ = FindType(element).Get(element, property.Name, out var value);
            setters[name] = new(name, value);
        }

        return setters;
    }

    private Animatable CreateShape(ISeries series) => series switch
    {
        Series<object, ShapeGeometry, PointLabel> => new ShapeGeometry(),
        Series<object, CircleGeometry, PointLabel> => new CircleGeometry(),
        Series<object, CandlestickGeometry, PointLabel> => new CandlestickGeometry(),
        Series<object, OhlcGeometry, PointLabel> => new OhlcGeometry(),
        Series<object, BoxGeometry, PointLabel> => new BoxGeometry(),
        Series<object, ColoredRectangleGeometry, PointLabel> => new ColoredRectangleGeometry(),
        Series<object, DoughnutGeometry, PointLabel> => new DoughnutGeometry(),
        _ => throw Error("this series has no visual states")
    };

    /// <summary>The pointer is pressed on a visual element.</summary>
    private void SetPointerDown(IInteractable visual, JsonElement v)
    {
        var function = ReadFunction<Action<IInteractable, VisualElementEventArgs>>(v);
        visual.PointerDown += (sender, args) => function(sender, args);
    }

    private string ReadFunctionName(JsonElement v) =>
        v.ValueKind == JsonValueKind.String && v.GetString() is ['@', _, ..] text
            ? text[1..]
            : throw NotA("the name of a function (\"@myFunction\")", v);

    private T Find<T>(string name)
        where T : Delegate
    {
        var function = Find(name, typeof(T));

        return function as T ??
            throw Error($"the function \"@{name}\" is a {Describe(function.GetType())}, and it must be a {Describe(typeof(T))}");
    }

    private Delegate Find(string name, Type expected) =>
        _findFunction?.Invoke(this, name, expected) ??
        throw Error($"there is no \"{name}\" in the functions of the chart, it is a {Describe(expected)}");

    /// <summary>A type as it is written in C#: Func{double, string}.</summary>
    private static string Describe(Type type)
    {
        if (type == typeof(double)) return "double";
        if (type == typeof(float)) return "float";
        if (type == typeof(int)) return "int";
        if (type == typeof(string)) return "string";
        if (type == typeof(object)) return "object";
        if (!type.IsGenericType) return type.Name;

        var name = type.Name.Split('`')[0];
        if (name == nameof(ChartPoint)) return name; // a function takes the point without its types

        var text = new StringBuilder(name).Append('<');
        foreach (var argument in type.GetGenericArguments())
            _ = text.Append(text[^1] == '<' ? string.Empty : ", ").Append(Describe(argument));

        return text.Append('>').ToString();
    }

    private sealed class Command<T>(Action<T> function) : ICommand
    {
        event EventHandler? ICommand.CanExecuteChanged { add { } remove { } }

        public bool CanExecute(object? parameter) => true;

        public void Execute(object? parameter) => function((T)parameter!);
    }
}
