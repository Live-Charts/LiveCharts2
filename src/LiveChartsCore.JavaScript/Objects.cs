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

using System.Runtime.CompilerServices;
using LiveChartsCore.Kernel;

namespace LiveChartsCore.JavaScript;

/// <summary>
/// The objects of C# that JavaScript knows, each one has a number there. JavaScript does not say when it does not need an object
/// anymore, so this never keeps one alive: an object lives while it is in its chart.
/// </summary>
internal static class Objects
{
    private static readonly Dictionary<int, WeakReference<object>> s_objects = [];
    private static readonly ConditionalWeakTable<object, Id> s_ids = [];
    private static int s_last;
    private static int s_nextClean = 1000;

    /// <summary>Gets the number of an object, always the same one. 0 when there is no object.</summary>
    public static int GetId(object? target)
    {
        if (target is null) return 0;

        // a function receives a copy of the point, this is the one that stays in the chart
        if (target is ChartPoint point && point.Context.Entity?.MetaData?.ChartPoints is { } points &&
            points.TryGetValue(point.Context.Chart, out var original) && ReferenceEquals(original.Context.Series, point.Context.Series))
            target = original;

        if (s_ids.TryGetValue(target, out var id)) return id.Value;

        Clean();
        s_ids.Add(target, id = new(++s_last));
        s_objects.Add(id.Value, new(target));
        return id.Value;
    }

    /// <summary>Gets the numbers of many objects.</summary>
    public static int[] GetIds(IEnumerable<object>? targets)
    {
        var ids = new List<int>();
        foreach (var target in targets ?? []) ids.Add(GetId(target));
        return [.. ids];
    }

    /// <summary>Gets an object by its number.</summary>
    public static object Get(int id) =>
        s_objects.TryGetValue(id, out var reference) && reference.TryGetTarget(out var target)
            ? target
            : throw new InvalidOperationException("this object is not in the chart anymore");

    private static void Clean()
    {
        if (s_objects.Count < s_nextClean) return;

        foreach (var item in s_objects)
            if (!item.Value.TryGetTarget(out _)) _ = s_objects.Remove(item.Key);

        s_nextClean = Math.Max(1000, s_objects.Count * 2);
    }

    private sealed class Id(int value)
    {
        public int Value { get; } = value;
    }
}
