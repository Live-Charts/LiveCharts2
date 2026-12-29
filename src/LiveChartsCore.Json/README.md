# LiveChartsCore.Json

Creates a chart from a JSON.

> Work in progress, this package is not published. A tooltip or a legend can not have its own content yet.

```csharp
var chart = JsonChart.Load(
    """
    {
        "title": { "type": "label", "text": "Sales", "textSize": 20 },
        "series": [
            { "type": "column", "name": "Mary", "values": [2, 5, 4] },
            { "type": "line", "name": "Ana", "values": [3, 1, 6], "lineSmoothness": 0, "stroke": "#f44336" }
        ],
        "xAxes": [{ "labels": ["Jan", "Feb", "Mar"] }],
        "legendPosition": "right"
    }
    """);
```

`chart.View` is the same chart that C# creates with `new CartesianChart { ... }`. It is a chart of
[LiveChartsCore.DrawCommands](../LiveChartsCore.DrawCommands/README.md), so it needs a text measurer and a painter, both are
explained there.

## The names are the ones of C#

| C# | JSON |
|---|---|
| `new CartesianChart { }` | `"chart": "cartesian"` (the default), `pie`, `polar`, `map`, `treemap` or `sankey` |
| `new ColumnSeries<double> { MaxBarWidth = 30 }` | `{ "type": "column", "maxBarWidth": 30 }` |
| `new LineSeries<double, StarGeometry>` | `{ "type": "line", "geometry": "star" }`, or a SVG path in `"geometrySvg"` |
| `new Axis { }` | `{ }`, only the other axes need a type: `dateTimeAxis`, `timeSpanAxis`, `logarithmicAxis` |
| `new SolidColorPaint(...)` | `"#f44336"`, or `{ "type": "solid", "color": "#f44336", "strokeThickness": 3 }` |
| `new LinearGradientPaint(...)` | `{ "type": "linearGradient", "gradientStops": ["#f00", "#00f"] }` |
| `new Padding(15, 5)` | `[15, 5]`, `15` for all the sides, or `[left, top, right, bottom]` |
| `ZoomAndPanMode.X \| ZoomAndPanMode.NoFit` | `"x\|noFit"` |
| `null` | `null` |
| `DateTime`, `TimeSpan` | `"2026-01-31"` or `"2026-01-31T18:30:00"`, and `"1.12:30:00"` or milliseconds |

A name that does not exist is an error that says where it is, it is never ignored:

```
series[1].lineSmothness: there is no property with this name in "line"
```

## The data

| `"values"` | Each item is |
|---|---|
| `[2, 5, 3]` | a number, `null` is a gap |
| `[[1, 2], [2, 5]]` | x and y |
| `[[1, 2, 10], [2, 5, 20]]` | x, y and weight |
| `[{ "dateTime": "2026-01-31", "value": 4 }]` | a type of LiveCharts, its name is the `"modelType"` of the series: `"dateTimePoint"` |
| `[{ "city": "Tokyo", "people": 37 }]` | your own object, the series needs a `"mapping"`: `{ "y": "model.people" }` |

What an object is, is never guessed from its names. Your own objects are for the information that a point carries, a name
for example; in C# each one is a `SpecModel`, a dictionary: `(double)model["people"]`. The other types are faster.

## Changing the chart

An object with an `"id"` can be found later: a series, an axis, a section, a visual or the chart.

```json
{
    "series": [{ "type": "line", "id": "mary", "values": [2, 5, 4] }],
    "xAxes": [{ "id": "x" }]
}
```

In C#, `Get` returns the object of LiveCharts, there is nothing new to learn:

```csharp
chart.Get<Axis>("x").MinLimit = 1;
```

Other languages do not have that object, they send a message to `Apply`, with the names of the JSON. It can be called from any
thread, and the changes are animated as in C#:

| C# | `chart.Apply(...)` |
|---|---|
| `x.MinLimit = 1` | `{ "op": "set", "target": "x", "path": "minLimit", "value": 1 }` |
| `mary.Values[2] = 8` | `{ "op": "set", "target": "mary", "path": "values[2]", "value": 8 }` |
| `mary.Values.Add(5)` | `{ "op": "add", "target": "mary", "path": "values", "value": 5 }` |
| `mary.Values.Insert(0, 5)` | `{ "op": "insert", "target": "mary", "path": "values", "index": 0, "value": 5 }` |
| `mary.Values.RemoveAt(0)` | `{ "op": "removeAt", "target": "mary", "path": "values", "index": 0 }` |
| `mary.Values.Clear()` | `{ "op": "clear", "target": "mary", "path": "values" }` |
| `chart.Series.Add(new LineSeries...)` | `{ "op": "add", "path": "series", "value": { "type": "line", "values": [1, 2] } }` |
| `x.MinLimit` | `{ "op": "get", "target": "x", "path": "minLimit" }`, returns `1` |
| `mary.Values.Count` | `{ "op": "get", "target": "mary", "path": "values.count" }`, returns `3` |

- Without a `"target"` it is the chart: `"path": "title.text"`, or `"path": "series[0].name"`.
- The same operations work in any list: the values, the series, the axes, the sections, the labels of an axis.
- An array of operations runs them in order. One with an error does nothing and stops, the ones before it are already done.
- What `get` returns is written as in the JSON. An object, as a series or a paint, can only be read property by property.
- Some things can not change alone: the `"id"`, the `"modelType"` and the `"mapping"` of a series, the path effect of a paint,
  or the links of a sankey. The error says what to replace.

When the objects of a series change their order, as in a race of bars, `"key"` says which one is which. Then a new list of
values moves each bar to its new place, as sorting the same objects does in C#:

```json
{ "series": [{ "type": "row", "key": "name", "mapping": { "y": "model.value" }, "values": [{ "name": "Ana", "value": 5 }] }] }
```

## Texts with values

A property that is a function that writes a text can be the text itself, with the values in braces:

```json
{
    "series": [{ "type": "column", "name": "Mary", "values": [2000, 5000], "dataLabelsPaint": "#000", "dataLabelsFormatter": "{series}: {value:N0} kg" }],
    "yAxes": [{ "labeler": "${value:N2}" }]
}
```

After the `:` there is a format of .NET, for a number (`N2`, `P0`, `#,##0.0`) or for a date (`d MMMM`, `yyyy-MM-dd`). A brace is
written twice, `{{`. A calculation is not possible here, it is a function.

| Value | |
|---|---|
| `{value}` | the value, the only one that an axis has; it is a date when its axis has dates |
| `{series}` | the name of the series |
| `{index}` | the position of the point |
| `{model}`, `{model.name}` | the object of the point, or one of its values; it is empty when the object does not have it |
| `{stacked.share}`, `{stacked.total}`, `{stacked.start}`, `{stacked.end}` | the place of the point in its stack |
| `{label}`, `{valueLabel}` | the title of the default tooltip, and the value as the default tooltip writes it |

`C2` is an error because it does not say which currency, write the symbol: `${value:N2}`.

### The culture

```json
{ "culture": "es-ES", "yAxes": [{ "labeler": "{value:N2}" }] }
```

Then the label is `1.234,50`. It is also used in the texts that LiveCharts writes, and the tooltips and the legends start at the
right when the language does. Without a `culture` the texts are the same in every machine. The numbers of the JSON always have a `.`.

It is the `Culture` of the chart, so the names are the ones .NET knows. The default texts of a candlestick are money: with the name
of a culture they have its currency.

The texts can also be written, then they do not depend on the machine. What is left out is written as without a culture:

```json
{
    "culture": {
        "decimal": ",", "group": ".", "groupSizes": [3],
        "months": ["enero", "febrero", "marzo", "abril", "mayo", "junio", "julio", "agosto", "septiembre", "octubre", "noviembre", "diciembre"],
        "shortDays": ["dom", "lun", "mar", "mié", "jue", "vie", "sáb"]
    }
}
```

It also has `shortMonths` and `days`, `monthsWithDay` and `shortMonthsWithDay` for the languages where a month changes next to its
day, and `rightToLeft`.

## Functions and events

A JSON has no code. When a text is not enough, the JSON has the name of a function, and the function goes next to it:

```csharp
var chart = JsonChart.Load(
    """
    {
        "series": [{ "type": "column", "values": [2000, 5000], "pointMeasured": "@paint" }],
        "yAxes": [{ "labeler": "@money" }],
        "pointerPressed": "@pressed"
    }
    """,
    new Dictionary<string, Delegate>
    {
        ["money"] = (double value) => $"${value:N0}",
        ["paint"] = (ChartPoint point) => { if (point.Index == 1) ((DrawnGeometry)point.Context.Visual!).Fill = red; },
        ["pressed"] = (PointerCommandArgs args) => Console.WriteLine(args.PointerPosition.X)
    });
```

Each function is the delegate that the property takes in C#. A name that is missing, or a function with other types, is an
error when the chart loads.

| In the JSON | In C# |
|---|---|
| `labeler`, of an axis | `Func<double, string>` |
| `dateFormatter`, `timeFormatter`, of a date or a time axis | `Func<DateTime, string>`, `Func<TimeSpan, string>` |
| `dataLabelsFormatter`, `yToolTipLabelFormatter`, ... | `Func<ChartPoint, string>` |
| `easingFunction` | `Func<float, float>`, or the name of one of LiveCharts: `"bounceOut"` |
| `mapping` | `Func<SpecModel, int, Coordinate>`, or `Func<double, int, Coordinate>` when the values are numbers |
| `pointMeasured`, `pointCreated`, the events of a series | `Action<ChartPoint>` |
| `pointerPressed`, `pointerMove`, `pointerReleased` | `Action<PointerCommandArgs>` |
| `dataPointerDown` | `Action<IEnumerable<ChartPoint>>` |
| `hoveredPointsChanged` | `Action<HoverCommandArgs>` |
| `updateStarted` | `Action<ChartCommandArgs>` |
| `visualElementsPointerDown` | `Action<VisualElementsEventArgs>` |
| `pointerDown`, of a title or a visual element | `Action<IInteractable, VisualElementEventArgs>` |

The events of a chart are its commands in C#, `PointerPressedCommand`, without "Command".

The visual states of a series are also in the JSON. LiveCharts uses the one with the name `Hover`, and a function can use any:

```json
{
    "series": [{
        "type": "column", "values": [2, 5, 4],
        "visualStates": {
            "Hover": { "set": { "opacity": 0.5 } },
            "Danger": { "set": { "fill": "#f00" } },
            "BigLabel": { "element": "label", "set": { "textSize": 30 } }
        }
    }]
}
```

```csharp
point.Context.Series.VisualStates.SetState("Danger", point.Context.Visual);
```

## Values with a name

The `resources` are pieces of JSON that are used in many places, and the `defaults` are the properties of all the objects of
a type, or of all the `series`:

```json
{
    "resources": { "accent": "#f44336" },
    "defaults": { "axis": { "textSize": 12 }, "series": { "dataLabelsPaint": "$accent" } },
    "series": [{ "type": "column", "values": [2, 5, 4], "fill": "$accent" }]
}
```

Both are also used by the objects that are added later.

## How it works

There is no reflection, so it works in AOT apps. [LiveChartsJsonGenerator](../../generators/LiveChartsJsonGenerator) writes the
code when the project builds, for all the types that are in [JsonTypes.cs](JsonTypes.cs):

```csharp
case "lineSmoothness": o.LineSmoothness = r.ReadDouble(v); return true;
```

- A new property of LiveCharts is in the JSON without more code.
- A property with a type that is new here needs a method that reads it in [JsonReader.cs](JsonReader.cs), until then it is an
  error that says that it can not be written in a JSON.
- A new series is one line in [JsonTypes.cs](JsonTypes.cs).

There is one class for each kind of series, `LineSeries<object, ShapeGeometry, LabelGeometry>`, no matter the data or the
shape of the points: a class for each combination makes an AOT app much larger.
