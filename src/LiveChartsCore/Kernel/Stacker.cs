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

using System.Collections.Generic;
using LiveChartsCore.Kernel.Sketches;

namespace LiveChartsCore.Kernel;

/// <summary>
/// Defines the stacker helper class.
/// </summary>
public class Stacker
{
    private readonly Dictionary<ISeries, int> _stackPositions = [];
    private readonly List<Dictionary<double, StackedValue>> _stack = [];
    private readonly Dictionary<double, StackedTotal> _totals = [];
    private int _stackCount = 0;
    private readonly Stack<StackedValue> _freeValues = new();
    private readonly Stack<StackedTotal> _freeTotals = new();
    private int _knownMaxLenght = 0;

    /// <summary>
    /// Initializes a new instance of the <see cref="Stacker"/> class.
    /// </summary>
    public Stacker()
    {
    }

    /// <summary>
    /// Gets the maximum length.
    /// </summary>
    /// <value>
    /// The maximum length.
    /// </value>
    public int MaxLength { get; } = 0;

    /// <summary>
    /// Gets the largest <see cref="ISeries.SeriesId"/> among the series registered in
    /// this stack group. Used by the stacked area / step / polar line series to
    /// derive a z-index that anchors the whole stack at one rank while sub-ordering
    /// by stack position so the bottom layer (position 0) draws on top of the
    /// later, larger-fill layers. Callers must ensure all peer stacked series have
    /// registered (via <see cref="GetSeriesStackPosition"/>) before reading this.
    /// </summary>
    public int MaxSeriesId { get; private set; } = -1;

    /// <summary>
    /// Gets the series stack position.
    /// </summary>
    /// <param name="series">The series.</param>
    /// <returns></returns>
    public int GetSeriesStackPosition(ISeries series)
    {
        if (series.SeriesId > MaxSeriesId) MaxSeriesId = series.SeriesId;

        if (!_stackPositions.TryGetValue(series, out var i))
        {
            // the dictionaries of a reset stacker are reused, they are empty
            if (_stackCount == _stack.Count) _stack.Add(new Dictionary<double, StackedValue>(_knownMaxLenght));
            i = _stackCount++;
            _stackPositions[series] = i;
        }

        return i;
    }

    /// <summary>
    /// Stacks the point.
    /// </summary>
    /// <param name="point">The point.</param>
    /// <param name="seriesStackPosition">The series stack position.</param>
    /// <returns></returns>
    public double StackPoint(ChartPoint point, int seriesStackPosition)
    {
        var coordinate = point.Coordinate;

        var index = coordinate.SecondaryValue;
        var value = coordinate.PrimaryValue;
        var positiveStart = 0d;
        var negativeStart = 0d;
        var cumulativeStart = 0d;

        if (seriesStackPosition > 0)
        {
            var ssp = seriesStackPosition;
            var found = false;

            // keep diging until you find a stack in the same position.
            while (ssp >= 0 && !found && ssp - 1 >= 0)
            {
                var stackCol = _stack[ssp - 1];
                if (stackCol.TryGetValue(index, out var previousActiveStack))
                {
                    positiveStart = previousActiveStack.End;
                    negativeStart = previousActiveStack.NegativeEnd;
                    cumulativeStart = previousActiveStack.CumulativeEnd;
                    found = true;
                }
                else
                {
                    ssp--;
                }
            }
        }

        var si = _stack[seriesStackPosition];

        if (!si.TryGetValue(coordinate.SecondaryValue, out var currentStack))
        {
            currentStack = _freeValues.Count > 0 ? _freeValues.Pop() : new StackedValue();
            currentStack.Start = positiveStart;
            currentStack.End = positiveStart;
            currentStack.Total = 0;
            currentStack.NegativeStart = negativeStart;
            currentStack.NegativeEnd = negativeStart;
            currentStack.NegativeTotal = 0;
            currentStack.CumulativeStart = cumulativeStart;
            currentStack.CumulativeEnd = cumulativeStart;
            currentStack.IsNegative = false;
            si.Add(index, currentStack);

            if (!_totals.ContainsKey(index))
            {
                var total = _freeTotals.Count > 0 ? _freeTotals.Pop() : new StackedTotal();
                total.Positive = 0;
                total.Negative = 0;
                _totals.Add(index, total);
            }
            _knownMaxLenght++;
        }

        // CumulativeEnd accumulates every point regardless of sign so stacked
        // area/line series can render a continuous baseline across mixed signs
        // (issue #2073). Positive/Negative tracks stay sign-segregated so stacked
        // column/row bars still grow from 0 in their respective direction
        // (issue #2152).
        currentStack.CumulativeEnd += value;

        if (value >= 0)
        {
            currentStack.End += value;
            var positiveTotal = _totals[index].Positive + value;
            _totals[index].Positive = positiveTotal;

            return positiveTotal;
        }
        else
        {
            currentStack.NegativeEnd += value;
            var negativeTotal = _totals[index].Negative + value;
            _totals[index].Negative = negativeTotal;

            return negativeTotal;
        }
    }

    // empties the stacker for a new measure, its dictionaries and values are kept to be reused
    internal void Reset()
    {
        for (var i = 0; i < _stackCount; i++)
        {
            foreach (var value in _stack[i].Values) _freeValues.Push(value);
            _stack[i].Clear();
        }

        foreach (var total in _totals.Values) _freeTotals.Push(total);
        _totals.Clear();

        _stackPositions.Clear();
        _stackCount = 0;
        _knownMaxLenght = 0;
        MaxSeriesId = -1;
    }

    /// <summary>
    /// Gets the stack.
    /// </summary>
    /// <param name="point">The point.</param>
    /// <param name="seriesStackPosition">The series stack position.</param>
    /// <returns></returns>
    public StackedValue GetStack(ChartPoint point, int seriesStackPosition)
    {
        var stack = new StackedValue();
        FillStack(point, seriesStackPosition, stack);
        return stack;
    }

    // writes the point's stack into an existing value, StackPosition.GetStack refills the value the point
    // already holds instead of allocating one per point and frame.
    internal void FillStack(ChartPoint point, int seriesStackPosition, StackedValue stack)
    {
        var index = point.Coordinate.SecondaryValue;

        var found = _stack[seriesStackPosition].TryGetValue(index, out var p);
        var hasTotal = _totals.TryGetValue(index, out var total);

        stack.Start = found ? p!.Start : 0;
        stack.End = found ? p!.End : 0;
        stack.Total = hasTotal ? total!.Positive : 0;
        stack.NegativeStart = found ? p!.NegativeStart : 0;
        stack.NegativeEnd = found ? p!.NegativeEnd : 0;
        stack.NegativeTotal = hasTotal ? total!.Negative : 0;
        stack.CumulativeStart = found ? p!.CumulativeStart : 0;
        stack.CumulativeEnd = found ? p!.CumulativeEnd : 0;
    }
}
