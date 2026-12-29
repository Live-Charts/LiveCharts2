using System.Globalization;
using LiveChartsCore;
using LiveChartsCore.Defaults;
using LiveChartsCore.DrawCommands;
using LiveChartsCore.DrawCommands.Drawing.Geometries;
using LiveChartsCore.DrawCommands.Painting;
using LiveChartsCore.Geo;
using LiveChartsCore.Json;
using LiveChartsCore.Kernel;
using LiveChartsCore.Kernel.Sketches;
using LiveChartsCore.Measure;
using LiveChartsCore.Motion;
using LiveChartsGeneratedCode;

namespace JsonTests;

/// <summary>The texts with values, "{value:N2}", and the culture of a chart.</summary>
[TestClass]
public class TextsTests
{
    private static readonly DateTime s_day = new(2026, 3, 5, 18, 30, 0);

    private static readonly Dictionary<string, (Func<SourceGenDrawnView> Create, string Json)> s_all = new()
    {
        ["DefaultTexts"] = (
            () => new CartesianChart
            {
                Culture = CultureInfo.GetCultureInfo("es-ES"),
                Series = [new ColumnSeries<double> { Values = [0.25, 1234.5], DataLabelsPaint = Black() }]
            },
            """{ "culture": "es-ES", "series": [{ "type": "column", "values": [0.25, 1234.5], "dataLabelsPaint": "#000" }] }"""),

        ["DefaultDates"] = (
            () => new CartesianChart
            {
                Culture = CultureInfo.GetCultureInfo("es-ES"),
                Series = [new LineSeries<DateTimePoint> { Values = [new(s_day.Date, 1), new(s_day.Date.AddDays(1), 3)] }],
                XAxes = [new DateTimeAxis(TimeSpan.FromDays(1), x => x.ToString("d", CultureInfo.GetCultureInfo("es-ES")))]
            },
            """
            {
                "culture": "es-ES",
                "series": [{ "type": "line", "modelType": "dateTimePoint", "values": [{ "dateTime": "2026-03-05", "value": 1 }, { "dateTime": "2026-03-06", "value": 3 }] }],
                "xAxes": [{ "type": "dateTimeAxis" }]
            }
            """),

        ["RightToLeft"] = (
            () => new CartesianChart
            {
                Culture = CultureInfo.GetCultureInfo("ar-EG"),
                LegendPosition = LegendPosition.Top,
                Series = [new ColumnSeries<double> { Name = "a", Values = [2, 5] }, new ColumnSeries<double> { Name = "b", Values = [2, 5] }]
            },
            """{ "culture": "ar-EG", "legendPosition": "top", "series": [{ "type": "column", "name": "a", "values": [2, 5] }, { "type": "column", "name": "b", "values": [2, 5] }] }"""),

        ["Texts"] = (
            () => new CartesianChart
            {
                Culture = CultureInfo.GetCultureInfo("es-ES"),
                Series =
                [
                    new ColumnSeries<double>
                    {
                        Name = "Mary", Values = [2000.5, 5000], DataLabelsPaint = Black(),
                        DataLabelsFormatter = x => string.Create(CultureInfo.GetCultureInfo("es-ES"), $"Mary: {x.Coordinate.PrimaryValue:N2} kg"),
                        YToolTipLabelFormatter = x => $"{x.Index}"
                    }
                ],
                YAxes = [new Axis { Labeler = x => string.Create(CultureInfo.GetCultureInfo("es-ES"), $"${x:N0}") }]
            },
            """
            {
                "culture": "es-ES",
                "series": [{
                    "type": "column", "name": "Mary", "values": [2000.5, 5000], "dataLabelsPaint": "#000",
                    "dataLabelsFormatter": "{series}: {value:N2} kg", "yToolTipLabelFormatter": "{index}"
                }],
                "yAxes": [{ "labeler": "${value:N0}" }]
            }
            """),

        ["TimeSpans"] = (
            () => new CartesianChart
            {
                Series = [new LineSeries<TimeSpanPoint> { Values = [new(TimeSpan.FromSeconds(1), 1), new(TimeSpan.FromSeconds(2), 3)] }],
                XAxes = [new TimeSpanAxis(TimeSpan.FromSeconds(1), x => $"{x:ss} s")]
            },
            """
            {
                "series": [{ "type": "line", "modelType": "timeSpanPoint", "values": [{ "timeSpan": 1000, "value": 1 }, { "timeSpan": 2000, "value": 3 }] }],
                "xAxes": [{ "type": "timeSpanAxis", "interval": 1000, "timeFormatter": "{value:ss} s" }]
            }
            """),

        // a null has a point without a series, and the labels that are out of the pie also measure its text
        ["EmptyPoints"] = (
            () => new PieChart
            {
                Series =
                [
                    new PieSeries<double?> { Name = "a", Values = [null, 2], DataLabelsPaint = Black(), DataLabelsPosition = PolarLabelsPosition.Outer, DataLabelsFormatter = x => x.Context.Series is null ? "" : $"{x.Context.Series.Name} 2" },
                    new PieSeries<double?> { Name = "b", Values = [3, null] }
                ]
            },
            """
            {
                "chart": "pie",
                "series": [
                    { "type": "pie", "name": "a", "values": [null, 2], "dataLabelsPaint": "#000", "dataLabelsPosition": "outer", "dataLabelsFormatter": "{series} {value}" },
                    { "type": "pie", "name": "b", "values": [3, null] }
                ]
            }
            """),

        ["Pie"] = (
            () => new PieChart
            {
                Culture = CultureInfo.GetCultureInfo("es-ES"),
                Series = [new PieSeries<double> { Values = [2.5], DataLabelsPaint = Black(), ToolTipLabelFormatter = x => $"{x.StackedValue!.Share:P0}" }, new PieSeries<double> { Values = [7.5] }]
            },
            """
            {
                "chart": "pie", "culture": "es-ES",
                "series": [{ "type": "pie", "values": [2.5], "dataLabelsPaint": "#000", "toolTipLabelFormatter": "{stacked.share:P0}" }, { "type": "pie", "values": [7.5] }]
            }
            """),
    };

    public static IEnumerable<object[]> Names => s_all.Keys.Select(x => new object[] { x });

    [TestMethod]
    [DynamicData(nameof(Names))]
    public void TheTextsAreTheOnesOfCSharp(string name)
    {
        var (create, json) = s_all[name];

        try
        {
            var expected = Frames.Get(create);
            var actual = Frames.Get(() => JsonChart.Load(json).View);

            for (var i = 0; i < expected.Length; i++)
                CollectionAssert.AreEqual(expected[i], actual[i], $"frame {i}");
        }
        finally
        {
            CoreMotionCanvas.DebugElapsedMilliseconds = -1;
        }
    }

    [TestMethod]
    // numbers
    [DataRow("{value}", "null", "1234.5")]
    [DataRow("{value:N2} kg", "null", "1,234.50 kg")]
    [DataRow("{value:N2}", "\"es-ES\"", "1.234,50")]
    [DataRow("{value}", "\"es-ES\"", "1234,5")]
    [DataRow("{value:N2}", """{ "decimal": ",", "group": " " }""", "1 234,50")]
    [DataRow("{value:P0}", """{ "decimal": ",", "group": "." }""", "123.450 %")]
    [DataRow("{value:P1}", """{ "decimal": "," }""", "123,450,0 %")]
    [DataRow("{value:0.0}", """{ "decimal": "," }""", "1234,5")]
    [DataRow("{value:N0}", """{ "groupSizes": [2, 1] }""", "1,2,34")]
    // the text
    [DataRow("{{{value:N0}}}", "null", "{1,234}")]
    [DataRow("nothing", "null", "nothing")]
    [DataRow("", "null", "")]
    public void ANumber(string text, string culture, string expected)
    {
        var chart = Load($$"""{ "culture": {{culture}}, "yAxes": [{ "id": "y", "labeler": "{{text}}" }] }""");

        Assert.AreEqual(expected, chart.Get<Axis>("y").Labeler(1234.5));
    }

    [TestMethod]
    [DataRow("{value:yyyy-MM-dd HH:mm}", "null", "2026-03-05 18:30")]
    [DataRow("{value:d MMMM}", "null", "5 March")]
    [DataRow("{value:dddd d MMM}", "\"es-ES\"", "jueves 5 mar")]
    [DataRow("{value:MMMM yyyy}, {value:d MMMM}", "\"pl\"", "marzec 2026, 5 marca")]
    [DataRow("{value:MMMM}, {value:d MMMM}", """{ "months": ["1", "2", "3", "4", "5", "6", "7", "8", "9", "10", "11", "12"] }""", "3, 5 3")]
    [DataRow("{value:MMM}, {value:d MMM}", """{ "shortMonths": ["1", "2", "3", "4", "5", "6", "7", "8", "9", "10", "11", "12"] }""", "3, 5 3")]
    [DataRow("{value:yyyy MMMM}, {value:d MMMM}", """{ "monthsWithDay": ["1", "2", "3", "4", "5", "6", "7", "8", "9", "10", "11", "12"] }""", "2026 March, 5 3")]
    [DataRow("{value:yyyy MMM}, {value:d MMM}", """{ "shortMonthsWithDay": ["1", "2", "3", "4", "5", "6", "7", "8", "9", "10", "11", "12"] }""", "2026 Mar, 5 3")]
    [DataRow("{value:dddd dd}", """{ "days": ["0", "1", "2", "3", "4", "5", "6"] }""", "4 05")]
    [DataRow("{value:ddd dd}", """{ "shortDays": ["0", "1", "2", "3", "4", "5", "6"] }""", "4 05")]
    public void ADate(string text, string culture, string expected)
    {
        var chart = Load($$"""{ "culture": {{culture}}, "xAxes": [{ "id": "x", "type": "dateTimeAxis", "dateFormatter": "{{text}}" }] }""");

        Assert.AreEqual(expected, chart.Get<DateTimeAxis>("x").Labeler(s_day.Ticks));
    }

    [TestMethod]
    // the values of a point
    [DataRow("column", "", "[10, 1234.5]", "{index} {series} {value:N1} {model}", "1 Mary 1,234.5 1234.5")]
    [DataRow("stackedColumn", "", "[10, 5]", "{stacked.share:P0} {stacked.total} {stacked.start} {stacked.end}", "100 % 5 0 5")]
    [DataRow("column", "", "[10, 5]", "{stacked.share}", "")]
    // an object of the user
    [DataRow("column", "\"mapping\": { \"y\": \"model.people\" },", """[{ "people": 1 }, { "people": 2, "country": { "name": "Mexico" }, "from": "2026-03-05" }]""", "{model.country.name} {model.people:N1} {model.from:MMMM} {model.from}{model.nothing}{model.nothing.name}", "Mexico 2.0 March 2026-03-05")]
    // the types of LiveCharts
    [DataRow("line", "\"modelType\": \"observablePoint\",", "[[1, 2], [3, 4]]", "{model.x} {model.y:N1}", "3 4.0")]
    [DataRow("line", "\"modelType\": \"dateTimePoint\",", """[{ "dateTime": "2026-01-01", "value": 1 }, { "dateTime": "2026-03-05", "value": 2 }]""", "{model.dateTime:MMMM} {model.value}", "March 2")]
    public void AValueOfAPoint(string type, string more, string values, string text, string expected)
    {
        var chart = Load($$"""{ "series": [{ "id": "a", "type": "{{type}}", "name": "Mary", {{more}} "values": {{values}}, "dataLabelsPaint": "#000", "dataLabelsFormatter": "{{text}}" }] }""");

        Assert.AreEqual(expected, GetLabels(chart)[1]);
    }

    /// <summary>A chart has the dates as numbers, a text has them as dates.</summary>
    [TestMethod]
    public void AValueInAnAxisOfDatesIsADate()
    {
        const string text = "\"dataLabelsPaint\": \"#000\", \"dataLabelsFormatter\": ";

        var chart = Load($$"""{ "yAxes": [{ "type": "dateTimeAxis" }], "series": [{ "id": "a", "type": "rangeColumn", "modelType": "rangeValue", "values": [{ "low": "2026-01-01", "high": "2026-03-05" }], {{text}} "{value:MMM} {model.low:MMM} {model.high:MMM}" }] }""");
        Assert.AreEqual("Mar Jan Mar", GetLabels(chart)[0]);

        chart = Load($$"""{ "xAxes": [{ "type": "dateTimeAxis" }], "series": [{ "id": "a", "type": "scatter", "modelType": "weightedPoint", "values": [["2026-03-05", 5, 7]], {{text}} "{value} {model.x:MMM} {model.y} {model.weight}" }] }""");
        Assert.AreEqual("5 Mar 5 7", GetLabels(chart)[0]);

        // the weight is not in an axis
        chart = Load($$"""{ "yAxes": [{ "type": "dateTimeAxis" }], "series": [{ "id": "a", "type": "scatter", "modelType": "weightedPoint", "values": [[1, "2026-03-05", 7]], {{text}} "{value:MMM} {model.x} {model.y:MMM} {model.weight}" }] }""");
        Assert.AreEqual("Mar 1 Mar 7", GetLabels(chart)[0]);

        // the values of a row are in the x axis
        chart = Load($$"""{ "xAxes": [{ "type": "timeSpanAxis" }], "yAxes": [{ "type": "dateTimeAxis" }], "series": [{ "id": "a", "type": "row", "values": [0], {{text}} "{value:c}" }] }""");
        Assert.AreEqual("00:00:00", GetLabels(chart)[0]);

        // the second axis
        chart = Load($$"""{ "yAxes": [{}, { "type": "dateTimeAxis" }], "series": [{ "id": "a", "type": "column", "modelType": "observablePoint", "scalesYAt": 1, "values": [[0, "2026-03-05"]], {{text}} "{value:MMM} {model.y:MMM}" }] }""");
        Assert.AreEqual("Mar Mar", GetLabels(chart)[0]);

        chart = Load($$"""{ "xAxes": [{}, { "type": "dateTimeAxis" }], "series": [{ "id": "a", "type": "line", "modelType": "observablePoint", "scalesXAt": 1, "values": [["2026-03-05", 1]], {{text}} "{model.x:MMM}" }] }""");
        Assert.AreEqual("Mar", GetLabels(chart)[0]);
    }

    /// <summary>The texts of the default tooltip: the title, and the value as its axis writes it.</summary>
    [TestMethod]
    public void TheTextsOfTheTooltip()
    {
        var chart = Load(
            """
            {
                "xAxes": [{ "labels": ["January", "February"] }], "yAxes": [{ "labeler": "${value:N2}" }],
                "series": [{ "id": "a", "type": "column", "values": [1, 2], "dataLabelsPaint": "#000", "dataLabelsFormatter": "{label} {valueLabel}" }]
            }
            """);
        Assert.AreEqual("February $2.00", GetLabels(chart)[1]);

        // the default tooltip has no title
        chart = Load("""{ "series": [{ "id": "a", "type": "column", "values": [1, 2], "dataLabelsPaint": "#000", "dataLabelsFormatter": "<{label}>" }] }""");
        Assert.AreEqual("<>", GetLabels(chart)[1]);
    }

    [TestMethod]
    public void TheTextOfALand()
    {
        var chart = Load("""{ "chart": "map", "culture": "es-ES", "tooltipFormatter": "{series} {value:N1}" }""");
        var text = ((GeoMap)chart.View).TooltipFormatter!(new() { Series = new HeatLandSeries { Name = "World" }, Value = 2 });

        Assert.AreEqual("World 2,0", text);
    }

    [TestMethod]
    public void TheCultureCanChange()
    {
        var chart = Load("""{ "culture": "es-ES", "yAxes": [{ "id": "y", "labeler": "{value:N1}" }] }""");
        var axis = chart.Get<Axis>("y");
        Assert.AreEqual("2,0", axis.Labeler(2));

        _ = chart.Apply("""{ "op": "set", "path": "culture", "value": { "decimal": "_", "rightToLeft": true } }""");
        Assert.AreEqual("2_0", axis.Labeler(2));
        Assert.IsTrue(chart.View.IsRightToLeft);

        _ = chart.Apply("""{ "op": "set", "path": "culture", "value": "he" }""");
        Assert.IsTrue(chart.View.IsRightToLeft);

        _ = chart.Apply("""{ "op": "set", "path": "culture", "value": null }""");
        Assert.AreEqual("2.0", axis.Labeler(2));
        Assert.IsFalse(chart.View.IsRightToLeft);
    }

    /// <summary>The color of a series is at the right of its name.</summary>
    [TestMethod]
    [DataRow("top", 0)] // the legend is in all the frames
    [DataRow("hidden", 3)] // the last one has the tooltip
    public void TheTooltipAndTheLegendStartAtTheRight(string legend, int frame)
    {
        try
        {
            var left = GetFrames("false");
            var right = GetFrames("true");

            for (var i = 0; i < frame; i++) CollectionAssert.AreEqual(left[i], right[i]);
            CollectionAssert.AreNotEqual(left[frame], right[frame]);
        }
        finally
        {
            CoreMotionCanvas.DebugElapsedMilliseconds = -1;
        }

        float[][] GetFrames(string rightToLeft) =>
            Frames.Get(() => Load($$"""{ "culture": { "rightToLeft": {{rightToLeft}} }, "legendPosition": "{{legend}}", "series": [{ "type": "column", "name": "Mary", "values": [2, 5] }] }""").View);
    }

    /// <summary>The culture of a chart is only for its work.</summary>
    [TestMethod]
    public void TheCultureOfTheAppDoesNotChange()
    {
        var current = CultureInfo.CurrentCulture;
        var chart = Load("""{ "culture": "es-ES" }""");
        var used = string.Empty;

        chart.View.InvokeOnUIThread(() => used = CultureInfo.CurrentCulture.Name);
        _ = Assert.ThrowsExactly<InvalidOperationException>(() => chart.View.InvokeOnUIThread(() => throw new InvalidOperationException()));

        Assert.AreEqual("es-ES", used);
        Assert.AreSame(current, CultureInfo.CurrentCulture);
    }

    /// <summary>Without a culture, a candlestick has no currency.</summary>
    [TestMethod]
    [DataRow("null", "1,234.50 - -5.00")]
    [DataRow("""{ "decimal": ",", "group": ".", "groupSizes": [2] }""", "12.34,50 - -5,00")]
    public void TheMoneyOfTheDefaultTexts(string culture, string expected)
    {
        var chart = Load($$"""{ "culture": {{culture}}, "series": [{ "id": "a", "type": "candlesticks", "modelType": "financialPointI", "values": [{ "high": 1234.5, "open": 2, "close": 3, "low": -5 }], "dataLabelsPaint": "#000" }] }""");

        Assert.AreEqual(expected, GetLabels(chart)[0]);
    }

    [TestMethod]
    [DataRow("""{ "yAxes": [{ "labeler": "{value" }] }""", "yAxes[0].labeler", "a \"}\" is missing")]
    [DataRow("""{ "yAxes": [{ "labeler": "{value * 2}" }] }""", "yAxes[0].labeler", "\"{value * 2}\" is not one of its values: value. A calculation is a function")]
    [DataRow("""{ "yAxes": [{ "labeler": "{model.x}" }] }""", "yAxes[0].labeler", "is not one of its values")]
    [DataRow("""{ "yAxes": [{ "labeler": "{value:C2}" }] }""", "yAxes[0].labeler", "does not say which currency")]
    [DataRow("""{ "yAxes": [{ "labeler": "{value:H}" }] }""", "yAxes[0].labeler", "\"H\" is not a format")]
    [DataRow("""{ "xAxes": [{ "type": "dateTimeAxis", "dateFormatter": "{value:N}" }] }""", "xAxes[0].dateFormatter", "\"N\" is not a format")]
    [DataRow("""{ "xAxes": [{ "type": "timeSpanAxis", "timeFormatter": "{value:hh:mm}" }] }""", "xAxes[0].timeFormatter", "\"hh:mm\" is not a format")]
    [DataRow("""{ "series": [{ "type": "line", "dataLabelsFormatter": "{name}" }] }""", "series[0].dataLabelsFormatter", "is not one of its values: value, label, valueLabel, index, series, model")]
    [DataRow("""{ "series": [{ "type": "line", "dataLabelsFormatter": "{value:q}" }] }""", "series[0].dataLabelsFormatter", "\"q\" is not a format")]
    [DataRow("""{ "series": [{ "type": "line", "xToolTipLabelFormatter": "{label}" }] }""", "series[0].xToolTipLabelFormatter", "it is the text that this property writes")]
    [DataRow("""{ "series": [{ "type": "line", "xToolTipLabelFormatter": "{valueLabel}" }] }""", "series[0].xToolTipLabelFormatter", "it is the text that this property writes")]
    [DataRow("""{ "series": [{ "type": "line", "yToolTipLabelFormatter": "{valueLabel}" }] }""", "series[0].yToolTipLabelFormatter", "it is the text that this property writes")]
    [DataRow("""{ "chart": "pie", "series": [{ "type": "pie", "toolTipLabelFormatter": "{valueLabel}" }] }""", "series[0].toolTipLabelFormatter", "it is the text that this property writes")]
    [DataRow("""{ "chart": "map", "tooltipFormatter": "{label}" }""", "tooltipFormatter", "is not one of its values: value, series")]
    [DataRow("""{ "easingFunction": "{value}" }""", "easingFunction", "is not an easing")]
    [DataRow("""{ "culture": "nothing" }""", "culture", "there is no \"nothing\" culture here")]
    [DataRow("""{ "culture": 5 }""", "culture", "5 is not the name of a culture")]
    [DataRow("""{ "culture": { "decimals": "," } }""", "culture", "\"decimals\" is not one of its names: decimal, group")]
    [DataRow("""{ "culture": { "decimal": "" } }""", "culture", "")]
    [DataRow("""{ "culture": { "groupSizes": [30] } }""", "culture", "")]
    [DataRow("""{ "culture": { "months": ["a"] } }""", "culture.months", "is not the 12 months")]
    [DataRow("""{ "culture": { "days": ["a"] } }""", "culture.days", "is not the 7 days")]
    public void AMistakeIsAnError(string json, string path, string message)
    {
        var error = Assert.ThrowsExactly<JsonChartException>(() => JsonChart.Load(json));

        Assert.AreEqual(path, error.Path);
        Assert.Contains(message, error.Message);
    }

    /// <summary>The type of the value of a point is known when it is drawn.</summary>
    [TestMethod]
    public void AFormatOfOtherTypeSaysItsName()
    {
        var chart = Load("""{ "series": [{ "id": "a", "type": "line", "values": [5], "dataLabelsPaint": "#000", "dataLabelsFormatter": "{value:d}" }] }""");

        Assert.Contains("the format \"d\" can not write 5", Assert.ThrowsExactly<FormatException>(() => GetLabels(chart)).Message);
    }

    private static JsonChart Load(string json) => JsonChart.Load(json);

    private static string[] GetLabels(JsonChart chart)
    {
        try
        {
            _ = Frames.Get(() => chart.View);
            var core = ((IChartView)chart.View).CoreChart;

            return [.. chart.Get<ISeries>("a").Fetch(core).Select(x => ((LabelGeometry)x.Context.Label!).Text)];
        }
        finally
        {
            CoreMotionCanvas.DebugElapsedMilliseconds = -1;
        }
    }

    private static SolidColorPaint Black() => new(new(0, 0, 0));
}
