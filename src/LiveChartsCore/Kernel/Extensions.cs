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
using System.Collections.Generic;
using LiveChartsCore.Drawing;
using LiveChartsCore.Kernel.Sketches;
using LiveChartsCore.Measure;
using LiveChartsCore.Motion;
using LiveChartsCore.VisualElements;

namespace LiveChartsCore.Kernel;

/// <summary>
/// LiveCharts kernel extensions.
/// </summary>
public static class Extensions
{
    /// <summary>
    /// Calculates the tooltip location.
    /// </summary>
    /// <param name="foundPoints">The points.</param>
    /// <param name="tooltipSize">The tooltip size.</param>
    /// <param name="chart">The chart.</param>
    /// <returns></returns>
    /// <exception cref="Exception"></exception>
    public static LvcPoint GetTooltipLocation(
        this IEnumerable<ChartPoint> foundPoints,
        LvcSize tooltipSize,
        Chart chart)
    {
        // Treemap and sankey both ride the cartesian tooltip layout: their
        // hover areas (RectangleHoverArea for tiles + Vertical-mode sankey
        // nodes, AnnularSectorHoverArea for BipartiteArc sankey nodes) all
        // populate MostLeft/MostRight/MostTop/MostBottom on
        // TooltipPlacementContext (not PieX/PieY), which the cartesian
        // path reads.
        var location = chart.Kind is ChartKind.Cartesian or ChartKind.Polar or ChartKind.Treemap or ChartKind.Sankey
            ? _getCartesianTooltipLocation(foundPoints, chart, tooltipSize)
            : _getPieTooltipLocation(foundPoints, chart, tooltipSize);

        var controlSize = chart.ControlSize;

        if (location.Y < 0) location.Y = 0;
        if (location.X < 0) location.X = 0;
        if (location.Y + tooltipSize.Height > controlSize.Height) location.Y = controlSize.Height - tooltipSize.Height;
        if (location.X + tooltipSize.Width > controlSize.Width) location.X = controlSize.Width - tooltipSize.Width;

        return location;
    }

    private static LvcPoint _getCartesianTooltipLocation(
        IEnumerable<ChartPoint> foundPoints, Chart chart, LvcSize tooltipSize)
    {
        var count = 0f;
        var placementContext = new TooltipPlacementContext(chart.TooltipPosition);

        foreach (var point in foundPoints)
        {
            if (point.Context.HoverArea is null) continue;
            point.Context.HoverArea.SuggestTooltipPlacement(placementContext, tooltipSize);
            count++;
        }

        if (count == 0) return new();

        var avrgX = (placementContext.MostRight + placementContext.MostLeft) * 0.5f - tooltipSize.Width * 0.5f;
        var avrgY = (placementContext.MostTop + placementContext.MostBottom) * 0.5f - tooltipSize.Height * 0.5f;

        var position = chart.TooltipPosition;

        var x = avrgX;
        var y = placementContext.MostAutoTop - tooltipSize.Height;
        chart.AutoToolTipsInfo.ToolTipPlacement = placementContext.AutoPopPupPlacement;

        switch (position)
        {
            case TooltipPosition.Top:
                x = avrgX;
                y = placementContext.MostTop - tooltipSize.Height;
                chart.AutoToolTipsInfo.ToolTipPlacement = PopUpPlacement.Top;
                break;
            case TooltipPosition.Bottom:
                x = avrgX;
                y = placementContext.MostBottom;
                chart.AutoToolTipsInfo.ToolTipPlacement = PopUpPlacement.Bottom;
                break;
            case TooltipPosition.Left:
                x = placementContext.MostLeft - tooltipSize.Width;
                y = avrgY;
                chart.AutoToolTipsInfo.ToolTipPlacement = PopUpPlacement.Left;
                break;
            case TooltipPosition.Right:
                x = placementContext.MostRight;
                y = avrgY;
                chart.AutoToolTipsInfo.ToolTipPlacement = PopUpPlacement.Right;
                break;
            case TooltipPosition.Center:
                x = avrgX;
                y = avrgY;
                chart.AutoToolTipsInfo.ToolTipPlacement = PopUpPlacement.Top;
                break;
            case TooltipPosition.Hidden:
            case TooltipPosition.Auto:
            default:
                break;
        }

        if (x < 0)
        {
            // the tooltip is out of the left edge
            // we return TooltipPosition.Right
            chart.AutoToolTipsInfo.ToolTipPlacement = PopUpPlacement.Right;
            return new(placementContext.MostRight, avrgY);
        }

        if (x + tooltipSize.Width > chart.ControlSize.Width)
        {
            // the tooltip is out of the right edge
            // we return TooltipPosition.Left
            chart.AutoToolTipsInfo.ToolTipPlacement = PopUpPlacement.Left;
            return new(placementContext.MostLeft - tooltipSize.Width, avrgY);
        }

        // a tooltip that does not fit moves to the other side, past every hovered marker
        // (without markers, MarkersBottom and MarkersTop leave the flip as it was).
        if (y < 0)
        {
            y = Math.Max(y + tooltipSize.Height, placementContext.MarkersBottom);
            chart.AutoToolTipsInfo.ToolTipPlacement = PopUpPlacement.Bottom;
        }
        if (y + tooltipSize.Height > chart.ControlSize.Height)
        {
            y = Math.Min(y - tooltipSize.Height, placementContext.MarkersTop - tooltipSize.Height);
            chart.AutoToolTipsInfo.ToolTipPlacement = PopUpPlacement.Top;
        }

        return new(x, y);
    }

    private static LvcPoint _getPieTooltipLocation(
        IEnumerable<ChartPoint> foundPoints, Chart chart, LvcSize tooltipSize)
    {
        var placementContext = new TooltipPlacementContext(TooltipPosition.Auto);

        foreach (var foundPoint in foundPoints)
        {
            if (foundPoint.Context.HoverArea is null) continue;
            foundPoint.Context.HoverArea.SuggestTooltipPlacement(placementContext, tooltipSize);
        }

        chart.AutoToolTipsInfo.ToolTipPlacement = PopUpPlacement.Top;

        var p = new LvcPoint(
            placementContext.PieX - tooltipSize.Width * 0.5f,
            placementContext.PieY - tooltipSize.Height);

        if (p.Y < 0)
        {
            chart.AutoToolTipsInfo.ToolTipPlacement = PopUpPlacement.Bottom;

            p = new LvcPoint(
                placementContext.PieX - tooltipSize.Width * 0.5f,
                placementContext.PieY);
        }

        return p;
    }

    /// <summary>
    /// Gets the tick.
    /// </summary>
    /// <param name="axis">The axis.</param>
    /// <param name="controlSize">Size of the control.</param>
    /// <param name="bounds">The bounds.</param>
    /// <returns></returns>
    public static AxisTick GetTick(this ICartesianAxis axis, LvcSize controlSize, Bounds? bounds = null)
    {
        bounds ??= axis.VisibleDataBounds;
        var maxLabelSize = axis.PossibleMaxLabelSize;

        var w = maxLabelSize.Width;
        var h = maxLabelSize.Height;

        var r = Math.Abs(axis.LabelsRotation % 90);

        // the text of a label along the axis, without the space around it
        float text;

        if (r is >= 20 and <= 70)
        {
            // if the labels are rotated, we assume that they can overlap.
            var d = 0.35f * (float)Math.Sqrt(w * w + h * h);
            w = d;
            h = d;
            text = d;
        }
        else
        {
            // the space a label asks for along the axis includes the axis padding on both sides, that keeps the
            // labels of a value axis comfortably apart; the text alone is what must not touch.
            var padding = axis.Padding;
            var swapped = (int)Math.Round(axis.LabelsRotation / 90d) % 2 != 0;

            var acrossX = (float)(swapped ? padding.Top + padding.Bottom : padding.Left + padding.Right);
            var acrossY = (float)(swapped ? padding.Left + padding.Right : padding.Top + padding.Bottom);

            text = axis.Orientation == AxisOrientation.X ? w - acrossX : h - acrossY;

            // LabelsDensity scales that space, below 0 the labels overlap.
            var density = 1 + axis.LabelsDensity;

            if (axis.Orientation == AxisOrientation.X) w *= density / 2f;
            if (axis.Orientation == AxisOrientation.Y) h *= density / 2f;
        }

        const float MinLabelSize = 10; // Assume the label size is at least 10px

        if (w < MinLabelSize) w = MinLabelSize;
        if (h < MinLabelSize) h = MinLabelSize;

        var max = axis.MaxLimit is null ? bounds.Max : axis.MaxLimit.Value;
        var min = axis.MinLimit is null ? bounds.Min : axis.MinLimit.Value;

        AxisLimit.ValidateLimits(ref min, ref max, axis.MinStep);

        var unit = axis.UnitWidth;

        max /= unit;
        min /= unit;

        var range = max - min;

        // when the range is 0, we force the range to be 15% of the max value... just a default value.
        if (range == 0) range = 0.15 * max / unit;

        if (axis.Labels is not null) return GetNamesTick(axis, controlSize, range, unit, text);

        var separations = axis.Orientation == AxisOrientation.Y
            ? Math.Round(controlSize.Height / h)
            : Math.Round(controlSize.Width / w);

        var minimum = range / separations;

        var magnitude = Math.Pow(10, Math.Floor(Math.Log(minimum) / Math.Log(10)));

        var residual = minimum / magnitude;
        var tick = residual > 5 ? 10 * magnitude : residual > 2 ? 5 * magnitude : residual > 1 ? 2 * magnitude : magnitude;

        // rounding the step up to 1, 2 or 5 can leave less than half the labels that fit, a short axis then showed
        // a single gridline (#2071). While there are fewer than 3 separators, smaller steps are taken as long as the
        // texts keep a small gap, half the text size as between names, when they sit side by side (X); stacked labels
        // (Y) are measured by the height of a line, which already has room above and below the text. MinSeparators
        // did the same without looking at the labels and drew them over each other, and without the gap 0..140 was
        // stepped by 20 with labels 3px apart.
        var length = axis.Orientation == AxisOrientation.Y ? controlSize.Height : controlSize.Width;
        var gap = axis.Orientation == AxisOrientation.X ? 0.5 * axis.TextSize : 0;
        if (!axis.ForceStepToMin && max > min)
        {
            var t = tick;
            var m = magnitude;
            var safety = 0;

            while (range / tick < 3 && safety++ < 32)
            {
                StepDown(ref t, ref m);
                if (!(t > 0) || t / range * length < text + gap) break;
                tick = t;
                magnitude = m;
            }
        }

        // nothing exists between two bars, a slot axis keeps the spacing of numbers but never labels half a slot
        if (tick < 1 && axis.DataBounds.HoldsSlots)
        {
            tick = 1;
            magnitude = 1;
        }

        return new AxisTick { Value = tick * unit, Magnitude = magnitude * unit };
    }

    /// <summary>
    /// Whether the positions of the axis are slots, one item per unit width: it has names, or columns, rows, boxes,
    /// candles or heat cells a whole unit apart use it for their positions.
    /// </summary>
    internal static bool IsSlotAxis(this ICartesianAxis axis) =>
        axis.Labels is not null || axis.DataBounds.HoldsSlots;

    // the names of an axis are one per slot, the step is a whole number of slots: as few as the text of a name and a
    // small gap need, so every name that fits is drawn (the padding around the labels is not counted here, it keeps
    // the labels away from the plot, not from each other).
    private static AxisTick GetNamesTick(ICartesianAxis axis, LvcSize controlSize, double range, double unit, float text)
    {
        const float MinLabelSize = 10;

        var length = axis.Orientation == AxisOrientation.Y ? controlSize.Height : controlSize.Width;
        var pixelsPerSlot = length / range;

        if (text < MinLabelSize) text = MinLabelSize;
        var size = text + 0.5 * axis.TextSize;

        // LabelsDensity scales that space, except for rotated labels, as on other axes
        var r = Math.Abs(axis.LabelsRotation % 90);
        if (r is < 20 or > 70) size *= (1 + axis.LabelsDensity) / 2;

        var slots = Math.Ceiling(size / pixelsPerSlot);
        if (!(slots >= 1)) slots = 1; // also when the size per slot is not a number

        // 1, 2, 3 or 5 x a power of ten, so long axes read every 5 or 10 items
        var magnitude = Math.Pow(10, Math.Floor(Math.Log10(slots)));
        var residual = slots / magnitude;
        var tick = (residual <= 1 ? 1 : residual <= 2 ? 2 : residual <= 3 ? 3 : residual <= 5 ? 5 : 10) * magnitude;

        return new AxisTick { Value = tick * unit, Magnitude = magnitude * unit };
    }

    /// <summary>
    /// Gets the tick.
    /// </summary>
    /// <param name="axis">The axis.</param>
    /// <param name="chart">The chart.</param>
    /// <param name="bounds">The bounds.</param>
    /// <returns></returns> 
    public static AxisTick GetTick(this IPolarAxis axis, PolarChartEngine chart, Bounds? bounds = null)
    {
        bounds ??= axis.VisibleDataBounds;

        var max = axis.MaxLimit is null ? bounds.Max : axis.MaxLimit.Value;
        var min = axis.MinLimit is null ? bounds.Min : axis.MinLimit.Value;

        var controlSize = chart.ControlSize;
        var minD = controlSize.Width < controlSize.Height ? controlSize.Width : controlSize.Height;
        var c = minD * chart.TotalAnge / 360;

        var range = max - min;

        double separations;

        if (axis.Orientation == PolarAxisOrientation.Angle)
        {
            separations = Math.Round(c / 30);
        }
        else
        {
            // the labels of a radius axis are drawn along one line from the center, the step leaves room for the
            // largest one: what it takes along that line, its width when the line is horizontal, its height when
            // it is vertical
            const float MinLabelSize = 10;

            // the draw margin once the chart measured it, the angle labels are outside of it
            var drawMargin = chart.DrawMarginSize;
            var area = drawMargin.Width > 0 && drawMargin.Height > 0 ? drawMargin : controlSize;
            var d = area.Width < area.Height ? area.Width : area.Height;

            var labelSize = axis.PossibleMaxLabelSize;
            double label = MinLabelSize;

            // nothing to measure while the series are still adding their bounds
            if (labelSize.Width > 0 && labelSize.Height > 0)
            {
                var scaler = new PolarScaler(
                    chart.DrawMarginLocation, area, chart.AngleAxes[0], axis, chart.InnerRadius,
                    chart.InitialRotation, chart.TotalAnge);
                var angle = PolarLabels.GetRadiusLabelsAngle(axis, chart, scaler) * Math.PI / 180;

                // the angle axis has no limits yet either, the label could point anywhere: the larger side
                var along = double.IsNaN(angle) || double.IsInfinity(angle)
                    ? Math.Max(labelSize.Width, labelSize.Height)
                    : Math.Abs(labelSize.Width * Math.Cos(angle)) + Math.Abs(labelSize.Height * Math.Sin(angle));

                if (along > label) label = along;
            }

            var radius = Math.Max(label, d * 0.5 - chart.InnerRadius);

            separations = Math.Max(1, Math.Round(radius / label));
        }

        var minimum = range / separations;

        var magnitude = Math.Pow(10, Math.Floor(Math.Log(minimum) / Math.Log(10)));

        var residual = minimum / magnitude;
        var tick = residual > 5 ? 10 * magnitude : residual > 2 ? 5 * magnitude : residual > 1 ? 2 * magnitude : magnitude;

        return new AxisTick { Value = tick, Magnitude = magnitude };
    }

    // The step a polar line pads its radius bounds with: the one the radius axis used before it measured its
    // labels, 90px per step on the shorter side of the control. The padding sets the scale of the chart, it does not
    // follow the labels, so the shapes keep their size when the labels change.
    internal static AxisTick GetPaddingTick(this IPolarAxis axis, PolarChartEngine chart, Bounds bounds)
    {
        var max = axis.MaxLimit is null ? bounds.Max : axis.MaxLimit.Value;
        var min = axis.MinLimit is null ? bounds.Min : axis.MinLimit.Value;

        var controlSize = chart.ControlSize;
        var minD = controlSize.Width < controlSize.Height ? controlSize.Width : controlSize.Height;
        var radius = minD - chart.InnerRadius;

        var range = max - min;
        var separations = Math.Round(radius / 90);
        var minimum = range / separations;

        var magnitude = Math.Pow(10, Math.Floor(Math.Log(minimum) / Math.Log(10)));

        var residual = minimum / magnitude;
        var tick = residual > 5 ? 10 * magnitude : residual > 2 ? 5 * magnitude : residual > 1 ? 2 * magnitude : magnitude;

        // the padding keeps the scale it had while MinSeparators (3 by default) applied to it
        EnsureMinSeparators(PaddingMinSeparators, axis.ForceStepToMin, range, ref tick, ref magnitude);

        return new AxisTick { Value = tick, Magnitude = magnitude };
    }

    private const int PaddingMinSeparators = 3;

    // Walks the nice-number ladder downward (10 → 5 → 2 → 1 → 0.5 → 0.2 → ...) until range/tick
    // reaches the requested minimum separator count. Skipped when the user pinned the step via
    // ForceStepToMin, when minSeparators is non-positive, or when range/tick can't be computed.
    private static void EnsureMinSeparators(int minSeparators, bool forceStepToMin, double range, ref double tick, ref double magnitude)
    {
        if (forceStepToMin || minSeparators <= 0 || tick <= 0 || magnitude <= 0 || range <= 0) return;

        var safety = 0;

        // each iteration at least doubles the separator count, so 32 covers any int MinSeparators with headroom.
        while (range / tick < minSeparators && safety++ < 32)
        {
            StepDown(ref tick, ref magnitude);

            // also breaks on NaN since any comparison with NaN is false
            if (!(magnitude > 0)) break;
        }
    }

    // The next nice step down: 10 → 5 → 2 → 1 → 0.5 → … The thresholds sit between the steps (7.5, 3.5, 1.5) so a
    // noisy 9.9999 still drops one step instead of two.
    private static void StepDown(ref double tick, ref double magnitude)
    {
        var mul = tick / magnitude;

        if (mul > 7.5) mul = 5;
        else if (mul > 3.5) mul = 2;
        else if (mul > 1.5) mul = 1;
        else
        {
            mul = 5;
            magnitude /= 10;
        }

        tick = mul * magnitude;
    }

    /// <summary>
    /// Sets the transition of the given <paramref name="properties"/> to the <paramref name="animation"/>.
    /// </summary>
    /// <param name="animatable">The animatable object.</param>
    /// <param name="animation">The animation.</param>
    /// <param name="properties">
    /// The properties, if this argument is not set then all the animatable properties in the object will use the given animation.
    /// </param>
    public static void Animate(this Animatable animatable, Animation animation, params PropertyDefinition[]? properties)
    {
        animatable.SetTransition(animation, properties);
        animatable.CompleteTransition(properties);
    }

    /// <summary>
    /// Sets the transition of the given <paramref name="properties"/> to the specified <paramref name="easingFunction"/> and <paramref name="speed"/>.
    /// </summary>
    /// <param name="animatable">The animatable object.</param>
    /// <param name="easingFunction">The animation's easing function.</param>
    /// <param name="speed">The animation's speed.</param>
    /// <param name="properties">
    /// The properties, if this argument is not set then all the animatable properties in the object will use the given animation.
    /// </param>
    public static void Animate(this Animatable animatable, Func<float, float>? easingFunction, TimeSpan speed, params PropertyDefinition[]? properties) =>
        Animate(animatable, new Animation(easingFunction, speed), properties);

    /// <summary>
    /// Points the given <paramref name="properties"/> at the chart's shared
    /// <see cref="Chart.Animation"/> instance. When <paramref name="properties"/> is null or
    /// empty, every animatable property on <paramref name="animatable"/> is bound to the same
    /// instance. Because that instance is mutated in-place by <see cref="Chart.UpdateAnimation"/>
    /// when the view's animation settings change, callers using this overload pick up chart-level
    /// animation changes without recreating their geometries.
    /// </summary>
    /// <param name="animatable">The animatable object.</param>
    /// <param name="chart">
    /// The chart whose <see cref="Chart.Animation"/> is referenced.
    /// </param>
    /// <param name="properties">
    /// The properties to bind; when null or empty, every animatable property on
    /// <paramref name="animatable"/> is bound to <see cref="Chart.Animation"/>.
    /// </param>
    public static void Animate(this Animatable animatable, Chart chart, params PropertyDefinition[]? properties) =>
        Animate(animatable, chart.Animation, properties);

    /// <summary>
    /// Sets the transition of the given <paramref name="properties"/> to the animations config in the chart
    /// for all the geometries in a <see cref="VisualElement"/>.
    /// </summary>
    /// <param name="visual">The visual.</param>
    /// <param name="animation">The animation.</param>
    /// <param name="properties">The properties.</param>
    [Obsolete($"Replaced by {nameof(Visual)}, which animates itself, see its Easing and AnimationSpeed.")]
    public static void Animate(this VisualElement visual, Animation animation, params PropertyDefinition[]? properties)
    {
        foreach (var animatable in visual.GetDrawnGeometries())
        {
            if (animatable is null) continue;
            Animate(animatable, animation, properties);
        }
    }

    /// <summary>
    /// Determines whether is bar series.
    /// </summary>
    /// <param name="series">The series.</param>
    /// <returns>
    ///   <c>true</c> if [is bar series] [the specified series]; otherwise, <c>false</c>.
    /// </returns>
    public static bool IsBarSeries(this ISeries series) => (series.SeriesProperties & SeriesProperties.Bar) != 0;

    /// <summary>
    /// Determines whether is column series.
    /// </summary>
    /// <param name="series">The series.</param>
    /// <returns>
    ///   <c>true</c> if [is column series] [the specified series]; otherwise, <c>false</c>.
    /// </returns>
    public static bool IsColumnSeries(this ISeries series)
    {
        return (series.SeriesProperties & (SeriesProperties.Bar | SeriesProperties.PrimaryAxisVerticalOrientation)) ==
            (SeriesProperties.Bar | SeriesProperties.PrimaryAxisVerticalOrientation);
    }

    /// <summary>
    /// Determines whether is row series.
    /// </summary>
    /// <param name="series">The series.</param>
    /// <returns>
    ///   <c>true</c> if [is row series] [the specified series]; otherwise, <c>false</c>.
    /// </returns>
    public static bool IsRowSeries(this ISeries series)
    {
        return (series.SeriesProperties & (SeriesProperties.Bar | SeriesProperties.PrimaryAxisHorizontalOrientation)) ==
            (SeriesProperties.Bar | SeriesProperties.PrimaryAxisHorizontalOrientation);
    }

    /// <summary>
    /// Determines whether is box series.
    /// </summary>
    /// <param name="series">The series.</param>
    /// <returns>
    ///   <c>true</c> if [is box series] [the specified series]; otherwise, <c>false</c>.
    /// </returns>
    public static bool IsBoxSeries(this ISeries series) => (series.SeriesProperties & (SeriesProperties.BoxSeries)) == SeriesProperties.BoxSeries;

    /// <summary>
    /// Determines whether is stacked series.
    /// </summary>
    /// <param name="series">The series.</param>
    /// <returns>
    ///   <c>true</c> if [is stacked series] [the specified series]; otherwise, <c>false</c>.
    /// </returns>
    public static bool IsStackedSeries(this ISeries series) => (series.SeriesProperties & (SeriesProperties.Stacked)) != 0;

    /// <summary>
    /// Determines whether is vertical series.
    /// </summary>
    /// <param name="series">The series.</param>
    /// <returns>
    ///   <c>true</c> if [is vertical series] [the specified series]; otherwise, <c>false</c>.
    /// </returns>
    public static bool IsVerticalSeries(this ISeries series) => (series.SeriesProperties & (SeriesProperties.PrimaryAxisVerticalOrientation)) != 0;

    /// <summary>
    /// Determines whether is horizontal series.
    /// </summary>
    /// <param name="series">The series.</param>
    /// <returns>
    ///   <c>true</c> if [is horizontal series] [the specified series]; otherwise, <c>false</c>.
    /// </returns>
    public static bool IsHorizontalSeries(this ISeries series) => (series.SeriesProperties & (SeriesProperties.PrimaryAxisHorizontalOrientation)) != 0;

    /// <summary>
    /// Determines whether is a financial series.
    /// </summary>
    /// <param name="series"></param>
    /// <returns></returns>
    public static bool IsFinancialSeries(this ISeries series) => (series.SeriesProperties & SeriesProperties.Financial) != 0;

    /// <summary>
    /// Determines whether is a pie series.
    /// </summary>
    /// <param name="series">The series.</param>
    public static bool IsPieSeries(this ISeries series) => (series.SeriesProperties & SeriesProperties.PieSeries) != 0;

    /// <summary>
    /// Determines whether is bar series.
    /// </summary>
    /// <param name="series">The series.</param>
    /// <returns>
    ///   <c>true</c> if [is bar series] [the specified series]; otherwise, <c>false</c>.
    /// </returns>
    public static bool HasVariableSvgGeometry(this ISeries series) =>
        (series.SeriesProperties & SeriesProperties.IsSVGPath) != 0;

    /// <summary>
    /// Calculates the finding strategy based on the series properties.
    /// </summary>
    /// <param name="seriesCollection">The series collection.</param>
    /// <returns></returns>
    public static FindingStrategy GetFindingStrategy(this IEnumerable<ISeries> seriesCollection)
    {
        var areAllX = true;
        var areAllY = true;

        foreach (var series in seriesCollection)
        {
            areAllX = areAllX && (series.SeriesProperties & SeriesProperties.PrefersXStrategyTooltips) != 0;
            areAllY = areAllY && (series.SeriesProperties & SeriesProperties.PrefersYStrategyTooltips) != 0;
        }

        return areAllX
            ? FindingStrategy.CompareOnlyXTakeClosest
            : (areAllY
                ? FindingStrategy.CompareOnlyYTakeClosest
                : FindingStrategy.CompareAllTakeClosest);
    }

    /// <summary>
    /// Finds the closest point to the specified location [in pixels].
    /// </summary>
    /// <param name="points">The points to look in to.</param>
    /// <param name="point">The location in pixels.</param>
    /// <returns></returns>
    public static ChartPoint<TModel, TVisual, TLabel>? FindClosestTo<TModel, TVisual, TLabel>(
        this IEnumerable<ChartPoint> points, LvcPoint point)
    {
        var closest = FindClosestTo(points, point);
        return closest is null
            ? null
            : new ChartPoint<TModel, TVisual, TLabel>(closest);
    }

    /// <summary>
    /// Finds the closest point to the specified location [in pixels].
    /// </summary>
    /// <param name="points">The points to look into.</param>
    /// <param name="point">The location in pixels.</param>
    /// <returns></returns>
    public static ChartPoint? FindClosestTo(this IEnumerable<ChartPoint> points, LvcPoint point)
    {
        var fp = new LvcPoint((float)point.X, (float)point.Y);

        return points.FindClosestTo(fp, FindingStrategy.CompareAll);
    }

    // on a tie the first point wins; CompareTo (not <) because it also orders NaN.
    private static ChartPoint? FindClosestTo(this IEnumerable<ChartPoint> points, LvcPoint location, FindingStrategy strategy)
    {
        ChartPoint? closest = null;
        var closestDistance = 0d;

        foreach (var point in points)
        {
            var distance = point.DistanceTo(location, strategy);
            if (closest is not null && distance.CompareTo(closestDistance) >= 0) continue;

            closest = point;
            closestDistance = distance;
        }

        return closest;
    }

    // Only the closest point, or nothing when there are no points; evaluated when it is enumerated.
    internal static IEnumerable<ChartPoint> TakeClosest(
        this IEnumerable<ChartPoint> points, LvcPoint location, FindingStrategy strategy)
    {
        var closest = points.FindClosestTo(location, strategy);
        if (closest is not null) yield return closest;
    }

    // The points that match the condition; evaluated when it is enumerated.
    internal static IEnumerable<ChartPoint> Matching(this IEnumerable<ChartPoint> points, Func<ChartPoint, bool> condition)
    {
        foreach (var point in points)
            if (condition(point)) yield return point;
    }

    /// <summary>
    /// Gets a scaler for the given axis with the measured bounds (the target, the final dimension of the chart).
    /// </summary>
    /// <param name="axis"></param>
    /// <param name="chart"></param>
    /// <returns></returns>
    public static Scaler GetNextScaler(this ICartesianAxis axis, CartesianChartEngine chart) =>
        axis.GetScaler(chart, chart.DrawMarginLocation, chart.DrawMarginSize);

    /// <summary>
    /// Gets a scaler that is built based on the dimensions of the chart at a given time, the scaler is built based on the
    /// animations that are happening in the chart at the moment this method is called.
    /// </summary>
    /// <param name="axis"></param>
    /// <param name="chart"></param>
    /// <returns></returns>
    public static Scaler GetActualScaler(this ICartesianAxis axis, CartesianChartEngine chart)
    {
        // returns an scaler with the "Motion bounds", which means the bounds but tracked by the motion canvas
        // clock, so this returns the bounds that are being animated at the moment this method is called.
        // DrawMarginLocation and DrawMarginSize are the actual chart size, so they are not completely accurate
        // but this should not be a big issue, since this normally has no big changes during the animations,
        // if necessary, implement motion properties to track the DrawMarginLocation and DrawMarginSize.

        return axis.GetScaler(
            chart,
            chart.DrawMarginLocation,
            chart.DrawMarginSize,
            new Bounds
            {
                Max = axis.MotionMaxLimit,
                Min = axis.MotionMinLimit
            });
    }

    internal static bool IsNullOrEmpty<T>(this IEnumerable<T>? source)
    {
        if (source is null) return true;
        foreach (var _ in source) return false;
        return true;
    }

    /// <summary>
    /// Returns an enumeration with only the first element.
    /// </summary>
    /// <typeparam name="T">The source type.</typeparam>
    /// <typeparam name="T1">The target type.</typeparam>
    /// <param name="source">The source enumeration.</param>
    /// <param name="predicate">The mapping predicate.</param>
    /// <returns></returns>
    public static IEnumerable<T1> SelectFirst<T, T1>(this IEnumerable<T> source, Func<T, T1> predicate)
    {
        foreach (var item in source)
        {
            yield return predicate(item);
            yield break;
        }
    }

    /// <summary>
    /// Gets the point for the given view.
    /// </summary>
    /// <param name="dictionary">The points dictionary.</param>
    /// <param name="view">The view.</param>
    /// <returns></returns>
    public static ChartPoint? GetPointForView(this Dictionary<IChartView, ChartPoint> dictionary, IChartView view) => dictionary.TryGetValue(view, out var point) ? point : null;

    /// <summary>
    /// Splits an enumerable of chartpoints by each null gap.
    /// </summary>
    /// <param name="points">The points.</param>
    /// <param name="onDeleteNullPoint">Called when a point was deleted.</param>
    /// <returns></returns>
    public static IEnumerable<IEnumerable<ChartPoint>> SplitByNullGaps(
        this IEnumerable<ChartPoint> points,
        Action<ChartPoint> onDeleteNullPoint)
    {
        using var builder = new GapsBuilder(points.GetEnumerator());
        while (!builder.Finished) yield return YieldReturnUntilNextNullChartPoint(builder, onDeleteNullPoint);
    }

    /// <summary>
    /// Builds a enumerator with the necessary data to build an Spline.
    /// </summary>
    /// <param name="source"></param>
    /// <returns></returns>
    internal static IEnumerable<SplineData> AsSplineData(this IEnumerable<ChartPoint> source)
    {
        using var e = source.Matching(x => !x.IsEmpty).GetEnumerator();

        if (!e.MoveNext()) yield break;
        var data = new SplineData(e.Current);

        if (!e.MoveNext())
        {
            data.IsNextEmpty = true;
            yield return data;
            yield break;
        }

        data.GoNext(e.Current);

        while (e.MoveNext())
        {
            yield return data;
            data.IsFirst = false;
            data.GoNext(e.Current);
        }

        data.IsFirst = false;
        yield return data;

        data.GoNext(data.Next);
        yield return data;
    }

    private static IEnumerable<ChartPoint> YieldReturnUntilNextNullChartPoint(
        GapsBuilder builder,
        Action<ChartPoint> onDeleteNullPoint)
    {
        while (builder.Enumerator.MoveNext())
        {
            if (builder.Enumerator.Current.IsEmpty)
            {
                var wasEmpty = builder.IsEmpty;
                builder.IsEmpty = true;
                onDeleteNullPoint(builder.Enumerator.Current);
                if (!wasEmpty) yield break; // if there are no points then do not return an empty enumerable...
            }
            else
            {
                yield return builder.Enumerator.Current;
                builder.IsEmpty = false;
            }
        }

        builder.Finished = true;
    }

    private class GapsBuilder(IEnumerator<ChartPoint> enumerator) : IDisposable
    {
        public IEnumerator<ChartPoint> Enumerator { get; } = enumerator;

        public bool IsEmpty { get; set; } = true;

        public bool Finished { get; set; } = false;

        public void Dispose() => Enumerator.Dispose();
    }

    internal class SplineData(ChartPoint start)
    {
        public ChartPoint Previous { get; set; } = start;

        public ChartPoint Current { get; set; } = start;

        public ChartPoint Next { get; set; } = start;

        public ChartPoint AfterNext { get; set; } = start;

        public bool IsFirst { get; set; } = true;
        public bool IsNextEmpty { get; set; }

        public void GoNext(ChartPoint point)
        {
            Previous = Current;
            Current = Next;
            Next = AfterNext;
            AfterNext = point;
        }
    }

    // A copy to iterate while the source changes.
    internal static T[] Snapshot<T>(this ICollection<T> source)
    {
        var copy = new T[source.Count];
        source.CopyTo(copy, 0);
        return copy;
    }
}
