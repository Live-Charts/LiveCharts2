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

using LiveChartsCore.Native;

namespace LiveChartsCore.Exports;

/// <summary>
/// What LiveCharts asks to the app, with the functions that it gives to lvc_init. They are always called in the thread of the app,
/// only <see cref="Wake"/> is called from any thread.
/// </summary>
internal static unsafe class Host
{
    private static HostCalls s_calls;
    private static string? s_text;

    /// <summary>Sets the functions of the app.</summary>
    public static void Use(HostCalls calls) => s_calls = calls;

    /// <summary>Something waits in <see cref="AppThread"/>.</summary>
    public static void Wake() => s_calls.Wake();

    /// <summary>The text that a function of the app returns, it gives it before it ends.</summary>
    public static void SetText(string? text) => s_text = text;

    /// <summary>A chart changed, the app must ask for its frame when the screen refreshes.</summary>
    public static void RequestFrame(int chart) => AppThread.Run(() => s_calls.RequestFrame(chart));

    /// <summary>The call that is running failed.</summary>
    public static void SetError(string message)
    {
        fixed (char* m = message) s_calls.SetError(m, message.Length);
    }

    /// <summary>See <see cref="DrawCommands.Drawing.ITextMeasurer.DefaultFamily"/>.</summary>
    public static string GetDefaultFamily()
    {
        s_calls.GetDefaultFamily();
        return TakeText() ?? string.Empty;
    }

    /// <summary>See <see cref="DrawCommands.Drawing.ITextMeasurer.HasFamily"/>.</summary>
    public static bool HasFamily(string family)
    {
        fixed (char* f = family) return s_calls.HasFamily(f, family.Length) != 0;
    }

    /// <summary>The ascent, the descent, the leading and the height of a capital letter, see
    /// <see cref="DrawCommands.Drawing.ITextMeasurer.GetMetrics"/>.</summary>
    public static double[] GetMetrics(string family, int weight, int slant)
    {
        var metrics = new double[4];
        fixed (char* f = family)
        fixed (double* m = metrics) s_calls.GetMetrics(f, family.Length, weight, slant, m);
        return metrics;
    }

    /// <summary>See <see cref="DrawCommands.Drawing.ITextMeasurer.GetAdvances"/>.</summary>
    public static int[] GetAdvances(string family, int weight, int slant, string text)
    {
        // a character has one or two items of the text
        var advances = new int[text.Length];
        int count;
        fixed (char* f = family, t = text)
        fixed (int* a = advances) count = s_calls.GetAdvances(f, family.Length, weight, slant, t, text.Length, a);
        return advances[..Math.Clamp(count, 0, advances.Length)];
    }

    /// <summary>Gets the number of a function of the chart, 0 when there is no function with the name.</summary>
    public static int FindFunction(int chart, string name)
    {
        fixed (char* n = name) return s_calls.FindFunction(chart, n, name.Length);
    }

    /// <summary>Calls a function, see <see cref="FunctionKind"/>.</summary>
    /// <returns>The text or the color, null when it returned nothing.</returns>
    public static string? Call(int function, int kind, double[] numbers, int[] objects)
    {
        s_text = null;
        fixed (double* n = numbers)
        fixed (int* o = objects) s_calls.Call(function, kind, n, numbers.Length, o, objects.Length);
        return TakeText();
    }

    /// <summary>Calls the function of a "mapping" with an item of the values, in JSON.</summary>
    /// <returns>x, y and weight, or x, high, open, close and low, or null for a gap.</returns>
    public static double[]? CallMapping(int function, string model, int index)
    {
        var values = stackalloc double[5];
        int count;
        fixed (char* m = model) count = s_calls.CallMapping(function, m, model.Length, index, values);
        return count is 3 or 5 ? new ReadOnlySpan<double>(values, count).ToArray() : null;
    }

    /// <summary>Calls the function of an animation.</summary>
    public static double CallEasing(int function, double progress) => s_calls.CallEasing(function, progress);

    private static string? TakeText()
    {
        var text = s_text;
        s_text = null;
        return text;
    }
}
