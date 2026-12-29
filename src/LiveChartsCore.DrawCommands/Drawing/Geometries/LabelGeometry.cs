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
using LiveChartsCore.DrawCommands.Painting;

namespace LiveChartsCore.DrawCommands.Drawing.Geometries;

/// <summary>
/// Defines a label geometry.
/// </summary>
public class LabelGeometry : BaseLabelGeometry, IDrawnElement<CommandsDrawingContext>
{
    private (string, float, Padding, float, string?, int, int) _key;
    private TextLayout? _layout;

    /// <inheritdoc cref="IDrawnElement{TDrawingContext}.Draw(TDrawingContext)" />
    public virtual void Draw(CommandsDrawingContext context)
    {
        var layout = GetLayout();
        var size = layout.Size;
        var x = X - GetOffset(HorizontalAlign, size.Width);
        var y = Y - GetOffset(VerticalAlign, size.Height);

        if (Background != LvcColor.Empty)
        {
            var color = Background;
            var alpha = (byte)(color.A * Opacity * context.ActiveOpacity);
            context.Commands.UsePaint(new(false, new(color.R, color.G, color.B, alpha), 0, StrokeCap.Butt, StrokeJoin.Miter, 4, false));
            context.Commands.Rectangle(x, y, size.Width, size.Height);
        }

        if (layout.Words.Count == 0) return;
        var contentWidth = size.Width - Padding.Left - Padding.Right;

        foreach (var word in layout.Words)
        {
            var lineOffset = GetOffset(
                layout.IsRightToLeft ? Align.End : LinesAlignment, contentWidth - layout.LineWidths[word.Line]);

            // whole pixels, the text is sharper
            context.Shape().Text(
                word.Text, (int)(x + word.X + lineOffset), (int)(y + word.Y), layout.Font, word.Advances, word.IsRightToLeft);
        }
    }

    /// <inheritdoc cref="DrawnGeometry.Measure()" />
    public override LvcSize Measure() => GetLayout().Size.GetRotatedSize(RotateTransform);

    private TextLayout GetLayout()
    {
        var paint = (CommandsPaint?)Paint ?? throw new Exception(
            $"A paint is required to measure a label, please set the {nameof(Paint)} property with the paint that is drawing the label.");

        var key = (Text, TextSize, Padding, MaxWidth, paint.FontFamily, paint.FontWeight, paint.FontSlant);
        if (_layout is not null && _key == key) return _layout;

        _key = key;
        return _layout = TextLayout.Get(Text, paint, TextSize, Padding, MaxWidth);
    }

    private static float GetOffset(Align align, float length) => align switch
    {
        Align.Middle => length * 0.5f,
        Align.End => length,
        _ => 0f,
    };
}
