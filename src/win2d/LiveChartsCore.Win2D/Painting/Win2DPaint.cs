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
using LiveChartsCore.Painting;
using LiveChartsCore.Win2D.Drawing;
using LiveChartsCore.Win2D.Painting.Effects;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Brushes;
using Microsoft.Graphics.Canvas.Geometry;
using Windows.UI.Text;

namespace LiveChartsCore.Win2D.Painting;

/// <summary>
/// The base Win2D paint: it builds a Win2D brush and stroke style and writes them into the
/// <see cref="Win2DDrawingContext"/>, the geometries draw with them.
/// </summary>
public abstract class Win2DPaint(float strokeThickness = 1f, float strokeMiter = 0f)
    : Paint(strokeThickness, strokeMiter)
{
    private ICanvasBrush? _brush;
    private CanvasDevice? _brushDevice;
    private CanvasStrokeStyle? _strokeStyle;
    private (float Width, CanvasCapStyle Cap, CanvasLineJoin Join, float Miter, float[]? Dash, float Offset) _strokeKey;

    /// <summary>Gets or sets the cap at the ends of open lines.</summary>
    public CanvasCapStyle StrokeCap { get; set; } = CanvasCapStyle.Flat;

    /// <summary>Gets or sets how the segments of a stroke join.</summary>
    public CanvasLineJoin StrokeJoin { get; set; } = CanvasLineJoin.Miter;

    /// <summary>Gets or sets the dash pattern, the lengths of the dashes and gaps in pixels, null draws a solid line.</summary>
    public float[]? DashArray { get; set; }

    /// <summary>Gets or sets where the dash pattern starts, in pixels.</summary>
    public float DashOffset { get; set; }

    /// <summary>Gets or sets the font family for text, null uses Segoe UI.</summary>
    public string? FontFamily { get; set; }

    /// <summary>Gets or sets the font weight for text.</summary>
    public FontWeight FontWeight { get; set; } = new(400);

    /// <summary>Gets or sets the font style for text.</summary>
    public FontStyle FontStyle { get; set; } = FontStyle.Normal;

    /// <summary>
    /// Gets or sets the font stretch (width) for text, condensed or expanded; the font family needs a face
    /// with that width, DirectWrite doesn't synthesize it.
    /// </summary>
    public FontStretch FontStretch { get; set; } = FontStretch.Normal;

    /// <summary>Gets or sets an effect applied to everything the paint draws, a shadow or a blur.</summary>
    public Win2DEffect? Effect { get; set; }

    /// <summary>Creates the brush for the given device, it is cached until the device changes.</summary>
    protected abstract ICanvasBrush CreateBrush(Win2DDrawingContext context);

    /// <summary>Whether the cached brush is out of date, for properties a brush fixes at creation.</summary>
    protected virtual bool NeedsNewBrush() => false;

    /// <summary>Updates the cached brush before a draw (color, gradient points).</summary>
    protected virtual void UpdateBrush(ICanvasBrush brush, Win2DDrawingContext context) { }

    /// <summary>Copies the properties of this paint to another paint.</summary>
    protected void CopyTo(Win2DPaint target)
    {
        target.PaintStyle = PaintStyle;
        target.IsAntialias = IsAntialias;
        target.StrokeThickness = StrokeThickness;
        target.StrokeMiter = StrokeMiter;
        target.StrokeCap = StrokeCap;
        target.StrokeJoin = StrokeJoin;
        target.DashArray = DashArray;
        target.DashOffset = DashOffset;
        target.FontFamily = FontFamily;
        target.FontWeight = FontWeight;
        target.FontStyle = FontStyle;
        target.FontStretch = FontStretch;
        target.Effect = Effect;
        target.ZIndex = ZIndex;
    }

    internal override void OnPaintStarted(DrawingContext drawingContext, IDrawnElement? drawnElement)
    {
        var context = (Win2DDrawingContext)drawingContext;
        var device = context.DrawingSession.Device;

        if (_brush is null || _brushDevice != device || NeedsNewBrush())
        {
            _brush?.Dispose();
            _brush = CreateBrush(context);
            _brushDevice = device;
        }

        UpdateBrush(_brush, context);
        _brush.Opacity = 1;

        // a per element paint strokes with the element thickness, as in SkiaSharp.
        var width = drawnElement?.StrokeThickness ?? StrokeThickness;

        context.ActiveBrush = _brush;
        context.ActiveStrokeWidth = width;
        context.ActiveStrokeStyle = GetStrokeStyle(width);
        context.ActiveWin2DPaint = this;
        context.DrawingSession.Antialiasing = IsAntialias
            ? CanvasAntialiasing.Antialiased
            : CanvasAntialiasing.Aliased;
    }

    internal override void OnPaintFinished(DrawingContext context, IDrawnElement? drawnElement) { }

    internal override void ApplyOpacityMask(DrawingContext context, float opacity, IDrawnElement? drawnElement)
    {
        if (_brush is not null) _brush.Opacity = opacity;
    }

    internal override void RestoreOpacityMask(DrawingContext context, float opacity, IDrawnElement? drawnElement)
    {
        if (_brush is not null) _brush.Opacity = 1;
    }

    internal override void DisposeTask()
    {
        _brush?.Dispose();
        _brush = null;
        _brushDevice = null;
        _strokeStyle?.Dispose();
        _strokeStyle = null;
    }

    private CanvasStrokeStyle GetStrokeStyle(float width)
    {
        var key = (width, StrokeCap, StrokeJoin, StrokeMiter, DashArray, DashOffset);
        if (_strokeStyle is not null && key == _strokeKey) return _strokeStyle;

        _strokeStyle?.Dispose();

        // Direct2D measures dashes in multiples of the stroke width, LiveCharts in pixels.
        var w = width > 0 ? width : 1;
        _strokeStyle = new CanvasStrokeStyle
        {
            StartCap = StrokeCap,
            EndCap = StrokeCap,
            DashCap = StrokeCap,
            LineJoin = StrokeJoin,
            MiterLimit = StrokeMiter > 0 ? StrokeMiter : 10,
            CustomDashStyle = DashArray?.Select(d => d / w).ToArray(),
            DashOffset = DashOffset / w
        };
        _strokeKey = key;

        return _strokeStyle;
    }
}
