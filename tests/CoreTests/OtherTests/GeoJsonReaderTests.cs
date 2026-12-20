using System.IO;
using System.Reflection;
using System.Text.Json;
using LiveChartsCore.Geo;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CoreTests.OtherTests;

// The GeoJson reader must build the same GeoJsonFile the serializer built before it (camel case names, exact match):
// each case is read by both and compared through the serializer's own output.
[TestClass]
public class GeoJsonReaderTests
{
    private static readonly JsonSerializerOptions s_serializer = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    private const string EdgeCases = """
        {
          "type": "FeatureCollection",
          "bbox": [0, 0, 10, 10],
          "features": [
            {
              "type": "Feature",
              "id": 7,
              "properties": {
                "name": "Nested",
                "shortName": "nst",
                "rank": 1.5e2,
                "tags": ["a", "b"],
                "meta": { "source": "test", "level": [1, 2, { "deep": null }] },
                "empty": null,
                "flag": true
              },
              "geometry": {
                "type": "MultiPolygon",
                "coordinates": [[[[0.1, 0.2], [1e-7, -3.25], [179.999999, -89.5], [0.1, 0.2]]]]
              }
            },
            {
              "type": "Feature",
              "properties": null,
              "geometry": { "type": "Polygon", "coordinates": [[[0, 0], [1, 0], [1, 1], [0, 0]]] }
            },
            { "type": "Feature", "properties": { "name": "No geometry" }, "geometry": null },
            { "type": "Feature", "properties": {}, "geometry": { "type": "Polygon", "coordinates": null } },
            null,
            { "Type": "ignored, names are case sensitive", "type": "Feature", "Properties": { "name": "ignored" } },
            { "type": "first", "type": "Feature", "properties": { "name": "first", "name": "last" } }
          ]
        }
        """;

    [TestMethod]
    public void Read_EdgeCases_MatchesTheSerializer() =>
        AssertSameAsSerializer(EdgeCases);

    [TestMethod]
    public void Read_WorldMap_MatchesTheSerializer()
    {
        var assembly = typeof(Maps).GetTypeInfo().Assembly;
        using var stream = assembly.GetManifestResourceStream("LiveChartsCore.Geo.world.geojson");
        using var reader = new StreamReader(stream!);

        AssertSameAsSerializer(reader.ReadToEnd());
    }

    [TestMethod]
    public void Read_JsonNull_IsNull()
    {
        Assert.IsNull(JsonSerializer.Deserialize<GeoJsonFile>("null", s_serializer));
        Assert.IsNull(GeoJsonReader.Read("null"));
    }

    [TestMethod]
    [DataRow("""{ "features": 5 }""")]
    [DataRow("""{ "type": 1 }""")]
    [DataRow("""{ "features": [ 1 ] }""")]
    [DataRow("""{ "features": [ { "properties": [] } ] }""")]
    [DataRow("""{ "features": [ { "geometry": { "type": false } } ] }""")]
    [DataRow("""[]""")]
    public void Read_ValueOfTheWrongKind_ThrowsLikeTheSerializer(string json)
    {
        _ = Assert.ThrowsExactly<JsonException>(() => JsonSerializer.Deserialize<GeoJsonFile>(json, s_serializer));
        _ = Assert.Throws<JsonException>(() => GeoJsonReader.Read(json));
    }

    private static void AssertSameAsSerializer(string json)
    {
        var expected = JsonSerializer.Deserialize<GeoJsonFile>(json, s_serializer);
        var actual = GeoJsonReader.Read(json);

        Assert.AreEqual(
            JsonSerializer.Serialize(expected, s_serializer),
            JsonSerializer.Serialize(actual, s_serializer));
    }
}
