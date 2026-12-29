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

using System.Numerics;
using LiveChartsCore.Drawing;
using LiveChartsCore.DrawCommands.Painting;
using LiveChartsCore.DrawCommands.Painting.ImageFilters;
using LiveChartsCore.Motion;
using LiveChartsCore.Painting;

namespace LiveChartsCore.DrawCommands.Drawing;

/// <summary>
/// The context the geometries of this backend draw on: it writes commands.
/// </summary>
/// <param name="commands">The writer.</param>
/// <param name="background">The color of the background.</param>
public class CommandsDrawingContext(CommandsWriter commands, LvcColor background) : DrawingContext
{
    /// <summary>Gets the writer.</summary>
    public CommandsWriter Commands { get; } = commands;

    /// <summary>Gets the color of the background.</summary>
    public LvcColor Background { get; } = background;

    /// <summary>Gets or sets the paint of the element that is being drawn.</summary>
    public DrawStyle ActiveStyle { get; set; }

    /// <summary>Gets the writer, ready to draw a shape with the active paint.</summary>
    public CommandsWriter Shape()
    {
        Commands.UsePaint(ActiveStyle);
        return Commands;
    }

    /// <summary>Gets the active paint, with the color of an element when it has one.</summary>
    /// <param name="color">The color of the element.</param>
    public DrawStyle GetStyle(LvcColor color) =>
        color == LvcColor.Empty ? ActiveStyle : ActiveStyle with { Color = color };

    /// <inheritdoc cref="DrawingContext.LogOnCanvas(string)"/>
    public override void LogOnCanvas(string log) { }

    internal override void OnBeginDraw() => Commands.Clear(Background);

    internal override void OnEndDraw() { }

    internal override void OnBeginZone(CanvasZone zone)
    {
        if (zone.Clip == LvcRectangle.Empty) return;
        Commands.Save();
        Commands.Clip(zone.Clip);
    }

    internal override void OnEndZone(CanvasZone zone)
    {
        if (zone.Clip == LvcRectangle.Empty) return;
        Commands.Restore();
    }

    internal override void Draw(IDrawnElement drawable)
    {
        var opacity = ActiveOpacity;
        var element = (IDrawnElement<CommandsDrawingContext>)drawable;
        var hasTransform = element.HasTransform;

        if (hasTransform)
        {
            Commands.Save();
            Commands.Transform(GetTransform(element));
        }

        if (ActiveLvcPaint is null)
        {
            // the element has its own paints, a label reports the same one as its fill and as its paint
            var (fill, stroke, paint) = (element.Fill, element.Stroke, element.Paint);
            if (fill is not null) DrawByPaint(fill, element, opacity);
            if (stroke is not null) DrawByPaint(stroke, element, opacity);
            if (paint is not null && paint != fill && paint != stroke) DrawByPaint(paint, element, opacity);
        }
        else
        {
            if (ActiveLvcPaint.PaintStyle.HasFlag(PaintStyle.Fill)) DrawByActivePaint(element.Fill, element, opacity);
            if (ActiveLvcPaint.PaintStyle.HasFlag(PaintStyle.Stroke)) DrawByActivePaint(element.Stroke, element, opacity);
        }

        if (hasTransform) Commands.Restore();
    }

    internal override void SelectPaint(Paint paint)
    {
        ActiveLvcPaint = paint;
        paint.OnPaintStarted(this, null);
    }

    internal override void ClearPaintSelection(Paint paint)
    {
        paint.OnPaintFinished(this, null);
        ActiveLvcPaint = null;
    }

    private void DrawByActivePaint(Paint? ownPaint, IDrawnElement<CommandsDrawingContext> element, float opacity)
    {
        if (ownPaint is null) DrawElement(element, opacity);
        else DrawByPaint(ownPaint, element, opacity);
    }

    private void DrawByPaint(Paint paint, IDrawnElement<CommandsDrawingContext> element, float opacity)
    {
        var (style, active) = (ActiveStyle, ActiveLvcPaint);
        var isMeasure = paint == MeasureTask.Instance;

        if (!isMeasure)
        {
            // only this method sees a paint of an element: its transitions keep the canvas drawing
            ActiveLvcPaint = paint;
            paint.IsValid = true;
            paint.OnPaintStarted(this, element);
        }

        DrawElement(element, opacity);

        if (!isMeasure) element.IsValid = element.IsValid && paint.IsValid;
        paint.OnPaintFinished(this, element);
        (ActiveStyle, ActiveLvcPaint) = (style, active);

        if (isMeasure || !paint.RemoveOnCompleted || !paint.IsValid) return;
        if (element.Fill == paint) element.Fill = null;
        else if (element.Stroke == paint) element.Stroke = null;
        else if (element.Paint == paint) element.Paint = null;
    }

    private void DrawElement(IDrawnElement<CommandsDrawingContext> element, float opacity)
    {
        var paint = opacity < 1 ? ActiveLvcPaint : null;
        paint?.ApplyOpacityMask(this, opacity, element);

        var filter = ActiveStyle.ImageFilter;
        var shadow = ActiveLvcPaint is null ? null : element.DropShadow;
        if (shadow is not null && shadow != LvcDropShadow.Empty)
            ActiveStyle = ActiveStyle with { ImageFilter = GetShadow(shadow, filter as DropShadow) };

        element.Draw(this);

        ActiveStyle = ActiveStyle with { ImageFilter = filter };
        paint?.RestoreOpacityMask(this, opacity, element);
    }

    // The shadow of an element grows from the one of its paint, when both have one, and it comes back to it.
    private static DropShadow GetShadow(LvcDropShadow shadow, DropShadow? paintShadow) => paintShadow is null
        ? new(shadow.Dx, shadow.Dy, shadow.SigmaX, shadow.SigmaY, shadow.Color)
        : new(
            paintShadow.Dx, paintShadow.Dy, Math.Max(shadow.SigmaX, paintShadow.SigmaX),
            Math.Max(shadow.SigmaY, paintShadow.SigmaY), paintShadow.Color);

    private static Matrix3x2 GetTransform(IDrawnElement element)
    {
        var size = element.Measure();
        var o = element.TransformOrigin;
        var origin = new Vector2(element.X + size.Width * o.X, element.Y + size.Height * o.Y);
        var matrix = Matrix3x2.Identity;

        if (element.HasSkew)
        {
            const float toRadians = MathF.PI / 180;
            var skew = element.SkewTransform;
            matrix *= Matrix3x2.CreateSkew(skew.X * toRadians, skew.Y * toRadians, origin);
        }

        if (element.HasScale)
        {
            var scale = element.ScaleTransform;
            matrix *= Matrix3x2.CreateScale(scale.X, scale.Y, origin);
        }

        if (element.HasRotation)
            matrix *= Matrix3x2.CreateRotation(element.RotateTransform * MathF.PI / 180, origin);

        if (element.HasTranslate)
        {
            var translate = element.TranslateTransform;
            matrix *= Matrix3x2.CreateTranslation(translate.X, translate.Y);
        }

        return matrix;
    }
}
