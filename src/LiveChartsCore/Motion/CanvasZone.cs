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
using System.Diagnostics;
using LiveChartsCore.Drawing;
using LiveChartsCore.Painting;

namespace LiveChartsCore.Motion;

internal class CanvasZone
{
    public const int DrawMargin = 0;
    public const int NoClip = 1;
    public const int XCrosshair = 2;
    public const int YCrosshair = 3;
    // Overlay draws last so tooltips and legends are never obscured by ticks/labels
    // from the crosshair zones above (issue #2304).
    public const int Overlay = 4;
    // Underlay draws first, behind the series, for visuals with a negative ZIndex (#2364): the
    // ZIndex only orders paints within a zone, and the series draw in DrawMargin.
    public const int Underlay = 5;

    // The order zones are drawn in; a zone's constant is its index in the zones array.
    public static readonly int[] DrawOrder = [Underlay, DrawMargin, NoClip, XCrosshair, YCrosshair, Overlay];
    private Paint[] _sortedPaints = [];
    private bool _isDirty = true;

    public int StateId { get; set; } = -1;
    public LvcRectangle Clip { get; set; } = LvcRectangle.Empty;
    private HashSet<Paint> PaintTasks { get; set; } = [];

    // one instance per zone
    public static CanvasZone[] CreateZones() =>
        [new CanvasZone(), new CanvasZone(), new CanvasZone(), new CanvasZone(), new CanvasZone(), new CanvasZone()];

    public Paint[] EnumerateTasks()
    {
        if (!_isDirty)
            return _sortedPaints;

#if DEBUG
        if (LiveCharts.EnableLogging)
            Debug.WriteLine($"[LiveCharts] CanvasZone paint tasks sorted by ZIndex");
#endif

        // inserted in order; paints with the same ZIndex keep the order of the set.
        var sorted = new List<Paint>(PaintTasks.Count);
        foreach (var paint in PaintTasks)
        {
            if (paint is null || paint == Paint.Default) continue;

            var i = sorted.Count;
            while (i > 0 && paint.ZIndex.CompareTo(sorted[i - 1].ZIndex) < 0) i--;
            sorted.Insert(i, paint);
        }

        _sortedPaints = sorted.ToArray();

        _isDirty = false;
        return _sortedPaints;
    }

    public void AddTask(Paint task)
    {
        if (task is null || task == Paint.Default) return;

        if (PaintTasks.Add(task))
        {
            task.ZIndexChanged += OnZIndexChanged;
            _isDirty = true;
        }
    }

    public bool RemoveTask(Paint task)
    {
        var removed = PaintTasks.Remove(task);

        if (removed)
        {
            task.ZIndexChanged -= OnZIndexChanged;
            _isDirty = true;
        }

        return removed;
    }

    public bool ContainsTask(Paint task) =>
        PaintTasks.Contains(task);

    public void ClearTasks()
    {
        foreach (var task in PaintTasks)
        {
            task.ZIndexChanged -= OnZIndexChanged;
        }

        PaintTasks.Clear();
        _isDirty = true;
    }

    public int CountTasks() =>
        PaintTasks.Count;

    private void OnZIndexChanged() =>
        _isDirty = true;
}
