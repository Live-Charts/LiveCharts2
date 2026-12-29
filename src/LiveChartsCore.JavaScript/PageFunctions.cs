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
using LiveChartsCore.Defaults;
using LiveChartsCore.Drawing;
using LiveChartsCore.Geo;
using LiveChartsCore.Json;
using LiveChartsCore.Kernel;
using LiveChartsCore.Kernel.Events;
using LiveChartsCore.Kernel.Sketches;
using LiveChartsCore.Painting;
using LiveChartsCore.VisualElements;

namespace LiveChartsCore.JavaScript;

/// <summary>
/// Creates the delegates of C# that call the functions of the page. A function that fails returns nothing, the page prints its error.
/// </summary>
/// <param name="chart">The number of the chart.</param>
internal sealed class PageFunctions(int chart)
{
    private static readonly int[] s_noObjects = [];
    private static readonly double[] s_noNumbers = [];

    /// <summary>Gets the delegate of a function.</summary>
    /// <param name="reader">The reader of the chart.</param>
    /// <param name="name">The name of the function.</param>
    /// <param name="type">The type of the delegate.</param>
    public Delegate? Find(JsonReader reader, string name, Type type)
    {
        var f = Page.FindFunction(chart, name);
        if (f == 0) throw reader.Error($"there is no \"{name}\" in the functions of the chart");

        if (type == typeof(Func<double, string>)) return (double value) => GetText(f, FunctionKind.Number, value);
        if (type == typeof(Func<DateTime, string>)) return (DateTime value) => GetText(f, FunctionKind.Date, Dates.ToMilliseconds(value));
        if (type == typeof(Func<TimeSpan, string>)) return (TimeSpan value) => GetText(f, FunctionKind.Number, value.TotalMilliseconds);
        if (type == typeof(Func<float, float>)) return (float progress) => (float)Page.CallEasing(f, progress);
        if (type == typeof(Func<GeoTooltipValue, string>))
            return (GeoTooltipValue value) =>
                Page.Call(f, (int)FunctionKind.LandValue, [value.Value], [Objects.GetId(value.Series)]) ?? string.Empty;

        if (type == typeof(Func<SpecModel, int, Coordinate>))
            return (object? model, int index) => GetCoordinate(Page.CallMapping(f, reader.ToJson(model, markDates: true), index));

        if (type == typeof(Func<ChartPoint, Paint>)) return (ChartPoint point) => GetPaint(reader, Call(f, point));
        if (type == typeof(Func<IEnumerable<ChartPoint>, Paint>)) return (IEnumerable<ChartPoint> points) => GetPaint(reader, Call(f, points));
        if (type == typeof(Func<IEnumerable<ChartPoint>, string>))
            return (IEnumerable<ChartPoint> points) => Call(f, points) ?? string.Empty;

        if (type == typeof(Action<IEnumerable<ChartPoint>>)) return (IEnumerable<ChartPoint> points) => { _ = Call(f, points); };
        if (type == typeof(Action<ChartCommandArgs>)) return (ChartCommandArgs _) => Call(f, FunctionKind.Chart, s_noNumbers, s_noObjects);
        if (type == typeof(Action<PointerCommandArgs>))
            return (PointerCommandArgs args) => Call(f, FunctionKind.Pointer, [args.PointerPosition.X, args.PointerPosition.Y], s_noObjects);
        if (type == typeof(Action<HoverCommandArgs>))
            return (HoverCommandArgs args) =>
            {
                var added = Objects.GetIds(args.NewPoints);
                Call(f, FunctionKind.Hover, [added.Length], [.. added, .. Objects.GetIds(args.OldPoints)]);
                GC.KeepAlive(args);
            };
        if (type == typeof(Action<VisualElementsEventArgs>))
            return (VisualElementsEventArgs args) => Call(
                f, FunctionKind.VisualElements, [args.PointerLocation.X, args.PointerLocation.Y],
                [Objects.GetId(args.ClosestToPointerVisualElement), .. Objects.GetIds(args.VisualElements)]);
        if (type == typeof(Action<IInteractable, VisualElementEventArgs>))
            return (IInteractable _, VisualElementEventArgs args) => Call(
                f, FunctionKind.VisualElement, [args.PointerLocation.X, args.PointerLocation.Y], [Objects.GetId(args.VisualElement)]);

        if (type == typeof(Func<SankeyNode, string>)) return (SankeyNode node) => Call(f, node);
        if (type == typeof(Func<SankeyNode, LvcColor>)) return (SankeyNode node) => GetColor(reader, Call(f, node));
        if (type == typeof(Func<SankeyLink<SankeyNode>, LvcColor>))
            return (SankeyLink<SankeyNode> link) => GetColor(
                reader, Page.Call(f, (int)FunctionKind.Link, [link.Weight], [Objects.GetId(link.Source), Objects.GetId(link.Target)]));

        // a function of a point is also a function of any of its generic types
        if (type.IsAssignableFrom(typeof(Func<ChartPoint, string>))) return (ChartPoint point) => Call(f, point) ?? string.Empty;
        if (type.IsAssignableFrom(typeof(Action<ChartPoint>))) return (ChartPoint point) => { _ = Call(f, point); };

        return null;
    }

    private static string GetText(int f, FunctionKind kind, double value) =>
        Page.Call(f, (int)kind, [value], s_noObjects) ?? string.Empty;

    private static string? Call(int f, ChartPoint point)
    {
        // the point of a null value is empty, there is nothing to show
        if (point.Context.Series is null && point.Context.DataSource is null) return null;

        var result = Page.Call(f, (int)FunctionKind.Point, s_noNumbers, [Objects.GetId(point)]);
        GC.KeepAlive(point); // the page uses it, and it only has its number
        return result;
    }

    private static string? Call(int f, IEnumerable<ChartPoint> points)
    {
        ChartPoint[] all = [.. points];
        var result = Page.Call(f, (int)FunctionKind.Points, s_noNumbers, Objects.GetIds(all));
        GC.KeepAlive(all);
        return result;
    }

    private static string? Call(int f, SankeyNode node) =>
        Page.Call(f, (int)FunctionKind.Node, s_noNumbers, [Objects.GetId(node)]);

    private static void Call(int f, FunctionKind kind, double[] numbers, int[] objects) =>
        _ = Page.Call(f, (int)kind, numbers, objects);

    // a color, or a paint in JSON
    private static Paint? GetPaint(JsonReader reader, string? paint)
    {
        if (paint is null) return null;
        using var document = JsonDocument.Parse(paint is ['{', ..] ? paint : $"\"{JsonEncodedText.Encode(paint)}\"");
        return reader.ReadPaint(document.RootElement);
    }

    // without a color it is not painted
    private static LvcColor GetColor(JsonReader reader, string? color)
    {
        if (color is null) return LvcColor.Empty;
        using var document = JsonDocument.Parse($"\"{JsonEncodedText.Encode(color)}\"");
        return reader.ReadColor(document.RootElement);
    }

    // x, y and weight, or x, high, open, close and low
    private static Coordinate GetCoordinate(double[]? values) => values switch
    {
        null => Coordinate.Empty,
        { Length: 3 } => new(values[0], values[1], values[2]),
        _ => new(values[0], values[1], values[2], values[3], values[4])
    };
}
