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

using System.Text.Json;
using System.Text.Json.Nodes;

namespace LiveChartsCore.Json;

/// <summary>
/// The "resources" of a chart, pieces of JSON with a name, as the resources of XAML:
/// <code>"resources": { "accent": "#f00" }</code>
/// Then "$accent" is that piece, in any place that takes a value.
/// </summary>
internal static class Resources
{
    // a resource can use other resources, but not itself
    private const int MaxDepth = 32;

    /// <summary>The same JSON, with each "$name" replaced by its resource.</summary>
    public static JsonElement Replace(JsonElement root, JsonReader reader)
    {
        if (!root.TryGetProperty("resources", out var resources)) return root;
        if (resources.ValueKind != JsonValueKind.Object) throw reader.Error("the \"resources\" are an object, { \"name\": value }");

        var result = new JsonObject();

        foreach (var property in root.EnumerateObject())
            if (property.Name != "resources") result[property.Name] = Replace(property.Value, resources, reader, 0);

        // each use of a resource is a copy, so each one creates its own object
        return JsonDocument.Parse(result.ToJsonString()).RootElement;
    }

    private static JsonNode? Replace(JsonElement v, JsonElement resources, JsonReader reader, int depth)
    {
        switch (v.ValueKind)
        {
            case JsonValueKind.Object:
                var o = new JsonObject();
                foreach (var property in v.EnumerateObject()) o[property.Name] = Replace(property.Value, resources, reader, depth);
                return o;

            case JsonValueKind.Array:
                var list = new JsonArray();
                foreach (var item in v.EnumerateArray()) list.Add(Replace(item, resources, reader, depth));
                return list;

            // a text can start with $, "$5", so it is only an error when the property does not take a text
            case JsonValueKind.String when v.GetString() is ['$', .. var name] && resources.TryGetProperty(name, out var resource):
                return depth < MaxDepth
                    ? Replace(resource, resources, reader, depth + 1)
                    : throw reader.Error($"the resource \"{name}\" uses itself");

            case JsonValueKind.Null:
                return null;

            default:
                return JsonValue.Create(v);
        }
    }
}
