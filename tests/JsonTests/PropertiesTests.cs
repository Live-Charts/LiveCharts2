using System.Reflection;
using System.Text.Json;
using LiveChartsCore.Defaults;
using LiveChartsCore.DrawCommands;
using LiveChartsCore.DrawCommands.Drawing;
using LiveChartsCore.DrawCommands.Painting;
using LiveChartsCore.Geo;
using LiveChartsCore.Json;
using LiveChartsCore.Kernel.Sketches;
using LiveChartsCore.Measure;

namespace JsonTests;

[TestClass]
public class PropertiesTests
{
    private static readonly JsonElement s_json = JsonDocument.Parse("{}").RootElement;

    public static IEnumerable<object[]> Types => typeof(JsonTypes)
        .GetCustomAttributes<JsonTypeAttribute>()
        .Select(x => new object[] { x.Type });

    /// <summary>The generator finds all the properties, also the ones that other generator writes.</summary>
    [TestMethod]
    [DynamicData(nameof(Types))]
    public void AllThePropertiesAreInTheJson(Type type)
    {
        var target = Create(type);
        var set = JsonTypes.Find(target)!.Set;
        var missing = new List<string>();

        foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (property.SetMethod is not { IsPublic: true } || property.GetIndexParameters().Length > 0) continue;
            if (property.GetCustomAttribute<ObsoleteAttribute>() is not null) continue;

            try
            {
                // the names of System.Text.Json; {} is not a value for most of them, that is an error, but they are found
                var name = JsonNamingPolicy.CamelCase.ConvertName(property.Name);
                if (!set(target, name, s_json, new JsonReader(s_json))) missing.Add(name);
            }
            catch (JsonChartException) { }
        }

        Assert.IsEmpty(missing, string.Join(", ", missing));
    }

    [TestMethod]
    public void AValueCanHaveManyNames()
    {
        var chart = (CartesianChart)JsonChart.Load("""{ "zoomMode": "x|noFit" }""").View;

        Assert.AreEqual(ZoomAndPanMode.X | ZoomAndPanMode.NoFit, chart.ZoomMode);
    }

    [TestMethod]
    public void ThePointerDoesNotFindAnAngularGauge()
    {
        var chart = (PieChart)JsonChart.Load("""{ "chart": "pie", "series": [{ "type": "angularGauge", "gaugeValue": 5 }] }""").View;
        var series = (IPieSeries)chart.Series.Single();

        Assert.IsFalse(series.IsHoverable);
        Assert.AreEqual(0, series.HoverPushout);
    }

    [TestMethod]
    public void AShapeCanChange()
    {
        var shape = new ShapeGeometry { Width = 10, Height = 10, Fill = new SolidColorPaint(new(0, 0, 0)) };

        float[] Draw(string path)
        {
            shape.SVGPath = path;
            var writer = new CommandsWriter();
            writer.Begin(10, 10);
            shape.Draw(new CommandsDrawingContext(writer, new(255, 255, 255)));
            return writer.Frame.ToArray();
        }

        var circle = Draw(ShapeGeometry.GetPath("circle"));

        CollectionAssert.AreNotEqual(circle, Draw("M0 0H10V10Z"));
        CollectionAssert.AreEqual(circle, Draw(ShapeGeometry.GetPath("circle")));
    }

    [TestMethod]
    public void TheModelOfAPointIsTheObjectOfTheUser()
    {
        var chart = JsonChart.Load(
            """
            {
                "series": [{
                    "type": "column", "mapping": { "y": "model.people" },
                    "values": [{ "city": "Tokyo", "people": 37, "big": true, "tags": ["a", 1], "place": { "lat": 35 }, "none": null }]
                }]
            }
            """);

        var series = ((CartesianChart)chart.View).Series.Single();
        var model = series.Values!.Cast<SpecModel>().Single();

        Assert.AreEqual("Tokyo", model["city"]);
        Assert.AreEqual(37, (double)model["people"]!);
        Assert.IsTrue((bool)model["big"]!);
        CollectionAssert.AreEqual(new object[] { "a", 1d }, (object[])model["tags"]!);
        Assert.AreEqual(35d, ((SpecModel)model["place"]!)["lat"]);
        Assert.IsNull(model["none"]);

        Assert.AreEqual(37, model.Coordinate.PrimaryValue);
    }

    private static object Create(Type type) =>
        type == typeof(DateTimeAxis) ? new DateTimeAxis(TimeSpan.FromDays(1), x => "")
        : type == typeof(TimeSpanAxis) ? new TimeSpanAxis(TimeSpan.FromDays(1), x => "")
        : type == typeof(LogarithmicAxis) ? new LogarithmicAxis(10)
        : type == typeof(LinearGradientPaint) ? new LinearGradientPaint([])
        : type == typeof(RadialGradientPaint) ? new RadialGradientPaint([])
        : type == typeof(JsonVisual) ? new JsonVisual(new LiveChartsCore.DrawCommands.Drawing.Geometries.CircleGeometry())
        : type == typeof(GeoVisualElement) ? new GeoVisualElement(new JsonVisual(new LiveChartsCore.DrawCommands.Drawing.Geometries.CircleGeometry()))
        : type == typeof(JsonTooltip) ? new JsonTooltip(new JsonReader(s_json), s_json, [])
        : type == typeof(JsonLegend) ? new JsonLegend(new JsonReader(s_json), s_json, [])
        : type == typeof(ErrorPoint) ? new ErrorPoint(0, 0, 0, 0)
        : type == typeof(ErrorDateTimePoint) ? new ErrorDateTimePoint(default, 0, 0, 0)
        : Activator.CreateInstance(type)!;
}
