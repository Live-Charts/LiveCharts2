using System.Collections.ObjectModel;
using LiveChartsCore;
using LiveChartsCore.DrawCommands;
using LiveChartsCore.DrawCommands.Drawing;
using LiveChartsCore.DrawCommands.Painting;
using LiveChartsCore.DrawCommands.VisualElements;
using LiveChartsCore.Json;
using LiveChartsCore.Kernel.Sketches;
using LiveChartsGeneratedCode;

namespace JsonTests;

/// <summary>The ids, the values that are read, and the mistakes in an operation.</summary>
[TestClass]
public class ApplyTests
{
    private const string Chart =
        """
        {
            "id": "chart",
            "title": { "type": "label", "text": "Sales", "paint": { "type": "solid", "color": "#80ff0000", "fontWeight": "bold", "fontSlant": "italic" } },
            "zoomMode": "x|noFit", "drawMargin": [10, null, 20, 30], "legendPosition": "right",
            "series": [
                { "type": "line", "id": "ana", "name": "Ana", "values": [2, null, 4.5], "geometry": "star", "animationsSpeed": 500, "lineSmoothness": 0 },
                { "type": "column", "id": "own", "mapping": { "y": "model.people" }, "values": [{ "people": 37, "city": { "name": "Tokyo" }, "tags": [1, "a", true, null] }] },
                { "type": "scatter", "values": [[1, 2]], "geometrySvg": "M0 0H1V1Z" },
                { "type": "line", "modelType": "dateTimePoint", "values": [{ "dateTime": "2026-01-02T03:04:05.678", "value": 4 }] },
                { "type": "line", "modelType": "timeSpanPoint", "values": [{ "timeSpan": "1.02:03:04", "value": 4 }] },
                { "type": "ohlc", "modelType": "financialPoint", "values": [{ "date": "2026-01-02", "high": 4, "open": 3, "close": 2, "low": 1 }] },
                { "type": "ohlc", "modelType": "financialPointI", "values": [{ "high": 4, "open": 3, "close": 2, "low": 1 }] },
                { "type": "line", "modelType": "errorPoint", "values": [{ "x": 1, "y": 2, "xError": 3, "yErrorI": 4, "yErrorJ": 5 }] },
                { "type": "line", "modelType": "errorValue", "values": [{ "y": 2, "yError": 3 }] },
                { "type": "line", "modelType": "errorDateTimePoint", "values": [{ "dateTime": "2026-01-02", "y": 2, "xError": 3, "yError": 4 }] },
                { "type": "box", "modelType": "boxValue", "values": [{ "max": 5, "thirdQuartile": 4, "firstQuartile": 2, "min": 1, "median": 3 }] },
                { "type": "rangeColumn", "modelType": "rangeValue", "values": [{ "low": 1, "high": 2 }] },
                { "type": "scatter", "values": [[1, 2, 3]] }
            ],
            "xAxes": [{ "type": "dateTimeAxis", "id": "x", "minLimit": "2026-01-02T18:30:00", "customSeparators": ["2026-01-03", "2026-01-04"] }],
            "yAxes": [{ "id": "y", "minLimit": 5, "labels": ["á", "b"], "padding": [1, 2, 3, 4] }],
            "sections": [{ "id": "s", "xi": "2026-01-03", "yi": 3, "fill": "#00ff7f" }]
        }
        """;


    [TestMethod]
    [DataRow("chart", "id", "\"chart\"")]
    [DataRow("chart", "zoomMode", "\"x|noFit\"")]
    [DataRow("chart", "legendPosition", "\"right\"")]
    [DataRow("chart", "drawMargin", "[10,null,20,30]")]
    [DataRow("chart", "title.text", "\"Sales\"")]
    [DataRow("chart", "title.id", "null")]
    [DataRow("chart", "title.paint.color", "\"#80ff0000\"")]
    [DataRow("chart", "title.paint.fontWeight", "\"bold\"")]
    [DataRow("chart", "title.paint.fontSlant", "\"italic\"")]
    [DataRow("chart", "series.count", "13")]
    [DataRow("chart", "series[0].id", "\"ana\"")]
    [DataRow("ana", "name", "\"Ana\"")]
    [DataRow("ana", "isVisible", "true")]
    [DataRow("ana", "zIndex", "0")]
    [DataRow("ana", "values", "[2,null,4.5]")]
    [DataRow("ana", "values.count", "3")]
    [DataRow("ana", "values[2]", "4.5")]
    [DataRow("ana", "geometry", "\"star\"")]
    [DataRow("ana", "geometrySvg", "null")]
    [DataRow("ana", "animationsSpeed", "\"00:00:00.5000000\"")]
    [DataRow("own", "values[0].people", "37")]
    [DataRow("own", "values", "[{\"people\":37,\"city\":{\"name\":\"Tokyo\"},\"tags\":[1,\"a\",true,null]}]")]
    [DataRow("chart", "series[2].geometry", "null")]
    [DataRow("chart", "series[2].geometrySvg", "\"M0 0H1V1Z\"")]
    [DataRow("chart", "series[2].values", "[{\"x\":1,\"y\":2}]")]
    [DataRow("chart", "series[3].values", "[{\"dateTime\":\"2026-01-02T03:04:05.678\",\"value\":4}]")]
    [DataRow("chart", "series[4].values", "[{\"timeSpan\":\"1.02:03:04\",\"value\":4}]")]
    [DataRow("chart", "series[5].values", "[{\"date\":\"2026-01-02T00:00:00\",\"high\":4,\"open\":3,\"close\":2,\"low\":1}]")]
    [DataRow("chart", "series[6].values", "[{\"high\":4,\"open\":3,\"close\":2,\"low\":1}]")]
    [DataRow("chart", "series[7].values", "[{\"x\":1,\"y\":2,\"xErrorI\":3,\"xErrorJ\":3,\"yErrorI\":4,\"yErrorJ\":5}]")]
    [DataRow("chart", "series[8].values", "[{\"y\":2,\"yErrorI\":3,\"yErrorJ\":3}]")]
    [DataRow("chart", "series[9].values", "[{\"dateTime\":\"2026-01-02T00:00:00\",\"y\":2,\"xErrorI\":3,\"xErrorJ\":3,\"yErrorI\":4,\"yErrorJ\":4}]")]
    [DataRow("chart", "series[10].values", "[{\"max\":5,\"thirdQuartile\":4,\"firstQuartile\":2,\"min\":1,\"median\":3}]")]
    [DataRow("chart", "series[11].values", "[{\"low\":1,\"high\":2}]")]
    [DataRow("chart", "series[12].values", "[{\"x\":1,\"y\":2,\"weight\":3}]")]
    [DataRow("x", "minLimit", "\"2026-01-02T18:30:00\"")]
    [DataRow("x", "maxLimit", "null")]
    [DataRow("x", "customSeparators", "[\"2026-01-03T00:00:00\",\"2026-01-04T00:00:00\"]")]
    [DataRow("y", "minLimit", "5")]
    [DataRow("y", "labels", "[\"\\u00E1\",\"b\"]")]
    [DataRow("y", "padding", "[1,2,3,4]")]
    [DataRow("s", "xi", "\"2026-01-03T00:00:00\"")]
    [DataRow("s", "yi", "3")]
    [DataRow("s", "fill.color", "\"#00ff7f\"")]
    public void GetReadsAValueAsItIsWritten(string target, string path, string expected) =>
        Assert.AreEqual(expected, JsonChart.Load(Chart).Apply($$"""{ "op": "get", "target": "{{target}}", "path": "{{path}}" }"""));

    [TestMethod]
    [DataRow("{ \"op\": ", "", "not a valid JSON")]
    [DataRow("5", "", "5 is not an operation")]
    [DataRow("""{ "path": "title" }""", "", "it needs \"op\"")]
    [DataRow("""{ "op": "push" }""", "", "\"push\" is not an operation: get, set, add, insert, removeAt, clear")]
    [DataRow("""{ "op": "get" }""", "", "it needs \"path\"")]
    [DataRow("""{ "op": "set", "path": "legendPosition" }""", "", "it needs \"value\"")]
    [DataRow("""{ "op": "insert", "path": "series[0].values", "value": 1 }""", "", "it needs \"index\"")]
    [DataRow("""{ "op": "add", "path": "series[0].values", "values": [1] }""", "", "\"values\" is not one of its names")]
    [DataRow("""{ "op": "get", "target": "anna", "path": "name" }""", "", "there is no object with the id \"anna\"")]
    [DataRow("""[{ "op": "get", "path": "series.count" }, { "op": "get" }]""", "[1]", "it needs \"path\"")]
    [DataRow("""{ "op": "get", "path": "series[a]" }""", "path", "is not a path")]
    [DataRow("""{ "op": "get", "path": "series[0" }""", "path", "is not a path")]
    [DataRow("""{ "op": "get", "path": "series[-1]" }""", "path", "is not a path")]
    [DataRow("""{ "op": "get", "path": "series[0]a" }""", "path", "is not a path")]
    [DataRow("""{ "op": "get", "path": "series[0]a1]" }""", "path", "is not a path")]
    [DataRow("""{ "op": "get", "path": "title..text" }""", "path", "is not a path")]
    [DataRow("""{ "op": "get", "path": "series[20].name" }""", "series[20]", "the list has 13 items")]
    [DataRow("""{ "op": "get", "path": "title[0]" }""", "title[0]", "it is not a list")]
    [DataRow("""{ "op": "get", "path": "tittle" }""", "tittle", "there is no property with this name")]
    [DataRow("""{ "op": "get", "path": "title" }""", "title", "it is an object (DrawnLabelVisual), only its properties can be read")]
    [DataRow("""{ "op": "get", "path": "series" }""", "series", "it is an object (LineSeries), only")]
    [DataRow("""{ "op": "get", "path": "drawMarginFrame.fill" }""", "drawMarginFrame", "it is null")]
    [DataRow("""{ "op": "get", "target": "own", "path": "values[0].peple" }""", "own.values[0].peple", "it has no \"peple\"")]
    [DataRow("""{ "op": "set", "target": "ana", "path": "lineSmothness", "value": 1 }""", "ana.lineSmothness", "there is no property with this name")]
    [DataRow("""{ "op": "set", "target": "ana", "path": "lineSmoothness", "value": "a" }""", "ana.lineSmoothness", "\"a\" is not a number")]
    [DataRow("""{ "op": "set", "target": "ana", "path": "id", "value": "b" }""", "ana.id", "\"id\" can not change, set a new object")]
    [DataRow("""{ "op": "set", "target": "own", "path": "mapping", "value": {} }""", "own.mapping", "\"mapping\" can not change")]
    [DataRow("""{ "op": "set", "target": "own", "path": "values[0].peple", "value": 1 }""", "own.values[0].peple", "it has no \"peple\"")]
    [DataRow("""{ "op": "set", "target": "own", "path": "values[0].people", "value": "many" }""", "own.values[0].people", "is not a number or a date")]
    [DataRow("""{ "op": "set", "target": "ana", "path": "values[3]", "value": 1 }""", "ana.values[3]", "the list has 3 items")]
    [DataRow("""{ "op": "set", "target": "ana", "path": "values[0]", "value": "a" }""", "ana.values[0]", "\"a\" is not a number")]
    [DataRow("""{ "op": "add", "target": "ana", "path": "values", "value": [1, 2] }""", "ana.values", "[1, 2] is not a number")]
    [DataRow("""{ "op": "add", "target": "ana", "path": "name", "value": 1 }""", "ana.name", "it is not a list")]
    [DataRow("""{ "op": "insert", "target": "ana", "path": "values", "index": 4, "value": 1 }""", "ana.values", "there is no position 4, the list has 3 items")]
    [DataRow("""{ "op": "removeAt", "target": "ana", "path": "values", "index": 3 }""", "ana.values", "there is no position 3")]
    [DataRow("""{ "op": "removeAt", "target": "ana", "path": "values", "index": -1 }""", "ana.values", "there is no position -1")]
    [DataRow("""{ "op": "add", "path": "series", "value": { "type": "pie", "values": [1] } }""", "series", "a pie series needs \"chart\": \"pie\"")]
    [DataRow("""{ "op": "add", "path": "series", "value": { "type": "line", "id": "ana" } }""", "series.id", "there is already an object with the id \"ana\"")]
    [DataRow("""{ "op": "set", "path": "xAxes[0]", "value": { "id": "y" } }""", "xAxes[0].id", "there is already an object with the id \"y\"")]
    public void AMistakeIsAnErrorAndDoesNothing(string operation, string path, string message)
    {
        var chart = JsonChart.Load(Chart);
        var before = Read();

        var error = Assert.ThrowsExactly<JsonChartException>(() => chart.Apply(operation));

        Assert.AreEqual(path, error.Path);
        Assert.Contains(message, error.Message);
        Assert.AreEqual(before, Read());

        string Read() => string.Join(' ', ((string[])["series.count", "series[0].values", "series[0].lineSmoothness", "series[1].values", "xAxes[0].id"])
            .Select(x => chart.Apply($$"""{ "op": "get", "path": "{{x}}" }""")));
    }

    [TestMethod]
    public void GetReturnsTheObjectOfCSharp()
    {
        var chart = JsonChart.Load(Chart);
        var view = (CartesianChart)chart.View;

        Assert.AreSame(view, chart.Get<CartesianChart>("chart"));
        Assert.AreSame(view.Series.First(), chart.Get<ISeries>("ana"));
        Assert.AreSame(view.YAxes.First(), chart.Get<Axis>("y"));

        _ = Assert.ThrowsExactly<JsonChartException>(() => chart.Get<ISeries>("anna"));
        Assert.Contains("\"ana\" is not a Axis", Assert.ThrowsExactly<JsonChartException>(() => chart.Get<Axis>("ana")).Message);
    }

    [TestMethod]
    public void TheOperationsBeforeAMistakeAreDone()
    {
        var chart = JsonChart.Load(Chart);

        _ = Assert.ThrowsExactly<JsonChartException>(() => chart.Apply(
            """
            [
                { "op": "set", "target": "ana", "path": "name", "value": "1" },
                { "op": "set", "target": "ana", "path": "nme", "value": "2" },
                { "op": "set", "target": "ana", "path": "name", "value": "3" }
            ]
            """));

        Assert.AreEqual("1", chart.Get<ISeries>("ana").Name);
    }

    /// <summary>The id of an object that is not in the chart anymore can be used again.</summary>
    [TestMethod]
    [DataRow("""{ "op": "removeAt", "path": "series", "index": 0 }""")]
    [DataRow("""{ "op": "clear", "path": "series" }""")]
    [DataRow("""{ "op": "set", "path": "series", "value": [] }""")]
    [DataRow("""{ "op": "set", "path": "series[0]", "value": { "type": "line" } }""")]
    public void AnIdLeavesWithItsObject(string operation)
    {
        var chart = JsonChart.Load(Chart);
        var old = chart.Get<ISeries>("ana");
        _ = chart.Apply(operation);

        _ = Assert.ThrowsExactly<JsonChartException>(() => chart.Get<ISeries>("ana"));
        Assert.AreSame(chart.View, chart.Get<CartesianChart>("chart"));

        _ = chart.Apply("""{ "op": "add", "path": "series", "value": { "type": "column", "id": "ana" } }""");
        Assert.AreNotSame(old, chart.Get<ISeries>("ana"));
    }

    [TestMethod]
    [DataRow("""{ "op": "set", "path": "series", "value": [{ "type": "column", "id": "ana" }, { "type": "column", "id": "own" }] }""", "ana")]
    [DataRow("""{ "op": "set", "path": "series[0]", "value": { "type": "column", "id": "ana" } }""", "ana")]
    [DataRow("""{ "op": "set", "path": "yAxes", "value": [{ "id": "y" }] }""", "y")]
    public void ANewObjectCanHaveTheIdOfTheOldOne(string operation, string id)
    {
        var chart = JsonChart.Load(Chart);
        var old = chart.Get<object>(id);
        _ = chart.Apply(operation);

        Assert.AreNotSame(old, chart.Get<object>(id));
    }

    /// <summary>The object was not added, its id is free.</summary>
    [TestMethod]
    public void AnIdIsNotUsedWhenThereIsAMistake()
    {
        var chart = JsonChart.Load("{}");

        _ = Assert.ThrowsExactly<JsonChartException>(() => chart.Apply("""{ "op": "add", "path": "series", "value": { "type": "line", "id": "a", "nme": "" } }"""));
        _ = chart.Apply("""{ "op": "add", "path": "series", "value": { "type": "line", "id": "a" } }""");

        Assert.IsNotNull(chart.Get<ISeries>("a"));
    }

    [TestMethod]
    public void TwoObjectsCanNotHaveTheSameId()
    {
        var error = Assert.ThrowsExactly<JsonChartException>(() => JsonChart.Load("""{ "series": [{ "type": "line", "id": "a" }], "xAxes": [{ "id": "a" }] }"""));

        Assert.AreEqual("xAxes[0].id: there is already an object with the id \"a\"", error.Message);
    }

    [TestMethod]
    [DataRow("""[{ "v": 1 }]""", "series[0].values[0]", "it has no \"name\", the \"key\" of the series")]
    [DataRow("""[{ "name": "a", "v": 1 }, { "name": "a", "v": 2 }]""", "series[0].values[1]", "there are two objects with the same \"name\"")]
    [DataRow("[1, 2]", "series[0].values", "a \"key\" is only for your own objects")]
    public void AKeyNeedsToBeInAllTheObjects(string values, string path, string message)
    {
        var mapping = values.Contains("name") || values.Contains('v') ? "\"mapping\": { \"y\": \"model.v\" }," : string.Empty;
        var error = Assert.ThrowsExactly<JsonChartException>(() =>
            JsonChart.Load($$"""{ "series": [{ "type": "row", {{mapping}} "key": "name", "values": {{values}} }] }"""));

        Assert.AreEqual(path, error.Path);
        Assert.Contains(message, error.Message);
    }

    [TestMethod]
    [DataRow("""{ "chart": "pie", "series": [{ "type": "gauge", "gaugeValue": 5 }] }""", """{ "op": "add", "path": "series[0].values", "value": 1 }""", "the value of a gauge is its \"gaugeValue\"")]
    [DataRow("""{ "chart": "sankey", "series": [{ "type": "sankey", "values": [{ "name": "a" }] }] }""", """{ "op": "set", "path": "series[0].values", "value": [] }""", "set a new series")]
    [DataRow("""{ "series": [{ "type": "line", "stroke": { "type": "solid", "color": "#f00", "pathEffect": { "type": "dash", "array": [3, 3] } } }] }""", """{ "op": "set", "path": "series[0].stroke.pathEffect.phase", "value": 1 }""", "a DashEffect is not from the JSON, set a new one")]
    public void WhatCanNotChangeSaysWhatToDo(string json, string operation, string message) =>
        Assert.Contains(message, Assert.ThrowsExactly<JsonChartException>(() => JsonChart.Load(json).Apply(operation)).Message);

    [TestMethod]
    public void AnObjectWithoutAKeyIsNotKept()
    {
        var chart = JsonChart.Load("""{ "series": [{ "type": "row", "id": "a", "key": "name", "mapping": { "y": "model.v" }, "values": [{ "name": "x", "v": 1 }] }] }""");
        var x = Models()[0];

        _ = chart.Apply("""{ "op": "add", "target": "a", "path": "values", "value": { "v": 2 } }""");
        _ = chart.Apply("""{ "op": "set", "target": "a", "path": "values", "value": [{ "name": "y", "v": 5 }, { "name": "x", "v": 3 }] }""");

        Assert.HasCount(2, Models());
        Assert.AreSame(x, Models()[1]);
        Assert.AreEqual(3, x.Coordinate.PrimaryValue);

        List<SpecModel> Models() => [.. chart.Get<ISeries>("a").Values!.Cast<SpecModel>()];
    }

    [TestMethod]
    public void AnErrorOfLiveChartsSaysWhereItIs()
    {
        var chart = JsonChart.Load(Chart);
        ((System.ComponentModel.INotifyPropertyChanged)chart.Get<Axis>("y")).PropertyChanged += (_, _) => throw new InvalidOperationException("no");

        var error = Assert.ThrowsExactly<JsonChartException>(() => chart.Apply("""{ "op": "set", "target": "y", "path": "minLimit", "value": 1 }"""));

        Assert.AreEqual("y.minLimit: no", error.Message);
    }

    [TestMethod]
    public void AListOfCSharpCanNotChange()
    {
        var chart = JsonChart.Load("{}");
        ((CartesianChart)chart.View).Series = [new LineSeries<int> { Values = [1, 2] }];

        foreach (var operation in (string[])[
            """{ "op": "add", "path": "series[0].values", "value": 1 }""", """{ "op": "removeAt", "path": "series", "index": 0 }""",
            """{ "op": "clear", "path": "series" }""", """{ "op": "set", "path": "series[0].values[0]", "value": 1 }"""])
            Assert.Contains("this list is not from the JSON, set a new one", Assert.ThrowsExactly<JsonChartException>(() => chart.Apply(operation)).Message);
    }

    [TestMethod]
    public void AGaugeChanges()
    {
        var chart = JsonChart.Load("""{ "chart": "pie", "series": [{ "type": "angularGauge", "id": "a", "gaugeValue": 5 }] }""");

        Assert.AreEqual("8", chart.Apply("""[{ "op": "set", "target": "a", "path": "gaugeValue", "value": 8 }, { "op": "get", "target": "a", "path": "gaugeValue" }]"""));
    }

    /// <summary>C# code can change the objects of the user, and add values, without a JSON.</summary>
    [TestMethod]
    public void AnObjectOfTheUserChangesInCSharp()
    {
        var chart = JsonChart.Load(Chart);
        var model = chart.Get<ISeries>("own").Values!.Cast<SpecModel>().Single();
        var changes = new List<string?>();
        model.PropertyChanged += (_, e) => changes.Add(e.PropertyName);

        model["people"] = 38; // an int
        Assert.AreEqual(38, (double)model["people"]!);
        Assert.AreEqual(38, model.Coordinate.PrimaryValue);

        _ = Assert.ThrowsExactly<JsonChartException>(() => model["people"] = "many");
        Assert.AreEqual(38, (double)model["people"]!);

        CollectionAssert.AreEqual(new[] { "people" }, changes);

        ((ObservableCollection<double?>)chart.Get<ISeries>("ana").Values!).Add(8);
        Assert.AreEqual("[2,null,4.5,8]", chart.Apply("""{ "op": "get", "target": "ana", "path": "values" }"""));
    }

    [TestMethod]
    public void TheChartUpdatesByItself()
    {
        var chart = JsonChart.Load("""{ "title": { "type": "label", "text": "before" }, "series": [{ "type": "line", "values": [1, 2] }] }""");
        var updates = 0;
        var writer = new CommandsWriter();
        ((IChartView)chart.View).UpdateStarted += _ => Interlocked.Increment(ref updates);
        chart.View.Resize(600, 400);
        chart.View.Load();
        WaitForAnUpdateAfter(0);
        DrawFor(200);

        // a label does not tell the chart that it changed
        var before = Volatile.Read(ref updates);
        _ = chart.Apply("""{ "op": "get", "path": "title.text" }""");
        DrawFor(200);
        Assert.AreEqual(before, Volatile.Read(ref updates));

        _ = chart.Apply("""{ "op": "set", "path": "title.text", "value": "after" }""");
        WaitForAnUpdateAfter(before);

        // to read again does not update it either
        DrawFor(200);
        before = Volatile.Read(ref updates);
        _ = chart.Apply("""{ "op": "get", "path": "title.text" }""");
        DrawFor(200);
        Assert.AreEqual(before, Volatile.Read(ref updates));

        // a chart only updates when it is on the screen, something is drawing it
        void WaitForAnUpdateAfter(int count) =>
            Assert.IsTrue(SpinWait.SpinUntil(() => { DrawFor(10); return Volatile.Read(ref updates) > count; }, 5000));

        void DrawFor(int milliseconds)
        {
            var end = Environment.TickCount64 + milliseconds;

            do
            {
                _ = chart.View.DrawFrame(writer);
                Thread.Sleep(10);
            }
            while (Environment.TickCount64 < end);
        }
    }
}
