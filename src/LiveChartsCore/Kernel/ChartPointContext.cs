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

using LiveChartsCore.Defaults;
using LiveChartsCore.Drawing;
using LiveChartsCore.Drawing.Segments;
using LiveChartsCore.Kernel.Drawing;
using LiveChartsCore.Kernel.Sketches;

namespace LiveChartsCore.Kernel;

/// <summary>
/// Defines the environment of a point in a chart.
/// </summary>
public class ChartPointContext
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ChartPointContext"/> class.
    /// </summary>
    /// <param name="chart">The chart.</param>
    /// <param name="series">The series.</param>
    /// <param name="entity">The entity.</param>
    public ChartPointContext(IChartView chart, ISeries series, IChartEntity entity)
    {
        Chart = chart;
        Series = series;
        Entity = entity;
    }

    internal ChartPointContext()
    {
        // dummy empty constructor..
        // This is used only when the IChartEntity was null
        Chart = null!;
        Series = null!;
        Entity = new MappedChartEntity();
    }

    // Used by GeoMapChart to emit ChartPoints for land hits: the map has no
    // ISeries (IGeoSeries doesn't extend ISeries — a land can belong to zero
    // or many heat series), but consumers still expect Chart + DataSource +
    // HoverArea on the point. Series stays null! and is documented as such
    // on the IChartView.DataPointerDown event for map charts.
    internal ChartPointContext(IChartView chart, object dataSource, HoverArea? hoverArea)
    {
        Chart = chart;
        Series = null!;
        Entity = new MappedChartEntity();
        DataSource = dataSource;
        HoverArea = hoverArea;
    }

    /// <summary>
    /// Gets the chart.
    /// </summary>
    /// <value>
    /// The chart.
    /// </value>
    public IChartView Chart { get; }

    /// <summary>
    /// Gets the series.
    /// </summary>
    /// <value>
    /// The series.
    /// </value>
    public ISeries Series { get; }

    /// <summary>
    /// Gets the <see cref="IChartEntity"/>.
    /// </summary>
    public IChartEntity Entity { get; }

    /// <summary>
    /// Gets the DataSource.
    /// </summary>
    public object? DataSource
    {
        // a value type item (a double in a double[]...) is kept unboxed and boxed when it is read: the data factory
        // sets it on every fetch, boxing it there allocated once per point per fetch.
        get
        {
            var value = _value; // read once, another thread may clear it
            return value is not null ? value.Get() : _dataSource;
        }
        internal set
        {
            _dataSource = value;
            _value = null;
        }
    }

    private object? _dataSource;
    private ValueSource? _value;

    /// <summary>Sets an item of a value type as the data source without boxing it.</summary>
    internal void SetValue<T>(T item)
    {
        if (_value is ValueSource<T> typed)
        {
            typed.Value = item;
            return;
        }

        // the holder is set before the old reference is cleared: a reader never sees both empty
        _value = new ValueSource<T> { Value = item };
        _dataSource = null;
    }

    private abstract class ValueSource
    {
        public abstract object? Get();
    }

    private sealed class ValueSource<T> : ValueSource
    {
        public T Value = default!;

        public override object? Get() => Value;
    }

    /// <summary>
    /// Gets the visual.
    /// </summary>
    /// <value>
    /// The visual.
    /// </value>
    public IDrawnElement? Visual { get; internal set; }

    /// <summary>
    /// Gets the additional visuals, some series might have more than one visual, here you can find the rest of them.
    /// </summary>
    public object? AdditionalVisuals { get; internal set; }

    /// <summary>
    /// Gets the segment of the line that ends at this point, in the series that draw a line through their
    /// points (line, step line and polar line series); <c>null</c> in any other series. Use its
    /// <see cref="Segment.Stroke"/> to draw the line between the previous point and this one with
    /// another paint.
    /// </summary>
    public Segment? Segment => AdditionalVisuals switch
    {
        CubicSegmentVisualPoint cubic => cubic.Segment,
        SegmentVisualPoint step => step.Segment,
        _ => null
    };

    /// <summary>
    /// Gets the label.
    /// </summary>
    /// <value>
    /// The label.
    /// </value>
    public IDrawnElement? Label { get; internal set; }

    /// <summary>
    /// Gets or sets the area that triggers the ToolTip.
    /// </summary>
    public HoverArea? HoverArea { get; set; }
}
