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
using LiveChartsCore.Kernel;
using LiveChartsCore.Painting;

namespace LiveChartsCore.Json;

/// <summary>What the texts and the colors of an element can use.</summary>
internal enum ElementSource
{
    /// <summary>Nothing, the texts are only texts.</summary>
    None,

    /// <summary>A point: an item of a tooltip, or a data label.</summary>
    Point,

    /// <summary>All the points of a tooltip, a text takes the values of the first one, as the default title.</summary>
    Points,

    /// <summary>A series in a legend.</summary>
    Series
}

/// <summary>
/// The place where the elements of a tooltip, a legend or a data label are created. They are created each time they are shown,
/// and once when the JSON is read, without a chart, only to find the errors.
/// </summary>
internal sealed class ElementScope(ElementSource source, Chart? chart = null)
{
    public ElementSource Source { get; } = source;

    public Chart? Chart { get; } = chart;

    /// <summary>True when nothing is shown, the names and the functions are checked but not used.</summary>
    public bool IsCheck => Chart is null;

    /// <summary>The object that has the values of the texts, a <see cref="ChartPoint"/> or a <see cref="LegendItem"/>.</summary>
    public object? Values { get; init; }

    public IReadOnlyList<ChartPoint> Points { get; init; } = [];

    public ISeries? Series { get; init; }

    /// <summary>The paint of a text that has none.</summary>
    public Paint? TextPaint { get; init; }

    /// <summary>The "itemTemplate", and the place of each item, null when there is no template.</summary>
    public (JsonElement Json, (string? Name, int Index)[] Path, IReadOnlyList<ElementScope> Items)? Template { get; set; }

    public bool AreItemsUsed { get; set; }
}

/// <summary>A series in a legend.</summary>
internal sealed record LegendItem(ISeries Series, int Index);
