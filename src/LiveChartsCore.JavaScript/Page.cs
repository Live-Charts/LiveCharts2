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

using System.Runtime.InteropServices.JavaScript;

namespace LiveChartsCore.JavaScript;

/// <summary>
/// What LiveCharts asks to the page, the functions of the "livecharts" module that the page gives when it opens the .wasm.
/// </summary>
internal static partial class Page
{
    /// <summary>A chart changed, the page must ask for its frame when the screen refreshes.</summary>
    [JSImport("requestFrame", "livecharts")]
    public static partial void RequestFrame(int chart);

    /// <summary>The call that is running failed, an exception of C# can not carry its message to JavaScript.</summary>
    [JSImport("setError", "livecharts")]
    public static partial void SetError(string message);

    /// <summary>See <see cref="DrawCommands.Drawing.ITextMeasurer.DefaultFamily"/>.</summary>
    [JSImport("getDefaultFamily", "livecharts")]
    public static partial string GetDefaultFamily();

    /// <summary>See <see cref="DrawCommands.Drawing.ITextMeasurer.HasFamily"/>.</summary>
    [JSImport("hasFamily", "livecharts")]
    public static partial bool HasFamily(string family);

    /// <summary>The ascent, the descent, the leading and the height of a capital letter, see
    /// <see cref="DrawCommands.Drawing.ITextMeasurer.GetMetrics"/>.</summary>
    [JSImport("getMetrics", "livecharts")]
    public static partial double[] GetMetrics(string family, int weight, int slant);

    /// <summary>See <see cref="DrawCommands.Drawing.ITextMeasurer.GetAdvances"/>.</summary>
    [JSImport("getAdvances", "livecharts")]
    public static partial int[] GetAdvances(string family, int weight, int slant, string text);

    /// <summary>Gets the number of a function of the chart, 0 when there is no function with the name.</summary>
    [JSImport("findFunction", "livecharts")]
    public static partial int FindFunction(int chart, string name);

    /// <summary>Calls a function, see <see cref="FunctionKind"/>.</summary>
    /// <returns>The text or the color, null when it returned nothing.</returns>
    [JSImport("call", "livecharts")]
    public static partial string? Call(int function, int kind, double[] numbers, int[] objects);

    /// <summary>Calls the function of a "mapping" with an item of the values, in JSON.</summary>
    /// <returns>x, y and weight, or x, high, open, close and low, or null for a gap.</returns>
    [JSImport("callMapping", "livecharts")]
    public static partial double[]? CallMapping(int function, string model, int index);

    /// <summary>Calls the function of an animation.</summary>
    [JSImport("callEasing", "livecharts")]
    public static partial double CallEasing(int function, double progress);
}
