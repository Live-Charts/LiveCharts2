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
using LiveChartsCore.Motion;
using LiveChartsCore.Painting;
using LiveChartsCore.Win2D.Painting;
using LiveChartsCore.Win2D.Painting.Effects;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Brushes;
using Microsoft.Graphics.Canvas.Effects;
using Microsoft.Graphics.Canvas.Geometry;
using Microsoft.Graphics.Canvas.Text;
using Windows.Foundation;
using Windows.UI;

namespace LiveChartsCore.Win2D.Drawing;

/// <summary>
/// The drawing context for Win2D, it wraps a <see cref="CanvasDrawingSession"/> for one frame.
/// </summary>
/// <remarks>
/// The active paint writes its state here (a brush, the stroke width and style, the font) and the
/// geometries read it to draw, so the paints do not know about the geometries and vice versa.
/// </remarks>
public class Win2DDrawingContext : DrawingContext
{
    private readonly Stack<(CanvasActiveLayer Layer, Rect Clip)> _layers = new();
    private readonly List<IDisposable> _frameResources = [];
    private Rect _clip;
    private CanvasSolidColorBrush? _colorBrush;

    /// <summary>
    /// Initializes a new instance of the <see cref="Win2DDrawingContext"/> class.
    /// </summary>
    /// <param name="motionCanvas">The motion canvas.</param>
    /// <param name="drawingSession">The drawing session.</param>
    /// <param name="size">The size of the surface, in device independent pixels.</param>
    /// <param name="background">The background, cleared at the start of the frame.</param>
    public Win2DDrawingContext(
        CoreMotionCanvas motionCanvas, CanvasDrawingSession drawingSession, Size size, Color background)
    {
        MotionCanvas = motionCanvas;
        DrawingSession = drawingSession;
        Background = background;
        _clip = new Rect(0, 0, size.Width, size.Height);
    }

    /// <summary>Gets the motion canvas.</summary>
    public CoreMotionCanvas MotionCanvas { get; }

    /// <summary>Gets the drawing session the geometries draw on.</summary>
    /// <remarks>It changes while an element with an effect draws, the element draws into a command list.</remarks>
    public CanvasDrawingSession DrawingSession { get; private set; }

    /// <summary>Gets the background.</summary>
    public Color Background { get; }

    /// <summary>Gets the bounds of the active clip, gradients are relative to it.</summary>
    public Rect ClipBounds => _clip;

    /// <summary>Gets or sets the brush of the active paint.</summary>
    public ICanvasBrush? ActiveBrush { get; set; }

    /// <summary>Gets or sets the stroke width of the active paint.</summary>
    public float ActiveStrokeWidth { get; set; } = 1f;

    /// <summary>Gets or sets the stroke style of the active paint.</summary>
    public CanvasStrokeStyle? ActiveStrokeStyle { get; set; }

    /// <summary>Gets or sets the Win2D paint that is drawing, null when the paint is not a Win2D paint.</summary>
    public Win2DPaint? ActiveWin2DPaint { get; set; }

    /// <summary>Whether the active paint strokes (true) or fills (false).</summary>
    public bool IsStroke =>
        ActiveLvcPaint is not null && ActiveLvcPaint.PaintStyle.HasFlag(PaintStyle.Stroke);

    /// <summary>Fills or strokes a geometry with the active paint.</summary>
    public void DrawGeometry(CanvasGeometry geometry)
    {
        if (ActiveBrush is null) return;

        if (IsStroke) DrawingSession.DrawGeometry(geometry, ActiveBrush, ActiveStrokeWidth, ActiveStrokeStyle);
        else DrawingSession.FillGeometry(geometry, ActiveBrush);
    }

    /// <summary>Fills or strokes a rectangle with the active paint.</summary>
    public void DrawRectangle(float x, float y, float width, float height)
    {
        if (ActiveBrush is null) return;
        var rect = Normalize(x, y, width, height);

        if (IsStroke) DrawingSession.DrawRectangle(rect, ActiveBrush, ActiveStrokeWidth, ActiveStrokeStyle);
        else DrawingSession.FillRectangle(rect, ActiveBrush);
    }

    /// <summary>Fills or strokes a rounded rectangle with the active paint.</summary>
    public void DrawRoundedRectangle(float x, float y, float width, float height, float rx, float ry)
    {
        if (ActiveBrush is null) return;
        var rect = Normalize(x, y, width, height);

        if (IsStroke) DrawingSession.DrawRoundedRectangle(rect, rx, ry, ActiveBrush, ActiveStrokeWidth, ActiveStrokeStyle);
        else DrawingSession.FillRoundedRectangle(rect, rx, ry, ActiveBrush);
    }

    // a negative width or height (a negative bar) flips the rectangle, as SKRect does.
    private static Rect Normalize(float x, float y, float width, float height)
    {
        if (width < 0) { x += width; width = -width; }
        if (height < 0) { y += height; height = -height; }
        return new Rect(x, y, width, height);
    }

    /// <summary>Fills or strokes an ellipse with the active paint.</summary>
    public void DrawEllipse(float cx, float cy, float rx, float ry)
    {
        if (ActiveBrush is null) return;

        if (IsStroke) DrawingSession.DrawEllipse(cx, cy, rx, ry, ActiveBrush, ActiveStrokeWidth, ActiveStrokeStyle);
        else DrawingSession.FillEllipse(cx, cy, rx, ry, ActiveBrush);
    }

    /// <summary>Draws a line with the active paint, lines ignore the paint style, as in SkiaSharp.</summary>
    public void DrawLine(float x, float y, float x1, float y1)
    {
        if (ActiveBrush is null) return;
        DrawingSession.DrawLine(x, y, x1, y1, ActiveBrush, ActiveStrokeWidth, ActiveStrokeStyle);
    }

    /// <summary>Creates a path, the caller fills it with <paramref name="build"/>, and draws it with the active paint.</summary>
    public void DrawPath(Action<PathWriter> build)
    {
        using var builder = new CanvasPathBuilder(DrawingSession);
        var writer = new PathWriter(builder);
        build(writer);
        writer.End(false);
        if (writer.IsEmpty) return;

        using var geometry = CanvasGeometry.CreatePath(builder);
        DrawGeometry(geometry);
    }

    /// <summary>
    /// Draws with the given color instead of the active brush, for geometries that carry their own
    /// color (heat maps, sankey links). An empty color keeps the active brush.
    /// </summary>
    public void DrawWithColor(LvcColor color, Action draw)
    {
        if (color == LvcColor.Empty || ActiveBrush is null)
        {
            draw();
            return;
        }

        if (_colorBrush is null || _colorBrush.Device != DrawingSession.Device)
        {
            _colorBrush = new CanvasSolidColorBrush(DrawingSession, color.AsWinColor());
            KeepUntilEndOfFrame(_colorBrush);
        }

        var previous = ActiveBrush;
        _colorBrush.Color = color.AsWinColor();
        _colorBrush.Opacity = previous.Opacity;
        ActiveBrush = _colorBrush;
        try { draw(); }
        finally { ActiveBrush = previous; }
    }

    /// <summary>Keeps a resource alive until the frame ends.</summary>
    internal void KeepUntilEndOfFrame(IDisposable disposable) => _frameResources.Add(disposable);

    /// <inheritdoc cref="DrawingContext.LogOnCanvas(string)"/>
    public override void LogOnCanvas(string log)
    {
        var lines = log.Split('`');
        DrawingSession.FillRectangle(10, 0, 400, 18 * lines.Length, Color.FromArgb(180, 0, 0, 0));
        using var format = new CanvasTextFormat { FontFamily = "Consolas", FontSize = 14 };
        for (var i = 0; i < lines.Length; i++)
            DrawingSession.DrawText(lines[i], 10, 2 + 18 * i, Color.FromArgb(255, 255, 255, 255), format);
    }

    internal override void OnBeginDraw() =>
        DrawingSession.Clear(Background);

    internal override void OnEndDraw()
    {
        while (_layers.Count > 0) _layers.Pop().Layer.Dispose();
        foreach (var resource in _frameResources) resource.Dispose();
        _frameResources.Clear();
    }

    internal override void OnBeginZone(CanvasZone zone)
    {
        if (zone.Clip == LvcRectangle.Empty) return;

        var c = zone.Clip;
        var clip = new Rect(c.X, c.Y, Math.Max(0, c.Width), Math.Max(0, c.Height));

        zone.StateId = _layers.Count;
        _layers.Push((DrawingSession.CreateLayer(1f, clip), _clip));
        _clip = clip;
    }

    internal override void OnEndZone(CanvasZone zone)
    {
        if (zone.Clip == LvcRectangle.Empty) return;

        while (_layers.Count > zone.StateId)
        {
            var (layer, previousClip) = _layers.Pop();
            layer.Dispose();
            _clip = previousClip;
        }
    }

    internal override void Draw(IDrawnElement drawable)
    {
        var opacity = ActiveOpacity;
        var element = (IDrawnElement<Win2DDrawingContext>)drawable;

        var session = DrawingSession;
        var originalTransform = session.Transform;
        if (element.HasTransform)
            session.Transform = BuildTransform(element) * originalTransform;

        if (ActiveLvcPaint is null)
        {
            // the element draws with its own paints, normally tooltips and legends.
            var elementFill = element.Fill;
            var elementStroke = element.Stroke;
            var elementPaint = element.Paint;

            if (elementFill is not null)
                DrawByPaint(elementFill, element, opacity);

            if (elementStroke is not null)
                DrawByPaint(elementStroke, element, opacity);

            // a label reports its Paint as its Fill too (#1902), draw that paint once.
            if (elementPaint is not null &&
                !ReferenceEquals(elementPaint, elementFill) &&
                !ReferenceEquals(elementPaint, elementStroke))
                DrawByPaint(elementPaint, element, opacity);
        }
        else
        {
            if (ActiveLvcPaint.PaintStyle.HasFlag(PaintStyle.Fill))
            {
                var elementFill = element.Fill;
                if (elementFill is null) DrawElement(element, opacity);
                else DrawByPaint(elementFill, element, opacity);
            }

            if (ActiveLvcPaint.PaintStyle.HasFlag(PaintStyle.Stroke))
            {
                var elementStroke = element.Stroke;
                if (elementStroke is null) DrawElement(element, opacity);
                else DrawByPaint(elementStroke, element, opacity);
            }
        }

        if (element.HasTransform)
            session.Transform = originalTransform;
    }

    internal override void SelectPaint(Paint paint)
    {
        ActiveLvcPaint = paint;
        paint.OnPaintStarted(this, null);
    }

    internal override void ClearPaintSelection(Paint paint)
    {
        paint.OnPaintFinished(this, null);
        ActiveLvcPaint = null!;
        ActiveBrush = null;
        ActiveWin2DPaint = null;
    }

    private void DrawByPaint(Paint paint, IDrawnElement<Win2DDrawingContext> element, float opacity)
    {
        var state = (ActiveBrush, ActiveStrokeWidth, ActiveStrokeStyle, ActiveWin2DPaint);
        var originalTask = ActiveLvcPaint;

        if (paint != MeasureTask.Instance)
        {
            ActiveLvcPaint = paint;
            // a per-element paint is not reset by the frame loop, see the SkiaSharp context.
            paint.IsValid = true;
            paint.OnPaintStarted(this, element);
        }

        DrawElement(element, opacity);

        if (paint != MeasureTask.Instance)
            element.IsValid = element.IsValid && paint.IsValid;

        paint.OnPaintFinished(this, element);

        (ActiveBrush, ActiveStrokeWidth, ActiveStrokeStyle, ActiveWin2DPaint) = state;
        ActiveLvcPaint = originalTask;

        if (paint != MeasureTask.Instance && paint.RemoveOnCompleted && paint.IsValid)
        {
            if (ReferenceEquals(element.Fill, paint)) element.Fill = null;
            else if (ReferenceEquals(element.Stroke, paint)) element.Stroke = null;
            else if (ReferenceEquals(element.Paint, paint)) element.Paint = null;
            paint.DisposeTask();
        }
    }

    private void DrawElement(IDrawnElement<Win2DDrawingContext> element, float opacity)
    {
        var hasGeometryOpacity = ActiveLvcPaint is not null && opacity < 1;

        // an effect from the paint (a shadow on a tooltip) or from the element (a hovered point).
        var paintEffect = ActiveWin2DPaint?.Effect;
        var elementShadow =
            ActiveLvcPaint is not null && element.DropShadow is { } s && s != LvcDropShadow.Empty
                ? s
                : null;

        if (hasGeometryOpacity)
            ActiveLvcPaint!.ApplyOpacityMask(this, opacity, element);

        if (paintEffect is null && elementShadow is null)
        {
            element.Draw(this);
        }
        else
        {
            var effect = elementShadow is null
                ? paintEffect!
                : new DropShadow(elementShadow.Dx, elementShadow.Dy, elementShadow.SigmaX, elementShadow.Color);
            DrawWithEffect(element, effect);
        }

        if (hasGeometryOpacity)
            ActiveLvcPaint!.RestoreOpacityMask(this, opacity, element);
    }

    // Win2D applies effects to images: the element draws into a command list, then the command
    // list is drawn through the effect, the layers and transform of the session still apply.
    private void DrawWithEffect(IDrawnElement<Win2DDrawingContext> element, Win2DEffect effect)
    {
        var session = DrawingSession;
        var commandList = new CanvasCommandList(session);
        KeepUntilEndOfFrame(commandList);

        using (var listSession = commandList.CreateDrawingSession())
        {
            listSession.Antialiasing = session.Antialiasing;
            DrawingSession = listSession;
            try { element.Draw(this); }
            finally { DrawingSession = session; }
        }

        effect.Draw(this, commandList);
    }

    // the same transform the SkiaSharp context builds, System.Numerics multiplies row vectors,
    // so the order is reversed: skew, scale, rotate, then translate.
    private static Matrix3x2 BuildTransform(IDrawnElement<Win2DDrawingContext> element)
    {
        var m = element.Measure();
        var o = element.TransformOrigin;
        var origin = new Vector2(element.X + m.Width * o.X, element.Y + m.Height * o.Y);

        var matrix = Matrix3x2.Identity;

        if (element.HasSkew)
        {
            var skew = element.SkewTransform;
            matrix *= Matrix3x2.CreateSkew(
                (float)(skew.X * Math.PI / 180), (float)(skew.Y * Math.PI / 180), origin);
        }

        if (element.HasScale)
        {
            var s = element.ScaleTransform;
            matrix *= Matrix3x2.CreateScale(s.X, s.Y, origin);
        }

        if (element.HasRotation)
            matrix *= Matrix3x2.CreateRotation((float)(element.RotateTransform * Math.PI / 180), origin);

        if (element.HasTranslate)
        {
            var t = element.TranslateTransform;
            matrix *= Matrix3x2.CreateTranslation(t.X, t.Y);
        }

        return matrix;
    }
}
