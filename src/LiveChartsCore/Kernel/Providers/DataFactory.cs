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

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using LiveChartsCore.Defaults;
using LiveChartsCore.Drawing;
using LiveChartsCore.Kernel.Sketches;
using LiveChartsCore.Measure;

namespace LiveChartsCore.Kernel.Providers;

/// <summary>
/// Defines the default data factory.
/// </summary>
public class DataFactory<TModel>
{
    private readonly Dictionary<object, Dictionary<int, MappedChartEntity>> _chartIndexEntityMap = [];
    private ISeries? _series;

    // A measure fetches a series' points twice: in the bounds pass (GetCartesianBounds) and again in the series'
    // Invalidate. Both run while the chart's lock is held, so the values cannot change in between: the bounds pass
    // records the points it fetched, and the next fetch of the same measure, view and values reads them instead of
    // mapping every value again. A record belongs to one bounds pass and one reader at a time, so two charts that
    // measure the same series on different threads never share one.
    private FetchRecord? _record;
    private FetchRecord? _spareRecord;
    [ThreadStatic] private static FetchRecord? t_recordInto;

    /// <summary>
    /// Gets or sets the previous known bounds.
    /// </summary>
    protected DimensionalBounds PreviousKnownBounds { get; set; } = new DimensionalBounds(true);

    internal Func<Chart, IEnumerable, IEnumerable>? ValuesTransform { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="DataFactory{TModel}"/> class.
    /// </summary>
    public DataFactory()
    {
        var bounds = new DimensionalBounds(true);
        PreviousKnownBounds = bounds;
    }

    /// <summary>
    /// Fetches the points for the specified series.
    /// </summary>
    /// <param name="series">The series.</param>
    /// <param name="chart">The chart.</param>
    /// <returns></returns>
    public virtual IEnumerable<ChartPoint> Fetch(ISeries series, Chart chart)
    {
        var record = Interlocked.Exchange(ref _record, null);
        if (record is not null)
        {
            if (record.IsFor(series, chart)) return Replay(record);
            Recycle(record);
        }

        // the bounds pass of this thread asked to record this fetch
        var recordInto = t_recordInto;
        if (recordInto is not null && recordInto.Owner == this) t_recordInto = null;
        else recordInto = null;

        return FetchCore(series, chart, recordInto);
    }

    private IEnumerable<ChartPoint> FetchCore(ISeries series, Chart chart, FetchRecord? recordInto)
    {
        if (series.Values is null) yield break;
        _series = series;

        foreach (var value in GetEntities(series, chart))
        {
            var point = value is null
                ? ChartPoint.Empty
                : value.MetaData?.ChartPoints?.GetPointForView(chart.View) ?? ChartPoint.Empty;

            recordInto?.Points.Add(point);
            yield return point;
        }

        if (recordInto is not null) recordInto.IsComplete = true;
    }

    private IEnumerable<ChartPoint> Replay(FetchRecord record)
    {
        try
        {
            foreach (var point in record.Points) yield return point;
        }
        finally
        {
            Recycle(record);
        }
    }

    private void Recycle(FetchRecord record)
    {
        record.Clear();
        Volatile.Write(ref _spareRecord, record);
    }

    /// <summary>
    /// Disposes a given point.
    /// </summary>
    /// <param name="point">The point.</param>
    /// <returns></returns>
    public virtual void DisposePoint(ChartPoint point)
    {
        if (point.Context.DataSource is IChartEntity) return;

        var canvas = point.Context.Chart.CoreChart.Canvas;
        _ = _chartIndexEntityMap.TryGetValue(canvas.Sync, out var d);
        var map = d;
        if (map is null) return;
        _ = map.Remove(point.Context.Entity.MetaData?.EntityIndex ?? 0);
    }

    /// <summary>
    /// Disposes the data provider from the given chart.
    /// </summary>
    /// <param name="chart"></param>
    public virtual void Dispose(Chart chart)
    {
        if (_series?.Values is IEnumerable<IChartEntity>)
        {
            _series = null;
            _record = null;
            return;
        }

        _series = null;
        _record = null;

        var canvas = chart.Canvas;
        _ = _chartIndexEntityMap.Remove(canvas.Sync);
    }

    /// <summary>
    /// Gets the Cartesian bounds.
    /// </summary>
    /// <param name="chart">The chart.</param>
    /// <param name="series">The series.</param>
    /// <param name="plane1">The x.</param>
    /// <param name="plane2">The y.</param>
    /// <returns></returns>
    public virtual SeriesBounds GetCartesianBounds(
        Chart chart,
        ISeries series,
        IPlane plane1,
        IPlane plane2)
    {
        var stack = chart.SeriesContext.GetStackPosition(series, series.GetStackGroup());

        var xMin = plane1.MinLimit ?? double.MinValue;
        var xMax = plane1.MaxLimit ?? double.MaxValue;
        var yMin = plane2.MinLimit ?? double.MinValue;
        var yMax = plane2.MaxLimit ?? double.MaxValue;

        var bounds = new DimensionalBounds();

        ChartPoint? previous = null;

        // record the points for the series' Invalidate, unless a render override draws the series instead
        var record = LiveCharts.DefaultSettings.GetProvider().GetRenderOverride(series) is null
            ? Interlocked.Exchange(ref _spareRecord, null) ?? new FetchRecord(this)
            : null;
        // Fetch takes the record when it is called; a Fetch override that does not reach this one leaves it unused
        t_recordInto = record;
        var points = series.Fetch(chart);
        t_recordInto = null;

        foreach (var point in points)
        {
            if (point.IsEmpty) continue;

            var coordinate = point.Coordinate;

            var primary = coordinate.PrimaryValue;
            var secondary = coordinate.SecondaryValue;
            var tertiary = coordinate.TertiaryValue;

            if (stack is not null) primary = stack.StackPoint(point);

            bounds.PrimaryBounds.AppendValue(primary);
            bounds.SecondaryBounds.AppendValue(secondary);
            bounds.TertiaryBounds.AppendValue(tertiary);

            if (!coordinate.PointError.IsEmpty)
            {
                var e = coordinate.PointError;
                bounds.PrimaryBounds.AppendValue(primary + e.Yi);
                bounds.PrimaryBounds.AppendValue(primary - e.Yj);
                bounds.SecondaryBounds.AppendValue(secondary - e.Xi);
                bounds.SecondaryBounds.AppendValue(secondary + e.Xj);
            }

            if (primary >= yMin && primary <= yMax && secondary >= xMin && secondary <= xMax)
            {
                bounds.VisiblePrimaryBounds.AppendValue(primary);
                bounds.VisibleSecondaryBounds.AppendValue(secondary);
                bounds.VisibleTertiaryBounds.AppendValue(tertiary);

                if (!coordinate.PointError.IsEmpty)
                {
                    var e = coordinate.PointError;
                    bounds.VisiblePrimaryBounds.AppendValue(primary + e.Yi);
                    bounds.VisiblePrimaryBounds.AppendValue(primary - e.Yj);
                    bounds.VisibleSecondaryBounds.AppendValue(secondary - e.Xi);
                    bounds.VisibleSecondaryBounds.AppendValue(secondary + e.Xj);
                }
            }

            if (previous is not null)
            {
                var previousCoordinate = previous.Coordinate;

                var dx = Math.Abs(previousCoordinate.SecondaryValue - coordinate.SecondaryValue);
                var dy = Math.Abs(previousCoordinate.PrimaryValue - coordinate.PrimaryValue);
                if (dx < bounds.SecondaryBounds.MinDelta) bounds.SecondaryBounds.MinDelta = dx;
                if (dy < bounds.PrimaryBounds.MinDelta) bounds.PrimaryBounds.MinDelta = dy;
            }

            previous = point;
        }

        if (record is not null)
        {
            if (record.IsComplete)
            {
                record.Measure = chart.SeriesContext;
                record.View = chart.View;
                record.Values = series.Values;
                Volatile.Write(ref _record, record);
            }
            else
            {
                Recycle(record);
            }
        }

        return new SeriesBounds(bounds, false);
    }

    /// <summary>
    /// Gets the financial bounds.
    /// </summary>
    /// <param name="chart">The chart.</param>
    /// <param name="series">The series.</param>
    /// <param name="x">The x.</param>
    /// <param name="y">The y.</param>
    /// <returns></returns>
    public virtual SeriesBounds GetFinancialBounds(
        Chart chart,
        ISeries series,
        ICartesianAxis x,
        ICartesianAxis y)
    {
        var xMin = x.MinLimit ?? double.MinValue;
        var xMax = x.MaxLimit ?? double.MaxValue;
        var yMin = y.MinLimit ?? double.MinValue;
        var yMax = y.MaxLimit ?? double.MaxValue;

        var hasData = false;

        var bounds = new DimensionalBounds();
        ChartPoint? previous = null;
        foreach (var point in series.Fetch(chart))
        {
            if (point.IsEmpty) continue;

            var coordinate = point.Coordinate;

            var primaryMax = coordinate.PrimaryValue;
            var primaryMin = coordinate.QuinaryValue;
            var secondary = coordinate.SecondaryValue;
            var tertiary = coordinate.TertiaryValue;

            bounds.PrimaryBounds.AppendValue(primaryMax);
            bounds.PrimaryBounds.AppendValue(primaryMin);
            bounds.SecondaryBounds.AppendValue(secondary);
            bounds.TertiaryBounds.AppendValue(tertiary);

            if (primaryMax >= yMin && primaryMin <= yMax && secondary >= xMin && secondary <= xMax)
            {
                bounds.VisiblePrimaryBounds.AppendValue(primaryMax);
                bounds.VisiblePrimaryBounds.AppendValue(primaryMin);
                bounds.VisibleSecondaryBounds.AppendValue(secondary);
                bounds.VisibleTertiaryBounds.AppendValue(tertiary);
            }

            if (previous is not null)
            {
                var previousCoordinate = previous.Coordinate;

                var dx = Math.Abs(previousCoordinate.SecondaryValue - coordinate.SecondaryValue);
                var dy = Math.Abs(previousCoordinate.PrimaryValue - coordinate.PrimaryValue);
                if (dx < bounds.SecondaryBounds.MinDelta) bounds.SecondaryBounds.MinDelta = dx;
                if (dy < bounds.PrimaryBounds.MinDelta) bounds.PrimaryBounds.MinDelta = dy;
            }

            previous = point;
            hasData = true;
        }

        return !hasData
            ? new SeriesBounds(PreviousKnownBounds, true)
            : new SeriesBounds(PreviousKnownBounds = bounds, false);
    }

    /// <summary>
    /// Gets the pie bounds.
    /// </summary>
    /// <param name="chart">The chart.</param>
    /// <param name="series">The series.</param>
    /// <returns></returns>
    /// <exception cref="NullReferenceException">Unexpected null stacker</exception>
    public virtual SeriesBounds GetPieBounds(
        Chart chart,
        IPieSeries series)
    {
        var stack =
            chart.SeriesContext.GetStackPosition(series, series.GetStackGroup())
            ?? throw new NullReferenceException("Unexpected null stacker");
        var bounds = new DimensionalBounds();
        var hasData = false;

        // Gauges occupy the full ring and never pop out on hover, so reserving space
        // for HoverPushout (default 20) is wasted — CorePieSeries.Invalidate subtracts
        // 2 * maxPushout from the available radius, and on a tightly-sized chart that
        // reservation pushed InnerRadius outside the chart bounds, collapsing the ring
        // to a 1-pixel sliver (issue #2131). Contribute 0 so the chart-wide
        // PushoutBounds aggregate stays correct for any non-gauge sibling series.
        var pushoutReservation = (series.SeriesProperties & SeriesProperties.Gauge) != 0
            ? 0d
            : series.Pushout > series.HoverPushout ? series.Pushout : series.HoverPushout;

        foreach (var point in series.Fetch(chart))
        {
            if (point.IsEmpty) continue;

            _ = stack.StackPoint(point);
            bounds.PrimaryBounds.AppendValue(point.Coordinate.PrimaryValue);
            bounds.SecondaryBounds.AppendValue(point.Coordinate.SecondaryValue);
            bounds.TertiaryBounds.AppendValue(pushoutReservation);
            hasData = true;
        }

        if (!hasData)
        {
            bounds.PrimaryBounds.AppendValue(0);
            bounds.SecondaryBounds.AppendValue(0);
            bounds.TertiaryBounds.AppendValue(0);
        }

        return new SeriesBounds(bounds, false);
    }

    /// <summary>
    /// Clears the visuals in the cache.
    /// </summary>
    public void RestartVisuals()
    {
        if (_series is not null && _series.Values is IEnumerable<IChartEntity> entities)
        {
            foreach (var entity in entities)
            {
                foreach (var chartPoint in entity.MetaData?.ChartPoints?.Values ?? Enumerable.Empty<ChartPoint>())
                {
                    if (chartPoint.Context.Visual is not Animatable visual) continue;
                    visual.RemoveTransition(null);
                }
            }
        }

        foreach (var item in _chartIndexEntityMap.Values)
        {
            foreach (var index in item.Values)
            {
                foreach (var chartPoint in index.MetaData?.ChartPoints?.Values ?? Enumerable.Empty<ChartPoint>())
                {
                    if (chartPoint.Context.Visual is not Animatable visual) continue;
                    visual.RemoveTransition(null);
                }
            }
        }
        _chartIndexEntityMap.Clear();
    }

    private IEnumerable<IChartEntity?> GetEntities(ISeries series, Chart chart)
    {
        return series.Values is IEnumerable<IChartEntity>
            ? EnumerateChartEntities(series, chart)
            : EnumerateIndexedEntities(series, chart);
    }

    private IEnumerable<IChartEntity> EnumerateChartEntities(ISeries series, Chart chart)
    {
        if (series.Values is null) yield break;
        var entities = (IEnumerable<IChartEntity>)GetValues(series.Values, chart);
        var index = 0;

        foreach (var entity in entities)
        {
            if (entity is null)
            {
                index++;
                yield return new MappedChartEntity();
                continue;
            }

            entity.MetaData ??= new ChartEntityMetaData();

            if (!entity.MetaData.ChartPoints.TryGetValue(chart.View, out var point))
            {
                point = new(chart.View, series, entity);
                point.Context.DataSource = entity;
                entity.MetaData.ChartPoints[chart.View] = point;
            }

            // IChartEntity holds its own MetaData property, when the same entity
            // is used in multiple series, we update the context.
            // Should this be improved?
            if (point.Context.Series != series)
                point.Context = new(chart.View, series, entity) { DataSource = entity };

            entity.MetaData.EntityIndex = index++;

            yield return entity;
        }
    }

    private IEnumerable<IChartEntity?> EnumerateIndexedEntities(ISeries series, Chart chart)
    {
        if (typeof(TModel) == typeof(object))
        {
            // exception for for object, this is normally used by xaml generated series... kind of a hack
            if (series.Values is IEnumerable<short>) return EnumerateIndexedEntities<short>(series, chart);
            if (series.Values is IEnumerable<int>) return EnumerateIndexedEntities<int>(series, chart);
            if (series.Values is IEnumerable<long>) return EnumerateIndexedEntities<long>(series, chart);
            if (series.Values is IEnumerable<float>) return EnumerateIndexedEntities<float>(series, chart);
            if (series.Values is IEnumerable<double>) return EnumerateIndexedEntities<double>(series, chart);
            if (series.Values is IEnumerable<decimal>) return EnumerateIndexedEntities<decimal>(series, chart);
            if (series.Values is IEnumerable<short?>) return EnumerateIndexedEntities<short?>(series, chart);
            if (series.Values is IEnumerable<int?>) return EnumerateIndexedEntities<int?>(series, chart);
            if (series.Values is IEnumerable<long?>) return EnumerateIndexedEntities<long?>(series, chart);
            if (series.Values is IEnumerable<float?>) return EnumerateIndexedEntities<float?>(series, chart);
            if (series.Values is IEnumerable<double?>) return EnumerateIndexedEntities<double?>(series, chart);
            if (series.Values is IEnumerable<decimal?>) return EnumerateIndexedEntities<decimal?>(series, chart);
        }

        return EnumerateIndexedEntities<TModel>(series, chart);
    }

    private IEnumerable<IChartEntity?> EnumerateIndexedEntities<TValues>(ISeries series, Chart chart)
    {
        if (series.Values is null) yield break;

        if (GetValues(series.Values, chart) is not IEnumerable<TValues> typedValues)
            yield break;

        var canvas = chart.Canvas;

        var mapper =
            (series is ISeries<TValues> typedSeries ? typedSeries.Mapping : null)
            ?? LiveCharts.DefaultSettings.GetMap<TValues>();

        var index = 0;

        _ = _chartIndexEntityMap.TryGetValue(canvas.Sync, out var d);
        if (d is null)
        {
            d = [];
            _chartIndexEntityMap[canvas.Sync] = d;
        }
        var IndexEntityMap = d;

        foreach (var item in typedValues)
        {
            if (item is null)
            {
                yield return new MappedChartEntity();
                index++;
                continue;
            }

            if (!IndexEntityMap.TryGetValue(index, out var entity))
                IndexEntityMap[index] = entity = new MappedChartEntity { MetaData = new ChartEntityMetaData() };

            if (!entity.MetaData!.ChartPoints!.TryGetValue(chart.View, out var point))
            {
                point = new ChartPoint(chart.View, series, entity);
                entity.MetaData.ChartPoints[chart.View] = point;
            }

            point.Context.DataSource = item;
            entity.MetaData.EntityIndex = index;
            entity.Coordinate = mapper(item, index);
            index++;

            yield return entity;
        }
    }

    private IEnumerable GetValues(IEnumerable values, Chart chart)
    {
        return ValuesTransform is null
            ? values
            : ValuesTransform(chart, values);
    }

    private sealed class FetchRecord(DataFactory<TModel> owner)
    {
        public DataFactory<TModel> Owner { get; } = owner;
        public List<ChartPoint> Points { get; } = [];
        public bool IsComplete { get; set; }
        public object? Measure { get; set; }
        public IChartView? View { get; set; }
        public object? Values { get; set; }

        // the same measure, view and values, and no point was taken by another series since (an IChartEntity used
        // by two series moves its point to the series that fetched it last)
        public bool IsFor(ISeries series, Chart chart)
        {
            if (!IsComplete || series.Values is null ||
                !ReferenceEquals(Measure, chart.SeriesContext) ||
                !ReferenceEquals(View, chart.View) ||
                !ReferenceEquals(Values, series.Values))
                return false;

            foreach (var point in Points)
                if (point.Context.Series is not null && !ReferenceEquals(point.Context.Series, series)) return false;

            return true;
        }

        public void Clear()
        {
            Points.Clear();
            IsComplete = false;
            Measure = null;
            View = null;
            Values = null;
        }
    }
}
