using LiveChartsCore.Json;

namespace JsonTests;

/// <summary>A mistake in a JSON is an error that says where it is, a chart never ignores it.</summary>
[TestClass]
public class ErrorsTests
{
    [TestMethod]
    [DataRow("{ \"series\": ", "", "not a valid JSON")]
    [DataRow("[]", "", "is not an object")]
    [DataRow("""{ "type": "pie" }""", "", "a chart has no \"type\"")]
    [DataRow("""{ "chart": "pies" }""", "", "\"pies\" is not a kind of chart")]
    [DataRow("""{ "serie": [] }""", "serie", "there is no property with this name")]
    [DataRow("""{ "Series": [] }""", "Series", "there is no property with this name")]
    [DataRow("""{ "series": {} }""", "series", "is not a list")]
    [DataRow("""{ "series": [{ "values": [1] }] }""", "series[0]", "it needs a \"type\"")]
    [DataRow("""{ "series": [{ "type": "lines" }] }""", "series[0]", "there is no \"lines\" type")]
    [DataRow("""{ "series": [{ "type": "axis" }] }""", "series[0]", "a \"axis\" can not be here")]
    [DataRow("""{ "series": [{ "type": "line" }, { "type": "line", "lineSmothness": 1 }] }""", "series[1].lineSmothness", "there is no property with this name in \"line\"")]
    [DataRow("""{ "series": [{ "type": "line", "lineSmoothness": "a lot" }] }""", "series[0].lineSmoothness", "\"a lot\" is not a number or a date")]
    [DataRow("""{ "series": [{ "type": "line", "lineSmoothness": null }] }""", "series[0].lineSmoothness", "null is not a number")]
    [DataRow("""{ "series": [{ "type": "line", "fill": "red" }] }""", "series[0].fill", "\"red\" is not a color")]
    [DataRow("""{ "series": [{ "type": "line", "fill": "$red" }] }""", "series[0].fill", "there is no \"red\" in the resources")]
    [DataRow("""{ "series": [{ "type": "line", "fill": { "color": "#f00" } }] }""", "series[0].fill", "it needs a \"type\"")]
    [DataRow("""{ "series": [{ "type": "line", "fill": { "type": "linearGradient" } }] }""", "series[0].fill", "it needs \"gradientStops\"")]
    [DataRow("""{ "series": [{ "type": "line", "fill": { "type": "solid", "fontWeight": "fat" } }] }""", "series[0].fill.fontWeight", "\"fat\" is not thin, ")]
    [DataRow("""{ "series": [{ "type": "line", "fill": { "type": "solid", "fontSlant": 1 } }] }""", "series[0].fill.fontSlant", "1 is not upright, italic, oblique")]
    [DataRow("""{ "series": [{ "type": "line", "zIndex": 1.5 }] }""", "series[0].zIndex", "1.5 is not an integer number")]
    [DataRow("""{ "series": [{ "type": "line", "isVisible": 1 }] }""", "series[0].isVisible", "1 is not true or false")]
    [DataRow("""{ "series": [{ "type": "line", "name": 1 }] }""", "series[0].name", "1 is not a text")]
    [DataRow("""{ "series": [{ "type": "line", "animationsSpeed": "fast" }] }""", "series[0].animationsSpeed", "\"fast\" is not a time")]
    [DataRow("""{ "series": [{ "type": "line", "dataLabelsFormatter": "x" }] }""", "series[0].dataLabelsFormatter", "\"x\" is not the name of a function")]
    [DataRow("""{ "series": [{ "type": "line", "geometry": "moon" }] }""", "series[0].geometry", "\"moon\" is not a geometry")]
    [DataRow("""{ "series": [{ "type": "line", "geometry": "star", "geometrySvg": "M0 0L1 1" }] }""", "series[0]", "not both")]
    [DataRow("""{ "series": [{ "type": "line", "geometrySvg": "what" }] }""", "series[0].geometrySvg", "\"what\" is not a SVG path")]
    [DataRow("""{ "series": [{ "type": "box", "geometry": "star" }] }""", "series[0].geometry", "there is no property with this name in \"box\"")]
    [DataRow("""{ "series": [{ "type": "line", "values": 1 }] }""", "series[0].values", "1 is not a list")]
    [DataRow("""{ "series": [{ "type": "line", "values": ["a"] }] }""", "series[0].values", "the values are numbers, [x, y] points or objects")]
    [DataRow("""{ "series": [{ "type": "line", "values": [1, 2, "a"] }] }""", "series[0].values[2]", "\"a\" is not a number")]
    [DataRow("""{ "series": [{ "type": "line", "values": [[1, 2], [3]] }] }""", "series[0].values[1]", "[3] is not a point ([x, y])")]
    [DataRow("""{ "series": [{ "type": "line", "values": [{ "x": 1, "y": 2 }] }] }""", "series[0].values", "an object needs the \"modelType\"")]
    [DataRow("""{ "series": [{ "type": "line", "modelType": "point", "values": [] }] }""", "series[0].values", "\"point\" is not a \"modelType\"")]
    [DataRow("""{ "series": [{ "type": "line", "modelType": "observablePoint", "values": [{ "x": 1, "z": 2 }] }] }""", "series[0].values[0]", "\"z\" is not one of its names: x, y")]
    [DataRow("""{ "series": [{ "type": "ohlc", "modelType": "financialPointI", "values": [{ "high": 1 }] }] }""", "series[0].values[0]", "it needs \"open\"")]
    [DataRow("""{ "series": [{ "type": "line", "modelType": "dateTimePoint", "values": [{ "dateTime": "1/2/2026", "value": 1 }] }] }""", "series[0].values[0].dateTime", "\"1/2/2026\" is not a date")]
    [DataRow("""{ "series": [{ "type": "line", "modelType": "observablePoint", "mapping": { "y": "index" }, "values": [] }] }""", "series[0].values", "does not need a \"mapping\"")]
    [DataRow("""{ "series": [{ "type": "line", "mapping": { "y": "index" }, "values": [[1, 2]] }] }""", "series[0].values", "does not need a \"mapping\"")]
    [DataRow("""{ "series": [{ "type": "line", "mapping": { "y": "model.a * 2" }, "values": [{ "a": 1 }] }] }""", "series[0].values[0]", "it has no \"a * 2\"")]
    [DataRow("""{ "series": [{ "type": "line", "mapping": { "y": "model.peple" }, "values": [null, { "people": 1 }] }] }""", "series[0].values[1]", "it has no \"peple\", the mapping needs \"model.peple\"")]
    [DataRow("""{ "series": [{ "type": "line", "mapping": { "y": "model.a" }, "values": [{ "a": "many" }] }] }""", "series[0].values[0]", "its \"model.a\" is not a number or a date")]
    [DataRow("""{ "series": [{ "type": "line", "mapping": { "y": "a" }, "values": [{ "a": 1 }] }] }""", "series[0].mapping", "it must be \"index\", \"model\" or a property of the model")]
    [DataRow("""{ "series": [{ "type": "line", "mapping": { "x": "index" }, "values": [{ "a": 1 }] }] }""", "series[0].mapping", "it needs \"y\"")]
    [DataRow("""{ "series": [{ "type": "line", "mapping": { "z": "index" }, "values": [{ "a": 1 }] }] }""", "series[0].mapping", "\"z\" is not one of its names")]
    [DataRow("""{ "series": [{ "type": "pie", "name": "Ana", "values": [1] }] }""", "series[0]", "a pie series (\"Ana\") needs \"chart\": \"pie\", this chart is \"cartesian\"")]
    [DataRow("""{ "chart": "pie", "series": [{ "type": "line", "values": [1] }] }""", "series[0]", "a cartesian series needs \"chart\": \"cartesian\"")]
    [DataRow("""{ "series": [{ "type": "polarLine", "values": [1] }] }""", "series[0]", "a polar series needs")]
    [DataRow("""{ "series": [{ "type": "treemap", "values": [] }] }""", "series[0]", "a treemap series needs")]
    [DataRow("""{ "series": [{ "type": "sankey", "values": [] }] }""", "series[0]", "a sankey series needs")]
    [DataRow("""{ "chart": "sankey", "series": [{ "type": "sankey", "values": [{ "name": "a" }, { "name": "a" }] }] }""", "series[0].values[1]", "there are two nodes \"a\"")]
    [DataRow("""{ "chart": "sankey", "series": [{ "type": "sankey", "values": [{ "name": "a" }], "links": [{ "source": "b", "target": "a", "weight": 1 }] }] }""", "series[0].links[0].source", "there is no node \"b\"")]
    [DataRow("""{ "xAxes": [{ "position": "left" }] }""", "xAxes[0].position", "\"left\" is not start, end")]
    [DataRow("""{ "zoomMode": 1 }""", "zoomMode", "1 is not none, ")]
    [DataRow("""{ "drawMargin": [1, 2, 3] }""", "drawMargin", "[1, 2, 3] is not a number, [horizontal, vertical] or [left, top, right, bottom]")]
    [DataRow("""{ "defaults": { "axis": { "size": 1 } }, "xAxes": [{}] }""", "defaults.axis.size", "there is no property with this name")]
    [DataRow("""{ "resources": { "a": "$b", "b": "$a" }, "tooltipTextPaint": "$a" }""", "", "uses itself")]
    public void AMistakeIsAnError(string json, string path, string message)
    {
        var error = Assert.ThrowsExactly<JsonChartException>(() => JsonChart.Load(json));

        Assert.AreEqual(path, error.Path);
        Assert.Contains(message, error.Message);
    }
}
