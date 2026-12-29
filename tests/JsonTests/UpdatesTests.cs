using System.Collections.ObjectModel;
using LiveChartsCore;
using LiveChartsCore.Defaults;
using LiveChartsCore.Drawing;
using LiveChartsCore.DrawCommands;
using LiveChartsCore.DrawCommands.Drawing;
using LiveChartsCore.DrawCommands.Drawing.Geometries;
using LiveChartsCore.DrawCommands.Extensions;
using LiveChartsCore.DrawCommands.Painting;
using LiveChartsCore.DrawCommands.VisualElements;
using LiveChartsCore.Json;
using LiveChartsCore.Kernel.Sketches;
using LiveChartsCore.Motion;
using LiveChartsGeneratedCode;

namespace JsonTests;

/// <summary>
/// A chart changes in C# and with <see cref="JsonChart.Apply"/>, both must write the same drawing commands, also while the
/// change is animated.
/// </summary>
[TestClass]
public class UpdatesTests
{
    private static readonly DateTime s_day = new(2026, 1, 1);

    private static SolidColorPaint Paint(string color) => new(LvcColor.Parse(color));

    // the chart in C# and its change, the JSON and its change
    private static readonly Dictionary<string, (Func<(SourceGenDrawnView, Action)> CSharp, string Json, string Change)> s_all = new()
    {
        ["AddAValue"] = Values([2, 5, 4], x => x.Add(8),
            """{ "op": "add", "path": "series[0].values", "value": 8 }"""),

        ["AddAGap"] = Values([2, 5, 4], x => { x.Add(null); x.Add(3); },
            """[{ "op": "add", "path": "series[0].values", "value": null }, { "op": "add", "path": "series[0].values", "value": 3 }]"""),

        ["InsertAValue"] = Values([2, 5, 4], x => x.Insert(1, 8),
            """{ "op": "insert", "path": "series[0].values", "index": 1, "value": 8 }"""),

        ["RemoveAValue"] = Values([2, 5, 4], x => x.RemoveAt(0),
            """{ "op": "removeAt", "path": "series[0].values", "index": 0 }"""),

        ["ReplaceAValue"] = Values([2, 5, 4], x => x[2] = 1,
            """{ "op": "set", "path": "series[0].values[2]", "value": 1 }"""),

        ["ClearTheValues"] = Values([2, 5, 4], x => x.Clear(),
            """{ "op": "clear", "path": "series[0].values" }"""),

        ["ClearAndAdd"] = Values([2, 5, 4], x => { x.Clear(); x.Add(7); x.Add(9); },
            """
            [
                { "op": "clear", "path": "series[0].values" },
                { "op": "add", "path": "series[0].values", "value": 7 },
                { "op": "add", "path": "series[0].values", "value": 9 }
            ]
            """),

        ["AllTheValues"] = (
            () => Cartesian(new LineSeries<double?> { Values = [2, 5, 4] }, x => x.Values = [1, 9, 3, 7]),
            """{ "series": [{ "type": "line", "id": "ana", "values": [2, 5, 4] }] }""",
            """{ "op": "set", "target": "ana", "path": "values", "value": [1, 9, 3, 7] }"""),

        ["TheFirstValues"] = (
            () => Cartesian(new ScatterSeries<ObservablePoint> { Values = [] }, x => x.Values = [new(1, 2), new(3, 4)]),
            """{ "series": [{ "type": "scatter", "values": [] }] }""",
            """
            [
                { "op": "add", "path": "series[0].values", "value": [1, 2] },
                { "op": "add", "path": "series[0].values", "value": [3, 4] }
            ]
            """),

        ["AFieldOfAPoint"] = (
            () => Cartesian(new ScatterSeries<ObservablePoint> { Values = [new(1, 2), new(3, 4)] }, x => x.Values!.First().Y = 9),
            """{ "series": [{ "type": "scatter", "values": [[1, 2], [3, 4]] }] }""",
            """{ "op": "set", "path": "series[0].values[0].y", "value": 9 }"""),

        ["AFieldOfABox"] = (
            () => Cartesian(new BoxSeries<BoxValue> { Values = [new(100, 80, 60, 20, 70)] }, x => x.Values!.First().FirtQuartile = 30),
            """
            {
                "series": [{
                    "type": "box", "modelType": "boxValue",
                    "values": [{ "max": 100, "thirdQuartile": 80, "firstQuartile": 60, "min": 20, "median": 70 }]
                }]
            }
            """,
            """{ "op": "set", "path": "series[0].values[0].firstQuartile", "value": 30 }"""),

        // the shape of an ObservableValue follows its object
        ["RemoveAnObservableValue"] = (
            () =>
            {
                var values = new ObservableCollection<ObservableValue> { new(2), new(5), new(4) };
                return Cartesian(new ColumnSeries<ObservableValue> { Values = values }, _ => values.RemoveAt(0));
            },
            """{ "series": [{ "type": "column", "modelType": "observableValue", "values": [2, 5, 4] }] }""",
            """{ "op": "removeAt", "path": "series[0].values", "index": 0 }"""),

        ["MyOwnObjects"] = Values([2, 5, 4], x => { x[1] = 9; x.Add(6); },
            """
            [
                { "op": "set", "path": "series[0].values[1].sales.total", "value": 9 },
                { "op": "add", "path": "series[0].values", "value": { "sales": { "total": 6 } } }
            ]
            """,
            """{ "series": [{ "type": "column", "mapping": { "y": "model.sales.total" }, "values": [{ "sales": { "total": 2 } }, { "sales": { "total": 5 } }, { "sales": { "total": 4 } }] }] }"""),

        // the same objects in other order, each bar goes to its new place
        ["ObjectsWithAKey"] = (
            () =>
            {
                ObservableValue a = new(2), b = new(5), c = new(4);
                return Cartesian(new RowSeries<ObservableValue> { Values = [a, b, c] }, x =>
                {
                    a.Value = 8;
                    x.Values = [c, b, a, new(1)];
                });
            },
            """
            {
                "series": [{
                    "type": "row", "id": "race", "key": "name", "mapping": { "y": "model.v" },
                    "values": [{ "name": "a", "v": 2 }, { "name": "b", "v": 5 }, { "name": "c", "v": 4 }]
                }]
            }
            """,
            """
            {
                "op": "set", "target": "race", "path": "values",
                "value": [{ "name": "c", "v": 4 }, { "name": "b", "v": 5 }, { "name": "a", "v": 8 }, { "name": "d", "v": 1 }]
            }
            """),

        ["AddASeries"] = (
            () =>
            {
                var all = new ObservableCollection<ISeries> { new ColumnSeries<double> { Values = [2, 5, 4] } };
                return (new CartesianChart { Series = all }, () => all.Add(new LineSeries<double> { Values = [1, 2, 3], LineSmoothness = 0, Stroke = Paint("#f00") }));
            },
            """
            {
                "resources": { "accent": "#f00" }, "defaults": { "line": { "lineSmoothness": 0 } },
                "series": [{ "type": "column", "values": [2, 5, 4] }]
            }
            """,
            """{ "op": "add", "path": "series", "value": { "type": "line", "values": [1, 2, 3], "stroke": "$accent" } }"""),

        ["TheFirstSeries"] = (
            () =>
            {
                var chart = new CartesianChart();
                return (chart, () => chart.Series = [new LineSeries<double> { Values = [1, 2, 3] }]);
            },
            "{}",
            """{ "op": "add", "path": "series", "value": { "type": "line", "values": [1, 2, 3] } }"""),

        ["RemoveASeries"] = (
            () =>
            {
                var all = new ObservableCollection<ISeries> { new ColumnSeries<double> { Values = [2, 5, 4] }, new LineSeries<double> { Values = [1, 2, 3] } };
                return (new CartesianChart { Series = all }, () => all.RemoveAt(0));
            },
            """{ "series": [{ "type": "column", "values": [2, 5, 4] }, { "type": "line", "values": [1, 2, 3] }] }""",
            """{ "op": "removeAt", "path": "series", "index": 0 }"""),

        ["PropertiesOfASeries"] = (
            () => Cartesian(
                new LineSeries<double, VariableSVGPathGeometry> { Values = [2, 5, 4], GeometrySvg = "M0 0H10V10Z", Fill = Paint("#0f0") },
                x =>
                {
                    x.LineSmoothness = 0;
                    x.GeometrySvg = "M0 0L10 5L0 10Z";
                    x.Stroke = null;
                    ((SolidColorPaint)x.Fill!).Color = LvcColor.Parse("#00f");
                }),
            """{ "series": [{ "type": "line", "id": "a", "values": [2, 5, 4], "geometrySvg": "M0 0H10V10Z", "fill": "#0f0" }] }""",
            """
            [
                { "op": "set", "target": "a", "path": "lineSmoothness", "value": 0 },
                { "op": "set", "target": "a", "path": "geometrySvg", "value": "M0 0L10 5L0 10Z" },
                { "op": "set", "target": "a", "path": "stroke", "value": null },
                { "op": "set", "target": "a", "path": "fill.color", "value": "#00f" }
            ]
            """),

        ["AnAxis"] = (
            () =>
            {
                var labels = new ObservableCollection<string> { "a", "b", "c" };
                var chart = new CartesianChart { Series = [new ColumnSeries<double> { Values = [2, 5, 4] }], XAxes = [new Axis { Labels = labels }] };
                return (chart, () => { labels[1] = "B"; chart.XAxes.First().MinLimit = -2; chart.XAxes.First().Name = "Months"; });
            },
            """{ "series": [{ "type": "column", "values": [2, 5, 4] }], "xAxes": [{ "id": "x", "labels": ["a", "b", "c"] }] }""",
            """
            [
                { "op": "set", "target": "x", "path": "labels[1]", "value": "B" },
                { "op": "set", "target": "x", "path": "minLimit", "value": -2 },
                { "op": "set", "target": "x", "path": "name", "value": "Months" }
            ]
            """),

        ["Sections"] = (
            () =>
            {
                var first = new RectangularSection { Xi = 0, Xj = 1, Fill = Paint("#40ff0000") };
                var all = new ObservableCollection<LiveChartsCore.Kernel.IChartElement> { first };
                var chart = new CartesianChart { Series = [new LineSeries<double> { Values = [2, 5, 4] }], Sections = all };
                return (chart, () => { first.Xj = 2; all.Add(new RectangularSection { Yi = 3, Yj = 4, Fill = Paint("#4000ff00") }); });
            },
            """{ "series": [{ "type": "line", "values": [2, 5, 4] }], "sections": [{ "id": "s", "xi": 0, "xj": 1, "fill": "#40ff0000" }] }""",
            """
            [
                { "op": "set", "target": "s", "path": "xj", "value": 2 },
                { "op": "add", "path": "sections", "value": { "yi": 3, "yj": 4, "fill": "#4000ff00" } }
            ]
            """),

        ["TheTitle"] = (
            () =>
            {
                var title = new DrawnLabelVisual(new LabelGeometry { Text = "Sales", TextSize = 20 });
                var chart = new CartesianChart { Series = [new LineSeries<double> { Values = [2, 5, 4] }], Title = title };
                return (chart, () => { title.Label.Text = "All the sales"; title.Paint = Paint("#f00"); });
            },
            """{ "series": [{ "type": "line", "values": [2, 5, 4] }], "title": { "type": "label", "id": "t", "text": "Sales", "textSize": 20, "horizontalAlign": "middle", "verticalAlign": "middle" } }""",
            """[{ "op": "set", "path": "title.text", "value": "All the sales" }, { "op": "set", "target": "t", "path": "paint", "value": "#f00" }]"""),

        ["AGauge"] = (
            () =>
            {
                ObservableValue a = new(50), b = new(80);
                var gauges = new ObservableCollection<ISeries>(GaugeGenerator.BuildSolidGauge(new GaugeItem(a), new GaugeItem(b))[..^1]);
                var chart = new PieChart { MinValue = 0, MaxValue = 100, Series = gauges };
                return (chart, () =>
                {
                    a.Value = 20;
                    var all = GaugeGenerator.BuildSolidGauge(new GaugeItem(a), new GaugeItem(b), new GaugeItem(10));
                    var i = 0; // the last one is a background, the JSON does not add it
                    foreach (var series in gauges) series.Values = ((ISeries)all[i++]).Values;
                    gauges.Add(all[2]);
                });
            },
            """{ "chart": "pie", "minValue": 0, "maxValue": 100, "series": [{ "type": "gauge", "id": "a", "gaugeValue": 50 }, { "type": "gauge", "gaugeValue": 80 }] }""",
            """[{ "op": "set", "target": "a", "path": "gaugeValue", "value": 20 }, { "op": "add", "path": "series", "value": { "type": "gauge", "gaugeValue": 10 } }]"""),

        ["AMap"] = (
            () =>
            {
                var lands = new ObservableCollection<HeatLand> { new() { Name = "bra", Value = 13 }, new() { Name = "mex", Value = 10 } };
                return (new GeoMap { Series = [new HeatLandSeries { Lands = lands }] }, () => { lands[0].Value = 5; lands.Add(new() { Name = "usa", Value = 20 }); });
            },
            """{ "chart": "map", "series": [{ "type": "heatLand", "id": "h", "lands": [{ "name": "bra", "value": 13 }, { "name": "mex", "value": 10 }] }] }""",
            """[{ "op": "set", "target": "h", "path": "lands[0].value", "value": 5 }, { "op": "add", "target": "h", "path": "lands", "value": { "name": "usa", "value": 20 } }]"""),

        ["ATreemap"] = (
            () =>
            {
                var series = new TreemapSeries<TreemapNode> { Values = [new(5, "a"), new(3, "b")] };
                return (new TreemapChart { Series = [series] }, () => series.Values = [new(1, "a"), new(3, "b"), new(4, "c")]);
            },
            """{ "chart": "treemap", "series": [{ "type": "treemap", "values": [{ "name": "a", "value": 5 }, { "name": "b", "value": 3 }] }] }""",
            """{ "op": "set", "path": "series[0].values", "value": [{ "name": "a", "value": 1 }, { "name": "b", "value": 3 }, { "name": "c", "value": 4 }] }"""),

        ["ADateAxis"] = (
            () =>
            {
                var axis = new DateTimeAxis(TimeSpan.FromDays(1), x => x.ToString("d", System.Globalization.CultureInfo.InvariantCulture));
                var chart = new CartesianChart { Series = [new LineSeries<DateTimePoint> { Values = [new(s_day, 1), new(s_day.AddDays(1), 3)] }], XAxes = [axis] };
                return (chart, () => axis.MaxLimit = s_day.AddDays(3).Ticks);
            },
            """
            {
                "series": [{ "type": "line", "modelType": "dateTimePoint", "values": [{ "dateTime": "2026-01-01", "value": 1 }, { "dateTime": "2026-01-02", "value": 3 }] }],
                "xAxes": [{ "type": "dateTimeAxis" }]
            }
            """,
            """{ "op": "set", "path": "xAxes[0].maxLimit", "value": "2026-01-04" }"""),
    };

    public static IEnumerable<object[]> Names => s_all.Keys.Select(x => new object[] { x });

    [TestMethod]
    [DynamicData(nameof(Names))]
    public void TheChangeDrawsTheSameAsCSharp(string name)
    {
        var (csharp, json, operations) = s_all[name];
        Action change = null!;
        JsonChart chart = null!;

        try
        {
            var expected = Frames.Get(() => { (var view, change) = csharp(); return view; }, () => change());
            var actual = Frames.Get(() => (chart = JsonChart.Load(json)).View, () => chart.Apply(operations));

            for (var i = 0; i < expected.Length; i++)
                CollectionAssert.AreEqual(expected[i], actual[i], $"frame {i}");

            CollectionAssert.AreNotEqual(expected[2], expected[5], "something changed");
        }
        finally
        {
            CoreMotionCanvas.DebugElapsedMilliseconds = -1;
        }
    }

    private static (SourceGenDrawnView, Action) Cartesian<T>(T series, Action<T> change)
        where T : ISeries =>
            (new CartesianChart { Series = [series] }, () => change(series));

    /// <summary>A column series of numbers.</summary>
    private static (Func<(SourceGenDrawnView, Action)>, string, string) Values(
        double?[] values, Action<ObservableCollection<double?>> change, string operations, string? json = null) => (
            () =>
            {
                var all = new ObservableCollection<double?>(values);
                return Cartesian(new ColumnSeries<double?> { Values = all }, _ => change(all));
            },
            json ?? $$"""{ "series": [{ "type": "column", "values": [{{string.Join(", ", values)}}] }] }""",
            operations);
}
