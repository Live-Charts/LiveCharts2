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
using LiveChartsCore.Drawing;
using LiveChartsCore.Kernel.Sketches;
using LiveChartsCore.Measure;

namespace LiveChartsCore.Kernel.Drawing;

/// <summary>
/// The hover area of a point drawn as a marker (lines, step lines, scatter and polar lines).
/// The pointer is matched as in <see cref="RectangleHoverArea"/>, but the tooltip points at the
/// edge of the marker as it looks while hovered: its stroke and the hover scale included.
/// </summary>
internal sealed class MarkerHoverArea : RectangleHoverArea
{
    /// <summary>
    /// Gets or sets the center of the marker.
    /// </summary>
    public LvcPoint Center { get; set; }

    /// <summary>
    /// Gets or sets the horizontal distance from the center to the outer edge of the hovered marker.
    /// </summary>
    public float RadiusX { get; set; }

    /// <summary>
    /// Gets or sets the vertical distance from the center to the outer edge of the hovered marker.
    /// </summary>
    public float RadiusY { get; set; }

    /// <summary>
    /// Sets the marker the tooltip points at.
    /// </summary>
    /// <param name="scale">The scale of the hovered marker, see <see cref="GetHoverScale(ISeries)"/>.</param>
    /// <param name="x">The center x.</param>
    /// <param name="y">The center y.</param>
    /// <param name="width">The width of the marker.</param>
    /// <param name="height">The height of the marker.</param>
    /// <param name="strokeThickness">The thickness of the marker's stroke, half of it is drawn outside.</param>
    /// <returns>The current instance.</returns>
    public MarkerHoverArea SetMarker(
        LvcPoint scale, float x, float y, float width, float height, float strokeThickness)
    {
        // a marker without size is not drawn, the tooltip points at the point itself.
        Center = new LvcPoint(x, y);
        RadiusX = width == 0 ? 0 : (Math.Abs(width) + strokeThickness) * 0.5f * scale.X;
        RadiusY = height == 0 ? 0 : (Math.Abs(height) + strokeThickness) * 0.5f * scale.Y;

        return this;
    }

    /// <inheritdoc cref="HoverArea.SuggestTooltipPlacement(TooltipPlacementContext, LvcSize)"/>
    public override void SuggestTooltipPlacement(TooltipPlacementContext ctx, LvcSize tooltipSize)
    {
        var top = Center.Y - RadiusY;
        var bottom = Center.Y + RadiusY;
        var left = Center.X - RadiusX;
        var right = Center.X + RadiusX;

        // the same rules as a rectangle, but every side points at its own edge of the marker,
        // a rectangle points every side at a single location.
        ctx.AreAllLessThanPivot = LessThanPivot && ctx.AreAllLessThanPivot;
        if (top < ctx.MarkersTop) ctx.MarkersTop = top;
        if (bottom > ctx.MarkersBottom) ctx.MarkersBottom = bottom;

        if (top < ctx.MostTop) ctx.MostTop = top;
        if (bottom > ctx.MostBottom) ctx.MostBottom = bottom;
        if (right > ctx.MostRight) ctx.MostRight = right;
        if (left < ctx.MostLeft) ctx.MostLeft = left;

        // in auto mode a point under the pivot shows the tooltip below the marker.
        var autoY = LessThanPivot ? bottom + tooltipSize.Height : top;

        if (top < ctx.MostAutoTop)
        {
            ctx.MostAutoTop = autoY;
            ctx.AutoPopPupPlacement = ctx.AreAllLessThanPivot ? PopUpPlacement.Bottom : PopUpPlacement.Top;
        }
        if (bottom > ctx.MostAutoBottom)
        {
            ctx.MostAutoBottom = autoY;
            ctx.AutoPopPupPlacement = ctx.AreAllLessThanPivot ? PopUpPlacement.Bottom : PopUpPlacement.Top;
        }
    }

    /// <summary>
    /// Gets the scale the series' "Hover" state gives its markers, (1, 1) when it has none: two dictionary lookups,
    /// a series reads it once per measure instead of once per point.
    /// </summary>
    internal static LvcPoint GetHoverScale(ISeries series)
    {
        if (!series.VisualStates.TryGetValue("Hover", out var hover) ||
            !hover.TryGetValue("ScaleTransform", out var setter) ||
            setter.Value is not LvcPoint scale)
            return new LvcPoint(1, 1);

        return new LvcPoint(Math.Abs(scale.X), Math.Abs(scale.Y));
    }
}
