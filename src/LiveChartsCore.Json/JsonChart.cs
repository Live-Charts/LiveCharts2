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
using LiveChartsCore.DrawCommands;
using LiveChartsGeneratedCode;

namespace LiveChartsCore.Json;

/// <summary>
/// A chart that is described in a JSON.
/// </summary>
/// <example>
/// <code>
/// var chart = JsonChart.Load("""{ "series": [{ "type": "column", "values": [2, 5, 4] }] }""");
/// </code>
/// </example>
public sealed class JsonChart
{
    private static readonly JsonDocumentOptions s_options = new()
    {
        AllowTrailingCommas = true,
        CommentHandling = JsonCommentHandling.Skip
    };

    private JsonChart(SourceGenDrawnView view)
    {
        View = view;
    }

    /// <summary>
    /// Gets the chart, it is the same object that C# code would create: a <see cref="CartesianChart"/>, a
    /// <see cref="PieChart"/>, a <see cref="PolarChart"/>, a <see cref="GeoMap"/>, a <see cref="TreemapChart"/> or a
    /// <see cref="SankeyChart"/>.
    /// </summary>
    public SourceGenDrawnView View { get; }

    /// <summary>
    /// Creates the chart of a JSON.
    /// </summary>
    /// <param name="json">The JSON.</param>
    /// <returns>The chart.</returns>
    /// <exception cref="JsonChartException">The JSON does not describe a chart, for example it has an unknown name.</exception>
    public static JsonChart Load(string json)
    {
        JsonDocument document;

        try
        {
            document = JsonDocument.Parse(json, s_options);
        }
        catch (JsonException e)
        {
            throw new JsonChartException(string.Empty, $"It is not a valid JSON. {e.Message}");
        }

        using (document)
            return new(new JsonReader(document.RootElement).ReadChart());
    }
}
