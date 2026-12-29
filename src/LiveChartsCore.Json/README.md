# LiveChartsCore.Json

Creates a chart from a JSON.

> Work in progress, this package is not published. A chart can not change after it is created yet, and it has no functions
> (formatters, events) and no formats for the numbers and the dates.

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
