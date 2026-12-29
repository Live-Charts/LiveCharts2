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
using LiveChartsCore.Drawing;
using LiveChartsCore.DrawCommands;
using LiveChartsCore.Kernel;
using LiveChartsCore.Kernel.Sketches;
using LiveChartsGeneratedCode;

namespace LiveChartsCore.Json;

/// <summary>
/// A chart that is described in a JSON.
/// </summary>
/// <example>
/// <code>
/// var chart = JsonChart.Load("""{ "series": [{ "type": "column", "values": [2, 5, 4] }] }""");
/// chart.Apply("""{ "op": "add", "path": "series[0].values", "value": 3 }""");
/// </code>
/// </example>
public sealed class JsonChart
{
    private static readonly JsonDocumentOptions s_options = new()
    {
        AllowTrailingCommas = true,
        CommentHandling = JsonCommentHandling.Skip
    };

    private readonly JsonReader _reader;

    private JsonChart(JsonReader reader)
    {
        _reader = reader;
        View = reader.ReadChart();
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
    /// <param name="functions">
    /// The functions that the JSON names, each one is the delegate that the property takes in C#: for "labeler": "@money",
    /// <c>["money"] = (double value) => $"${value:N0}"</c>.
    /// </param>
    /// <returns>The chart.</returns>
    /// <exception cref="JsonChartException">The JSON does not describe a chart, for example it has an unknown name.</exception>
    public static JsonChart Load(string json, IReadOnlyDictionary<string, Delegate>? functions = null)
    {
        return Load(json, (_, name, _) => functions?.GetValueOrDefault(name));
    }

    /// <summary>Creates the chart of a JSON, a language that is not C# creates the delegate of the type that is needed.</summary>
    internal static JsonChart Load(string json, Func<JsonReader, string, Type, Delegate?> findFunction)
    {
        using var document = Parse(json);
        return new(new JsonReader(document.RootElement, findFunction));
    }

    /// <summary>
    /// Gets the object that has an "id" in the JSON, it is the same object that C# code would create:
    /// <code>chart.Get&lt;Axis&gt;("x").MinLimit = 5;</code>
    /// </summary>
    /// <typeparam name="T">The type of the object, or one of its interfaces.</typeparam>
    /// <param name="id">The id.</param>
    /// <returns>The object.</returns>
    /// <exception cref="JsonChartException">There is no object with that id, or it is not of that type.</exception>
    public T Get<T>(string id)
        where T : class
    {
        lock (Sync)
        {
            var target = _reader.Find(id) ?? throw new JsonChartException(string.Empty, $"there is no object with the id \"{id}\"");

            return target as T ??
                throw new JsonChartException(string.Empty, $"\"{id}\" is not a {typeof(T).Name}, it is a {target.GetType().Name}");
        }
    }

    /// <summary>
    /// Changes the chart, or reads one of its values, with an operation in JSON, for the languages that do not have the objects
    /// of C#. It can be a list of operations. It can be called from any thread.
    /// </summary>
    /// <example>
    /// <code>
    /// chart.Apply("""{ "op": "set", "target": "x", "path": "minLimit", "value": 5 }""");
    /// chart.Apply("""{ "op": "add", "target": "mary", "path": "values", "value": 8 }""");
    /// var json = chart.Apply("""{ "op": "get", "target": "mary", "path": "values" }""");
    /// </code>
    /// </example>
    /// <param name="operations">The operation, or the operations, an operation with an error does nothing.</param>
    /// <returns>The value of the last "get", in JSON, null when there is none.</returns>
    /// <exception cref="JsonChartException">An operation is not valid, for example it has an unknown name.</exception>
    public string? Apply(string operations) => Apply(operations, View);

    /// <summary>The same, for an object of the chart: a "path" starts in it.</summary>
    internal string? Apply(string operations, object target)
    {
        using var document = Parse(operations);
        return Change(target, () => _reader.Apply(document.RootElement, target));
    }

    /// <summary>Sets a property of an object, the value is in JSON.</summary>
    internal void Set(object target, string name, string value)
    {
        using var document = Parse(value);
        _ = Change(target, () =>
        {
            _reader.Apply(target, name, document.RootElement);
            return true;
        });
    }

    private T Change<T>(object target, Func<T> change)
    {
        lock (Sync)
        {
            try
            {
                return change();
            }
            finally
            {
                if (_reader.TakeChanges()) Update(target);
            }
        }
    }

    /// <summary>Uses the reader of the chart while the chart can not change.</summary>
    internal T Read<T>(Func<JsonReader, T> read)
    {
        lock (Sync) return read(_reader);
    }

    // most of the objects tell the chart that they changed, but not all of them, a label for example; many updates together
    // are only one. The shape of a point is only drawn again, a measure would call the function that is changing it.
    private void Update(object target)
    {
        if (target is Animatable and not IChartElement) View.CoreCanvas.Invalidate();
        else ((IChartView)View).CoreChart.Update();
    }

    // the chart draws with this lock
    private object Sync => ((IChartView)View).SyncContext;

    private static JsonDocument Parse(string json)
    {
        try
        {
            return JsonDocument.Parse(json, s_options);
        }
        catch (JsonException e)
        {
            throw new JsonChartException(string.Empty, $"It is not a valid JSON. {e.Message}");
        }
    }
}
