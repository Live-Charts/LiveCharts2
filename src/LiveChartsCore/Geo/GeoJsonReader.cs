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

using System.Collections.Generic;
using System.Text.Json;

namespace LiveChartsCore.Geo;

/// <summary>
/// Reads a <see cref="GeoJsonFile"/> from GeoJson text with <see cref="JsonDocument"/>, the same model the
/// serializer gave with camel case names: names match exactly, unknown names are ignored, the last of a repeated
/// name wins, a JSON null gives null and a value of the wrong kind throws a <see cref="JsonException"/>.
/// </summary>
internal static class GeoJsonReader
{
    /// <summary>
    /// Reads the file, null when the text is the JSON null.
    /// </summary>
    /// <param name="json">The GeoJson text.</param>
    /// <returns>The file.</returns>
    public static GeoJsonFile? Read(string json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        return root.ValueKind == JsonValueKind.Null ? null : ReadFile(root);
    }

    private static GeoJsonFile ReadFile(JsonElement element)
    {
        var file = new GeoJsonFile();

        foreach (var property in Object(element).EnumerateObject())
        {
            switch (property.Name)
            {
                case "type": file.Type = String(property.Value); break;
                case "features": file.Features = ReadFeatures(property.Value); break;
                default: break;
            }
        }

        return file;
    }

    private static GeoJsonFeature[]? ReadFeatures(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Null) return null;
        if (element.ValueKind != JsonValueKind.Array) throw Unexpected(element);

        var features = new GeoJsonFeature[element.GetArrayLength()];
        var i = 0;

        foreach (var item in element.EnumerateArray())
            features[i++] = item.ValueKind == JsonValueKind.Null ? null! : ReadFeature(item);

        return features;
    }

    private static GeoJsonFeature ReadFeature(JsonElement element)
    {
        var feature = new GeoJsonFeature();

        foreach (var property in Object(element).EnumerateObject())
        {
            switch (property.Name)
            {
                case "type": feature.Type = String(property.Value); break;
                case "properties": feature.Properties = ReadProperties(property.Value); break;
                case "geometry": feature.Geometry = ReadGeometry(property.Value); break;
                default: break;
            }
        }

        return feature;
    }

    private static Dictionary<string, JsonElement>? ReadProperties(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Null) return null;

        var properties = new Dictionary<string, JsonElement>();
        foreach (var property in Object(element).EnumerateObject())
            properties[property.Name] = property.Value.Clone();

        return properties;
    }

    private static MultiPoligonGeometry? ReadGeometry(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Null) return null;

        var geometry = new MultiPoligonGeometry();

        foreach (var property in Object(element).EnumerateObject())
        {
            switch (property.Name)
            {
                case "type": geometry.Type = String(property.Value); break;
                case "coordinates":
                    geometry.Coordinates = property.Value.ValueKind == JsonValueKind.Null
                        ? null
                        : property.Value.Clone();
                    break;
                default: break;
            }
        }

        return geometry;
    }

    private static JsonElement Object(JsonElement element) =>
        element.ValueKind == JsonValueKind.Object ? element : throw Unexpected(element);

    private static string? String(JsonElement element) =>
        element.ValueKind switch
        {
            JsonValueKind.String => element.GetString(),
            JsonValueKind.Null => null,
            _ => throw Unexpected(element)
        };

    private static JsonException Unexpected(JsonElement element) =>
        new($"Unexpected GeoJson value of kind {element.ValueKind}.");
}
