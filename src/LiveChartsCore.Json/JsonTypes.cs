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
using LiveChartsCore.DrawCommands;
using LiveChartsCore.DrawCommands.Drawing.Geometries;
using LiveChartsCore.DrawCommands.Painting;
using LiveChartsCore.DrawCommands.VisualElements;

namespace LiveChartsCore.Json;

/// <summary>
/// The types of LiveCharts that a JSON can create, each one with the name of its class.
/// </summary>
/// <remarks>
/// There is only one class for each kind of series, no matter its data or its shapes: the model is <see cref="object"/>, and
/// <see cref="ShapeGeometry"/> draws any shape. A class for each combination makes an AOT app much larger.
/// </remarks>
[JsonType(typeof(CartesianChart))]
[JsonType(typeof(PieChart))]
[JsonType(typeof(PolarChart))]
[JsonType(typeof(GeoMap))]
[JsonType(typeof(TreemapChart))]
[JsonType(typeof(SankeyChart))]

[JsonType(typeof(LineSeries<object, ShapeGeometry, LabelGeometry>), "line")]
[JsonType(typeof(StepLineSeries<object, ShapeGeometry, LabelGeometry>), "stepLine")]
[JsonType(typeof(ScatterSeries<object, ShapeGeometry, LabelGeometry>), "scatter")]
[JsonType(typeof(PolarLineSeries<object, ShapeGeometry, LabelGeometry>), "polarLine")]
[JsonType(typeof(StackedAreaSeries<object, ShapeGeometry, LabelGeometry>), "stackedArea")]
[JsonType(typeof(StackedStepAreaSeries<object, ShapeGeometry, LabelGeometry>), "stackedStepArea")]
[JsonType(typeof(ColumnSeries<object, ShapeGeometry, LabelGeometry>), "column")]
[JsonType(typeof(RowSeries<object, ShapeGeometry, LabelGeometry>), "row")]
[JsonType(typeof(RangeColumnSeries<object, ShapeGeometry, LabelGeometry>), "rangeColumn")]
[JsonType(typeof(RangeRowSeries<object, ShapeGeometry, LabelGeometry>), "rangeRow")]
[JsonType(typeof(StackedColumnSeries<object, ShapeGeometry, LabelGeometry>), "stackedColumn")]
[JsonType(typeof(StackedRowSeries<object, ShapeGeometry, LabelGeometry>), "stackedRow")]
[JsonType(typeof(RangeLineSeries<object, CircleGeometry, LabelGeometry>), "rangeLine")]
[JsonType(typeof(CandlesticksSeries<object, CandlestickGeometry, LabelGeometry>), "candlesticks")]
[JsonType(typeof(OhlcSeries<object, OhlcGeometry, LabelGeometry>), "ohlc")]
[JsonType(typeof(BoxSeries<object, BoxGeometry, LabelGeometry>), "box")]
[JsonType(typeof(HeatSeries<object, ColoredRectangleGeometry, LabelGeometry>), "heat")]
[JsonType(typeof(PieSeries<object, DoughnutGeometry, LabelGeometry>), "pie")]
[JsonType(typeof(TreemapSeries<object, RoundedRectangleGeometry, LabelGeometry>), "treemap")]
[JsonType(typeof(SankeySeries<Defaults.SankeyNode, ColoredRoundedRectangleGeometry, LabelGeometry>), "sankey")]
[JsonType(typeof(HeatLandSeries), "heatLand")]
[JsonType(typeof(HeatLand))]

[JsonType(typeof(Axis), "axis")]
[JsonType(typeof(DateTimeAxis))]
[JsonType(typeof(TimeSpanAxis))]
[JsonType(typeof(LogarithmicAxis))]
[JsonType(typeof(PolarAxis), "polarAxis")]
[JsonType(typeof(RectangularSection), "rectangularSection")]
[JsonType(typeof(DrawMarginFrame), "drawMarginFrame")]
[JsonType(typeof(HeatLegend), "heatLegend")]

[JsonType(typeof(LabelGeometry))]
[JsonType(typeof(NeedleVisual), "needle")]
[JsonType(typeof(AngularTicksVisual), "angularTicks")]

[JsonType(typeof(SolidColorPaint), "solid")]
[JsonType(typeof(LinearGradientPaint))]
[JsonType(typeof(RadialGradientPaint))]
internal static partial class JsonTypes
{
    /// <summary>Sets a property, false when the type does not have it.</summary>
    public delegate bool Setter(object target, string name, JsonElement value, JsonReader reader);

    private static readonly Dictionary<string, Func<object>> s_names = [];
    private static readonly Dictionary<Type, Func<object>> s_types = [];
    private static readonly Dictionary<Type, Setter> s_setters = [];

    static JsonTypes() => AddAll();

    /// <summary>A new object for a "type", null when there is no type with that name.</summary>
    public static object? Create(string name) => s_names.TryGetValue(name, out var create) ? create() : null;

    /// <summary>A new object for a class that does not need a "type", as the lands of a map.</summary>
    public static object? Create(Type type) => s_types.TryGetValue(type, out var create) ? create() : null;

    /// <summary>The method that sets the properties of an object.</summary>
    public static Setter GetSetter(object target) => s_setters[target.GetType()];

    private static void Add(string? name, Type type, Func<object>? create, Setter setter)
    {
        if (create is not null && name is not null) s_names.Add(name, create);
        if (create is not null && name is null) s_types.Add(type, create);
        s_setters.Add(type, setter);
    }

    // written by LiveChartsJsonGenerator
    static partial void AddAll();
}
