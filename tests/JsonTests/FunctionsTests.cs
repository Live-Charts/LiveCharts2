using LiveChartsCore;
using LiveChartsCore.Defaults;
using LiveChartsCore.Drawing;
using LiveChartsCore.DrawCommands;
using LiveChartsCore.DrawCommands.Drawing.Geometries;
using LiveChartsCore.DrawCommands.Painting;
using LiveChartsCore.DrawCommands.VisualElements;
using LiveChartsCore.Json;
using LiveChartsCore.Kernel;
using LiveChartsCore.Kernel.Events;
using LiveChartsCore.Kernel.Sketches;
using LiveChartsCore.Motion;
using LiveChartsCore.VisualElements;
using LiveChartsCore.VisualStates;
using LiveChartsGeneratedCode;

namespace JsonTests;

/// <summary>The functions that a JSON names, they are the delegates of C#.</summary>
[TestClass]
public class FunctionsTests
{
    private static readonly DateTime s_day = new(2026, 1, 1);

    private static readonly Dictionary<string, Delegate> s_functions = new()
    {
        ["money"] = (double value) => $"${value:N0}",
        ["day"] = (DateTime date) => $"day {date.Day}",
        ["seconds"] = (TimeSpan time) => $"{time.TotalSeconds}s",
        ["point"] = (ChartPoint point) => $"<{point.Coordinate.PrimaryValue}>",
        ["title"] = (ChartPoint point) => $"({point.Index})",
        ["square"] = (float time) => time * time,
        ["log"] = (double value, int index) => new Coordinate(index, Math.Log10(value)),
        ["people"] = (SpecModel model, int index) => new Coordinate(index, (double)model["people"]! * 2),
        ["paint"] = (ChartPoint point) => Paint(point),
        ["danger"] = (ChartPoint point) => Danger(point),
        ["wrong"] = (int value) => value,
    };

    private static readonly Dictionary<string, (Func<SourceGenDrawnView> Create, string Json)> s_all = new()
    {
        ["Labeler"] = (
            () => new CartesianChart
            {
                Series = [new ColumnSeries<double> { Values = [2000, 5000], DataLabelsPaint = Black(), DataLabelsFormatter = x => $"<{x.Coordinate.PrimaryValue}>" }],
                YAxes = [new Axis { Labeler = x => $"${x:N0}" }]
            },
            """
            {
                "series": [{ "type": "column", "values": [2000, 5000], "dataLabelsPaint": "#000", "dataLabelsFormatter": "@point" }],
                "yAxes": [{ "labeler": "@money" }]
            }
            """),

        ["Tooltip"] = (
            () => new CartesianChart
            {
                Series = [new LineSeries<double> { Values = [2, 5, 4], XToolTipLabelFormatter = x => $"({x.Index})", YToolTipLabelFormatter = x => $"<{x.Coordinate.PrimaryValue}>" }]
            },
            """{ "series": [{ "type": "line", "values": [2, 5, 4], "xToolTipLabelFormatter": "@title", "yToolTipLabelFormatter": "@point" }] }"""),

        ["DateFormatter"] = (
            () => new CartesianChart
            {
                Series = [new LineSeries<DateTimePoint> { Values = [new(s_day, 1), new(s_day.AddDays(1), 3)] }],
                XAxes = [new DateTimeAxis(TimeSpan.FromDays(1), x => $"day {x.Day}")]
            },
            """
            {
                "series": [{ "type": "line", "modelType": "dateTimePoint", "values": [{ "dateTime": "2026-01-01", "value": 1 }, { "dateTime": "2026-01-02", "value": 3 }] }],
                "xAxes": [{ "type": "dateTimeAxis", "dateFormatter": "@day" }]
            }
            """),

        ["TimeFormatter"] = (
            () => new CartesianChart
            {
                Series = [new LineSeries<TimeSpanPoint> { Values = [new(TimeSpan.FromSeconds(1), 1), new(TimeSpan.FromSeconds(2), 3)] }],
                XAxes = [new TimeSpanAxis(TimeSpan.FromSeconds(1), x => $"{x.TotalSeconds}s")]
            },
            """
            {
                "series": [{ "type": "line", "modelType": "timeSpanPoint", "values": [{ "timeSpan": 1000, "value": 1 }, { "timeSpan": 2000, "value": 3 }] }],
                "xAxes": [{ "type": "timeSpanAxis", "interval": "0:0:1", "timeFormatter": "@seconds" }]
            }
            """),

        ["EasingByName"] = (
            () => new CartesianChart { EasingFunction = EasingFunctions.BounceOut, Series = [new ColumnSeries<double> { Values = [2, 5] }] },
            """{ "easingFunction": "bounceOut", "series": [{ "type": "column", "values": [2, 5] }] }"""),

        ["EasingFunction"] = (
            () => new CartesianChart { Series = [new ColumnSeries<double> { Values = [2, 5], EasingFunction = x => x * x }] },
            """{ "series": [{ "type": "column", "values": [2, 5], "easingFunction": "@square" }] }"""),

        ["MappingOfNumbers"] = (
            () => new CartesianChart { Series = [new ColumnSeries<double?> { Values = [10, null, 1000], Mapping = (x, i) => new(i, Math.Log10(x!.Value)) }] },
            """{ "series": [{ "type": "column", "values": [10, null, 1000], "mapping": "@log" }] }"""),

        ["MappingOfObjects"] = (
            () => new CartesianChart { Series = [new ColumnSeries<double> { Values = [4, 10] }] },
            """{ "series": [{ "type": "column", "values": [{ "people": 2 }, { "people": 5 }], "mapping": "@people" }] }"""),

        ["PointMeasured"] = (
            () =>
            {
                var series = new ColumnSeries<double> { Values = [2, 5, 4] };
                series.PointMeasured += x => Paint(x);
                return new CartesianChart { Series = [series] };
            },
            """{ "series": [{ "type": "column", "values": [2, 5, 4], "pointMeasured": "@paint" }] }"""),

        ["PointCreated"] = (
            () =>
            {
                var series = new ColumnSeries<double> { Values = [2, 5, 4] };
                series.PointCreated += x => Paint(x);
                return new CartesianChart { Series = [series] };
            },
            """{ "series": [{ "type": "column", "values": [2, 5, 4], "pointCreated": "@paint" }] }"""),

        ["VisualStates"] = (
            () =>
            {
                var series = new ColumnSeries<double> { Values = [2, 5, 4], DataLabelsPaint = Black() };
                _ = series.HasState("Danger", [(nameof(DrawnGeometry.Fill), new SolidColorPaint(new(255, 0, 0)))]);
                _ = series.HasState("LabelDanger", [(nameof(LabelGeometry.TextSize), 30f)]);
                _ = series.HasState("Hover", [(nameof(DrawnGeometry.Opacity), 0.2f)]);
                series.PointMeasured += x => Danger(x);
                return new CartesianChart { Series = [series] };
            },
            """
            {
                "series": [{
                    "type": "column", "values": [2, 5, 4], "dataLabelsPaint": "#000", "pointMeasured": "@danger",
                    "visualStates": {
                        "Danger": { "set": { "fill": "#f00" } },
                        "LabelDanger": { "element": "label", "set": { "textSize": 30 } },
                        "Hover": { "set": { "opacity": 0.2 } }
                    }
                }]
            }
            """),
    };

    public static IEnumerable<object[]> Names => s_all.Keys.Select(x => new object[] { x });

    [TestMethod]
    [DynamicData(nameof(Names))]
    public void TheFunctionsAreTheOnesOfCSharp(string name)
    {
        var (create, json) = s_all[name];

        try
        {
            var expected = Frames.Get(create);
            var actual = Frames.Get(() => JsonChart.Load(json, s_functions).View);

            for (var i = 0; i < expected.Length; i++)
                CollectionAssert.AreEqual(expected[i], actual[i], $"frame {i}");
        }
        finally
        {
            CoreMotionCanvas.DebugElapsedMilliseconds = -1;
        }
    }

    [TestMethod]
    public void AFunctionCanChange()
    {
        try
        {
            JsonChart chart = null!;
            var expected = Frames.Get(s_all["Labeler"].Create);
            var actual = Frames.Get(
                () => (chart = JsonChart.Load("""{ "series": [{ "type": "column", "id": "a", "values": [2000, 5000], "dataLabelsPaint": "#000", "pointMeasured": "@paint" }], "yAxes": [{ "id": "y" }] }""", s_functions)).View,
                () => chart.Apply(
                    """
                    [
                        { "op": "set", "target": "y", "path": "labeler", "value": "@money" },
                        { "op": "set", "target": "a", "path": "dataLabelsFormatter", "value": "@point" },
                        { "op": "set", "target": "a", "path": "pointMeasured", "value": "@clear" }
                    ]
                    """.Replace("\"@clear\"", "null")));

            // the paint of a point stays until a function changes it, as in C#
            CollectionAssert.AreNotEqual(expected[2], actual[5]);

            actual = Frames.Get(
                () => (chart = JsonChart.Load("""{ "series": [{ "type": "column", "values": [2000, 5000], "dataLabelsPaint": "#000" }] }""", s_functions)).View,
                () => chart.Apply("""[{ "op": "add", "path": "yAxes", "value": { "labeler": "@money" } }, { "op": "set", "path": "series[0].dataLabelsFormatter", "value": "@point" }]"""));

            CollectionAssert.AreEqual(expected[2], actual[5]);
        }
        finally
        {
            CoreMotionCanvas.DebugElapsedMilliseconds = -1;
        }
    }

    [TestMethod]
    public void TheEventsAreTheCommandsOfCSharp()
    {
        var events = new List<string>();
        var functions = new Dictionary<string, Delegate>
        {
            ["pressed"] = (PointerCommandArgs x) => events.Add($"pressed {x.PointerPosition.X},{x.PointerPosition.Y}"),
            ["move"] = (PointerCommandArgs x) => events.Add("move"),
            ["released"] = (PointerCommandArgs x) => events.Add("released"),
            ["data"] = (IEnumerable<ChartPoint> x) => events.Add($"data {x.Single().Index}"),
            ["hovered"] = (HoverCommandArgs x) => events.Add($"hovered {x.NewPoints?.Single().Index}"),
            ["updated"] = (ChartCommandArgs x) => events.Add("updated"),
            ["visuals"] = (VisualElementsEventArgs x) => events.Add($"visuals {x.VisualElements.Count()}"),
            ["title"] = (IInteractable x, VisualElementEventArgs args) => events.Add($"title {x is DrawnLabelVisual}"),
        };

        var chart = JsonChart.Load(
            """
            {
                "pointerPressed": "@pressed", "pointerMove": "@move", "pointerReleased": "@released", "dataPointerDown": "@data",
                "hoveredPointsChanged": "@hovered", "updateStarted": "@updated", "visualElementsPointerDown": "@visuals",
                "title": { "type": "label", "text": "Sales", "textSize": 40, "pointerDown": "@title" },
                "series": [{ "type": "column", "values": [5] }]
            }
            """, functions);

        _ = Frames.Get(() => chart.View);
        Assert.Contains("updated", events);
        Assert.Contains("hovered 0", events);
        events.Clear();

        var view = (SourceGenChart)chart.View;
        view.PointerMove(300, 200);
        view.PointerDown(300, 200);
        view.PointerUp(300, 200);
        view.PointerDown(300, 20);

        Assert.Contains("move", events);
        Assert.Contains("pressed 300,200", events);
        Assert.Contains("released", events);
        Assert.Contains("data 0", events);
        Assert.Contains("visuals 1", events);
        Assert.Contains("title True", events);

        // null removes it
        events.Clear();
        _ = chart.Apply("""{ "op": "set", "path": "pointerMove", "value": null }""");
        view.PointerMove(300, 200);
        Assert.DoesNotContain("move", events);
    }

    /// <summary>A point is created once, and it is measured each time.</summary>
    [TestMethod]
    public void AnEventOfASeriesHasOneFunction()
    {
        try
        {
            var calls = new List<string>();
            var functions = new Dictionary<string, Delegate>
            {
                ["created"] = (ChartPoint x) => calls.Add("created"),
                ["old"] = (ChartPoint x) => calls.Add("old"),
                ["new"] = (ChartPoint x) => calls.Add("new"),
            };

            JsonChart chart = null!;
            _ = Frames.Get(
                () => (chart = JsonChart.Load("""{ "series": [{ "type": "column", "values": [5], "pointCreated": "@created", "pointMeasured": "@old" }] }""", functions)).View,
                () => chart.Apply("""[{ "op": "set", "path": "series[0].pointMeasured", "value": "@new" }, { "op": "set", "path": "series[0].pointCreated", "value": "@created" }, { "op": "add", "path": "series[0].values", "value": 1 }]"""));

            // the first measure, the one of the change with two points, and the one of the tooltip
            Assert.AreEqual("created created new new new new old", string.Join(' ', calls.Order()));
        }
        finally
        {
            CoreMotionCanvas.DebugElapsedMilliseconds = -1;
        }
    }

    /// <summary>All the names of the easing functions.</summary>
    [TestMethod]
    public void AllTheEasingsOfLiveChartsHaveAName()
    {
        foreach (var property in typeof(EasingFunctions).GetProperties())
        {
            if (property.GetValue(null) is not Func<float, float> expected) continue;

            var name = System.Text.Json.JsonNamingPolicy.CamelCase.ConvertName(property.Name);
            var easing = ((CartesianChart)JsonChart.Load($$"""{ "easingFunction": "{{name}}" }""").View).EasingFunction!;

            foreach (var time in (float[])[0, 0.1f, 0.4f, 0.7f, 1]) Assert.AreEqual(expected(time), easing(time), name);
        }
    }

    [TestMethod]
    [DataRow("""{ "easingFunction": "bounce" }""", "easingFunction", "\"bounce\" is not an easing of LiveCharts")]
    [DataRow("""{ "easingFunction": "@bounce" }""", "easingFunction", "there is no \"bounce\" in the functions of the chart, it is a Func<float, float>")]
    [DataRow("""{ "yAxes": [{ "labeler": "money" }] }""", "yAxes[0].labeler", "\"money\" is not the name of a function (\"@myFunction\")")]
    [DataRow("""{ "yAxes": [{ "labeler": "@point" }] }""", "yAxes[0].labeler", "the function \"@point\" is a Func<ChartPoint, string>, and it must be a Func<double, string>")]
    [DataRow("""{ "series": [{ "type": "line", "dataLabelsFormatter": "@money" }] }""", "series[0].dataLabelsFormatter", "it must be a Func<ChartPoint, string>")]
    [DataRow("""{ "series": [{ "type": "line", "pointMeasured": "@money" }] }""", "series[0].pointMeasured", "it must be a Action<ChartPoint>")]
    [DataRow("""{ "series": [{ "type": "line", "mapping": "@wrong" }] }""", "series[0].mapping", "must be a Func<SpecModel, int, Coordinate>, or a Func<double, int, Coordinate>")]
    [DataRow("""{ "pointerPressed": "@money" }""", "pointerPressed", "it must be a Action<PointerCommandArgs>")]
    [DataRow("""{ "pointerPressedCommand": "@money" }""", "pointerPressedCommand", "the function of a command is \"pointerPressed\"")]
    [DataRow("""{ "series": [{ "type": "line", "visualStates": [] }] }""", "series[0].visualStates", "[] is not an object")]
    [DataRow("""{ "series": [{ "type": "line", "visualStates": { "A": { "fill": "#f00" } } }] }""", "series[0].visualStates.A", "\"fill\" is not one of its names: element, set")]
    [DataRow("""{ "series": [{ "type": "line", "visualStates": { "A": { "element": "shape", "set": {} } } }] }""", "series[0].visualStates.A", "\"shape\" is not an \"element\"")]
    [DataRow("""{ "series": [{ "type": "line", "visualStates": { "A": { "set": { "fil": "#f00" } } } }] }""", "series[0].visualStates.A.set.fil", "there is no property with this name")]
    [DataRow("""{ "series": [{ "type": "line", "visualStates": { "A": { "set": { "svgPath": "M0 0" } } } }] }""", "series[0].visualStates.A.set", "\"svgPath\" can not be in a visual state")]
    [DataRow("""{ "chart": "treemap", "series": [{ "type": "treemap", "labelMapper": "@money" }] }""", "series[0].labelMapper", "the values of a treemap are nodes")]
    [DataRow("""{ "chart": "treemap", "series": [{ "type": "treemap", "valueMapper": "@money" }] }""", "series[0].valueMapper", "the values of a treemap are nodes")]
    [DataRow("""{ "chart": "treemap", "series": [{ "type": "treemap", "childrenMapper": "@money" }] }""", "series[0].childrenMapper", "the values of a treemap are nodes")]
    public void AMistakeIsAnError(string json, string path, string message)
    {
        var error = Assert.ThrowsExactly<JsonChartException>(() => JsonChart.Load(json, s_functions));

        Assert.AreEqual(path, error.Path);
        Assert.Contains(message, error.Message);
    }

    [TestMethod]
    [DataRow("""{ "op": "set", "path": "xAxes[0].dateFormatter", "value": "@day" }""", "\"dateFormatter\" can not change, set a new axis")]
    [DataRow("""{ "op": "set", "path": "title.pointerDown", "value": "@day" }""", "\"pointerDown\" can not change, set a new object")]
    [DataRow("""{ "op": "get", "path": "xAxes[0].labeler" }""", "there is no property with this name")]
    public void WhatCanNotChangeSaysWhatToDo(string operation, string message)
    {
        var chart = JsonChart.Load("""{ "title": { "type": "label" }, "xAxes": [{ "type": "dateTimeAxis" }] }""", s_functions);

        Assert.Contains(message, Assert.ThrowsExactly<JsonChartException>(() => chart.Apply(operation)).Message);
    }

    private static SolidColorPaint Black() => new(new(0, 0, 0));

    private static void Paint(ChartPoint point)
    {
        if (point.Index == 1 && point.Context.Visual is DrawnGeometry visual) visual.Fill = new SolidColorPaint(new(0, 255, 0));
    }

    private static void Danger(ChartPoint point)
    {
        if (point.Coordinate.PrimaryValue < 5) return;
        point.Context.Series.VisualStates.SetState("Danger", point.Context.Visual);
        point.Context.Series.VisualStates.SetState("LabelDanger", point.Context.Label);
    }
}
