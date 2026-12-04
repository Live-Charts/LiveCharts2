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
using LiveChartsCore.Win2D.Painting;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Text;
using Windows.UI.Text;

namespace LiveChartsCore.Win2D.Drawing.Geometries;

/// <summary>
/// A label drawn with DirectWrite. The layout is cached until the text, size, width or font changes,
/// DirectWrite shapes the text (ligatures, right to left, emoji) and falls back to other fonts.
/// </summary>
public class LabelGeometry : BaseLabelGeometry, IDrawnElement<Win2DDrawingContext>
{
    private const string DefaultFontFamily = "Segoe UI";

    private (string Text, float Size, float MaxWidth, string Font, FontWeight Weight, FontStyle Style, FontStretch Stretch, Align Lines) _key;
    private CanvasTextLayout? _layout;
    private CanvasDevice? _layoutDevice;

    /// <inheritdoc cref="IDrawnElement{TDrawingContext}.Draw(TDrawingContext)" />
    public virtual void Draw(Win2DDrawingContext context)
    {
        if (string.IsNullOrEmpty(Text) || context.ActiveBrush is null) return;

        var layout = GetLayout(context.DrawingSession.Device, context.ActiveWin2DPaint ?? Paint as Win2DPaint);
        var size = GetBoxSize(layout);

        var left = X + GetRelative(HorizontalAlign, size.Width);
        var top = Y + GetRelative(VerticalAlign, size.Height);

        var opacity = Opacity * context.ActiveOpacity;

        if (Background != LvcColor.Empty)
        {
            var bg = Background;
            context.DrawingSession.FillRectangle(
                left, top, size.Width, size.Height,
                new LvcColor(bg.R, bg.G, bg.B, (byte)(bg.A * opacity)).AsWinColor());
        }

        var brush = context.ActiveBrush;
        var brushOpacity = brush.Opacity;
        if (Opacity < 1) brush.Opacity = brushOpacity * Opacity;

        // the layout bounds can start before 0 (overhangs), draw so the box starts at the padding.
        var b = layout.LayoutBounds;
        context.DrawingSession.DrawTextLayout(
            layout,
            left + Padding.Left - (float)b.X,
            top + Padding.Top - (float)b.Y,
            brush);

        brush.Opacity = brushOpacity;
    }

    /// <inheritdoc cref="DrawnGeometry.Measure()" />
    public override LvcSize Measure()
    {
        if (string.IsNullOrEmpty(Text)) return new(0, 0);

        var layout = GetLayout(LiveChartsWin2D.SharedDevice, Paint as Win2DPaint);
        return GetBoxSize(layout).GetRotatedSize(RotateTransform);
    }

    internal override void OnDisposed()
    {
        base.OnDisposed();
        _layout?.Dispose();
        _layout = null;
    }

    private LvcSize GetBoxSize(CanvasTextLayout layout)
    {
        var b = layout.LayoutBounds;
        return new(
            (float)b.Width + Padding.Left + Padding.Right,
            (float)b.Height + Padding.Top + Padding.Bottom);
    }

    private static float GetRelative(Align align, float size) =>
        align switch
        {
            Align.Middle => -size / 2f,
            Align.End => -size,
            _ => 0
        };

    private CanvasTextLayout GetLayout(CanvasDevice device, Win2DPaint? paint)
    {
        var font = paint?.FontFamily ?? DefaultFontFamily;
        var weight = paint?.FontWeight ?? new FontWeight(400);
        var style = paint?.FontStyle ?? FontStyle.Normal;
        var stretch = paint?.FontStretch ?? FontStretch.Normal;
        var key = (Text, TextSize, MaxWidth, font, weight, style, stretch, LinesAlignment);

        // a layout belongs to a device, a lost device brings a new one.
        if (_layout is not null && key == _key && _layoutDevice == device)
            return _layout;

        _layout?.Dispose();

        var wraps = MaxWidth < float.MaxValue;
        using var format = new CanvasTextFormat
        {
            FontFamily = font,
            FontSize = TextSize > 0 ? TextSize : 1,
            FontWeight = weight,
            FontStyle = style,
            FontStretch = stretch,
            WordWrapping = wraps ? CanvasWordWrapping.Wrap : CanvasWordWrapping.NoWrap,
            Direction = LiveCharts.DefaultSettings.IsRightToLeft
                ? CanvasTextDirection.RightToLeftThenTopToBottom
                : CanvasTextDirection.LeftToRightThenTopToBottom,
            HorizontalAlignment = LinesAlignment switch
            {
                Align.Middle => CanvasHorizontalAlignment.Center,
                Align.End => CanvasHorizontalAlignment.Right,
                _ => CanvasHorizontalAlignment.Left
            }
        };

        var width = wraps ? Math.Max(0, MaxWidth - Padding.Left - Padding.Right) : 0;
        _layout = new CanvasTextLayout(device, Text, format, width, 0);
        _layoutDevice = device;
        _key = key;

        return _layout;
    }
}
