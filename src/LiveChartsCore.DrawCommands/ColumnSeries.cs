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

using LiveChartsCore.Drawing;
using LiveChartsCore.DrawCommands.Drawing.Geometries;

namespace LiveChartsCore.DrawCommands;

/// <summary>
/// Defines a column series.
/// </summary>
public class ColumnSeries<TModel>
    : ColumnSeries<TModel, RoundedRectangleGeometry>
{
    /// <summary>Initializes a new instance of the series.</summary>
    public ColumnSeries() : base() { }

    /// <summary>Initializes a new instance of the series with the given values.</summary>
    /// <param name="values">The values.</param>
    public ColumnSeries(IReadOnlyCollection<TModel>? values) : base(values) { }

    /// <summary>Initializes a new instance of the series with the given values.</summary>
    /// <param name="values">The values.</param>
    public ColumnSeries(params TModel[] values) : base(values) { }
}

/// <summary>
/// Defines a column series.
/// </summary>
public class ColumnSeries<TModel, TVisual>
    : ColumnSeries<TModel, TVisual, LabelGeometry>
        where TVisual : BoundedDrawnGeometry, new()
{
    /// <summary>Initializes a new instance of the series.</summary>
    public ColumnSeries() : base() { }

    /// <summary>Initializes a new instance of the series with the given values.</summary>
    /// <param name="values">The values.</param>
    public ColumnSeries(IReadOnlyCollection<TModel>? values) : base(values) { }

    /// <summary>Initializes a new instance of the series with the given values.</summary>
    /// <param name="values">The values.</param>
    public ColumnSeries(params TModel[] values) : base(values) { }
}

/// <summary>
/// Defines a column series.
/// </summary>
public class ColumnSeries<TModel, TVisual, TLabel>
    : CoreColumnSeries<TModel, TVisual, TLabel, LineGeometry>
        where TVisual : BoundedDrawnGeometry, new()
        where TLabel : BaseLabelGeometry, new()
{
    /// <summary>Initializes a new instance of the series.</summary>
    public ColumnSeries() : base(null) { }

    /// <summary>Initializes a new instance of the series with the given values.</summary>
    /// <param name="values">The values.</param>
    public ColumnSeries(IReadOnlyCollection<TModel>? values) : base(values) { }

    /// <summary>Initializes a new instance of the series with the given values.</summary>
    /// <param name="values">The values.</param>
    public ColumnSeries(params TModel[] values) : base(values) { }
}
