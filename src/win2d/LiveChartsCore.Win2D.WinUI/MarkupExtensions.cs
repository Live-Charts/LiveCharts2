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
using LiveChartsCore.Kernel.Sketches;
using LiveChartsCore.Painting;
using LiveChartsCore.Win2D.Painting;
using LiveChartsCore.Win2D.Painting.Effects;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Geometry;
using Microsoft.UI.Xaml.Markup;
using Windows.UI.Text;

namespace LiveChartsCore.Win2D.WinUI;

// The XAML markup extensions of the Win2D backend. The names of the common ones match the SkiaSharp
// package ({lvc:SolidColorPaint Color='#f00', StrokeWidth=2}, {lvc:Padding Value='4'}), so most XAML
// works with both, the rest use the Win2D vocabulary (CanvasCapStyle, CanvasEdgeBehavior, effects).

/// <summary>The base markup extension.</summary>
public abstract class BaseExtension : MarkupExtension
{
    /// <inheritdoc />
    protected override object ProvideValue(Microsoft.UI.Xaml.IXamlServiceProvider serviceProvider) =>
        OnValueRequested(serviceProvider);

    /// <summary>Called when the value is requested.</summary>
    protected abstract object OnValueRequested(object serviceProvider);
}

/// <summary>The base markup extension for paints.</summary>
public abstract class BasePaintExtension : BaseExtension
{
    /// <summary>Gets or sets whether the edges are antialiased.</summary>
    public bool IsAntialias { get; set; } = true;

    /// <summary>Gets or sets the stroke width.</summary>
    public double StrokeWidth { get; set; } = 1f;

    /// <summary>Gets or sets the cap at the ends of open lines.</summary>
    public CanvasCapStyle StrokeCap { get; set; } = CanvasCapStyle.Flat;

    /// <summary>Gets or sets how the segments of a stroke join.</summary>
    public CanvasLineJoin StrokeJoin { get; set; } = CanvasLineJoin.Miter;

    /// <summary>Gets or sets the miter limit.</summary>
    public double StrokeMiter { get; set; }

    /// <summary>Gets or sets the dash pattern in pixels, "4,2" draws 4 pixels and skips 2.</summary>
    public string? DashArray { get; set; }

    /// <summary>Gets or sets where the dash pattern starts, in pixels.</summary>
    public double DashOffset { get; set; }

    /// <summary>Gets or sets an effect, see <see cref="DropShadowEffectExtension"/> and <see cref="BlurEffectExtension"/>.</summary>
    public Win2DEffect? Effect { get; set; }

    /// <summary>Gets or sets the font family for text.</summary>
    public string? FontFamily { get; set; }

    /// <summary>Gets or sets the font weight for text, a name (Bold, SemiBold) or a number from 1 to 999.</summary>
    public string? FontWeight { get; set; }

    /// <summary>Gets or sets the font style for text.</summary>
    public FontStyle FontStyle { get; set; } = FontStyle.Normal;

    /// <summary>Gets or sets the font stretch (width) for text, condensed or expanded.</summary>
    public FontStretch FontStretch { get; set; } = FontStretch.Normal;

    /// <summary>Copies the properties of the extension to the paint.</summary>
    protected void MapProperties(Win2DPaint paint)
    {
        paint.IsAntialias = IsAntialias;
        paint.StrokeThickness = (float)StrokeWidth;
        paint.StrokeCap = StrokeCap;
        paint.StrokeJoin = StrokeJoin;
        paint.StrokeMiter = (float)StrokeMiter;
        paint.DashArray = DashArray is null ? null : Parsers.Floats(DashArray);
        paint.DashOffset = (float)DashOffset;
        paint.Effect = Effect;
        paint.FontFamily = FontFamily;
        paint.FontStyle = FontStyle;
        paint.FontStretch = FontStretch;
        if (FontWeight is not null) paint.FontWeight = ParseWeight(FontWeight);
    }

    /// <summary>Parses a list of colors separated by commas.</summary>
    protected static LvcColor[] ParseColors(string? colors) =>
        colors is null
            ? []
            : [.. colors.Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(c => LvcColor.TryParse(c.Trim(), out var color) ? color : new LvcColor(0, 0, 0, 0))];

    /// <summary>Parses a point, or returns the default.</summary>
    protected static LvcPoint ParsePoint(string? point, LvcPoint @default) =>
        string.IsNullOrWhiteSpace(point) ? @default : Parsers.Point(point!);

    private static FontWeight ParseWeight(string weight) =>
        ushort.TryParse(weight, out var value)
            ? new FontWeight(value)
            : weight.ToLowerInvariant() switch
            {
                "thin" => new FontWeight(100),
                "extralight" or "ultralight" => new FontWeight(200),
                "light" => new FontWeight(300),
                "semilight" => new FontWeight(350),
                "medium" => new FontWeight(500),
                "semibold" or "demibold" => new FontWeight(600),
                "bold" => new FontWeight(700),
                "extrabold" or "ultrabold" => new FontWeight(800),
                "black" or "heavy" => new FontWeight(900),
                "extrablack" or "ultrablack" => new FontWeight(950),
                _ => new FontWeight(400)
            };
}

/// <summary>Creates a <see cref="SolidColorPaint"/>.</summary>
public class SolidColorPaintExtension : BasePaintExtension
{
    /// <summary>Gets or sets the color, as hexadecimal (#rgb, #argb, #rrggbb or #aarrggbb).</summary>
    public string? Color { get; set; } = "#00000000";

    /// <inheritdoc />
    protected override object OnValueRequested(object serviceProvider)
    {
        var paint = new SolidColorPaint(
            LvcColor.TryParse(Color ?? string.Empty, out var color) ? color : new LvcColor(0, 0, 0, 0));
        MapProperties(paint);
        return paint;
    }
}

/// <summary>Creates a <see cref="LinearGradientPaint"/>.</summary>
public class LinearGradientPaintExtension : BasePaintExtension
{
    /// <summary>Gets or sets the colors, hexadecimal values separated by commas.</summary>
    public string? Colors { get; set; } = "#00000000";

    /// <summary>Gets or sets the start point, relative to the drawn area ("0,0.5").</summary>
    public string? StartPoint { get; set; }

    /// <summary>Gets or sets the end point, relative to the drawn area ("1,0.5").</summary>
    public string? EndPoint { get; set; }

    /// <summary>Gets or sets the position of each color, from 0 to 1, separated by commas.</summary>
    public string? ColorPositions { get; set; }

    /// <summary>Gets or sets what the gradient does beyond its end points.</summary>
    public CanvasEdgeBehavior EdgeBehavior { get; set; } = CanvasEdgeBehavior.Clamp;

    /// <inheritdoc />
    protected override object OnValueRequested(object serviceProvider)
    {
        var colors = ParseColors(Colors);
        if (colors.Length == 0) colors = [new(0, 0, 0, 0), new(0, 0, 0, 0)];

        var paint = new LinearGradientPaint(
            colors,
            ParsePoint(StartPoint, LinearGradientPaint.DefaultStartPoint),
            ParsePoint(EndPoint, LinearGradientPaint.DefaultEndPoint),
            ColorPositions is null ? null : Parsers.Floats(ColorPositions),
            EdgeBehavior);
        MapProperties(paint);
        return paint;
    }
}

/// <summary>Creates a <see cref="RadialGradientPaint"/>.</summary>
public class RadialGradientPaintExtension : BasePaintExtension
{
    /// <summary>Gets or sets the colors, hexadecimal values separated by commas, from the center out.</summary>
    public string? Colors { get; set; } = "#00000000";

    /// <summary>Gets or sets the center, relative to the drawn area ("0.5,0.5").</summary>
    public string? Center { get; set; }

    /// <summary>Gets or sets the radius, relative to the smaller side of the drawn area.</summary>
    public double Radius { get; set; } = 0.5f;

    /// <summary>Gets or sets the position of each color, from 0 to 1, separated by commas.</summary>
    public string? ColorPositions { get; set; }

    /// <summary>Gets or sets what the gradient does beyond its radius.</summary>
    public CanvasEdgeBehavior EdgeBehavior { get; set; } = CanvasEdgeBehavior.Clamp;

    /// <inheritdoc />
    protected override object OnValueRequested(object serviceProvider)
    {
        var colors = ParseColors(Colors);
        if (colors.Length == 0) colors = [new(0, 0, 0, 0), new(0, 0, 0, 0)];

        var paint = new RadialGradientPaint(
            colors,
            ParsePoint(Center, new LvcPoint(0.5f, 0.5f)),
            (float)Radius,
            ColorPositions is null ? null : Parsers.Floats(ColorPositions),
            EdgeBehavior);
        MapProperties(paint);
        return paint;
    }
}

/// <summary>Creates a <see cref="DropShadow"/> effect for a paint: "dx,dy,blur,color".</summary>
public class DropShadowEffectExtension : BaseExtension
{
    /// <summary>Gets or sets the shadow, "dx,dy,blur,#color".</summary>
    public string Value { get; set; } = "2,2,6,#64000000";

    /// <inheritdoc />
    protected override object OnValueRequested(object serviceProvider)
    {
        var split = Value.Split(',');
        float F(int i) => i < split.Length && float.TryParse(split[i], out var v) ? v : 0;
        var color = split.Length > 3 && LvcColor.TryParse(split[3].Trim(), out var c) ? c : new LvcColor(0, 0, 0, 100);
        return new DropShadow(F(0), F(1), F(2), color);
    }
}

/// <summary>Creates a <see cref="Blur"/> effect for a paint.</summary>
public class BlurEffectExtension : BaseExtension
{
    /// <summary>Gets or sets the amount of blur, in pixels.</summary>
    public double Amount { get; set; } = 2;

    /// <inheritdoc />
    protected override object OnValueRequested(object serviceProvider) => new Blur((float)Amount);
}

/// <summary>Creates a draw margin frame.</summary>
public class FrameExtension : BaseExtension
{
    /// <summary>Gets or sets the fill.</summary>
    public Paint? Fill { get; set; }

    /// <summary>Gets or sets the stroke.</summary>
    public Paint? Stroke { get; set; }

    /// <inheritdoc />
    protected override object OnValueRequested(object serviceProvider) =>
        new DrawMarginFrame { Fill = Fill, Stroke = Stroke };
}

/// <summary>Takes one axis of a shared pair.</summary>
public class FromSharedAxesExtension : BaseExtension
{
    /// <summary>Gets or sets the pair.</summary>
    public SharedAxesPair? AxesPair { get; set; }

    /// <summary>Gets or sets which element of the pair.</summary>
    public PairElement Element { get; set; }

    /// <inheritdoc />
    protected override object OnValueRequested(object serviceProvider)
    {
        if (AxesPair is null || AxesPair.First is null || AxesPair.Second is null)
            return Array.Empty<ICartesianAxis>();

        return Element switch
        {
            PairElement.First => [AxesPair.First],
            PairElement.Second => [AxesPair.Second],
            _ => Array.Empty<ICartesianAxis>()
        };
    }

    /// <summary>The element of the pair.</summary>
    public enum PairElement
    {
        /// <summary>The first axis.</summary>
        First,

        /// <summary>The second axis.</summary>
        Second
    }
}

/// <summary>Creates the shadow of a drawn element (a hovered point): "dx,dy,sigmaX,sigmaY,color".</summary>
public class ShadowExtension : BaseExtension
{
    /// <summary>Gets or sets the shadow.</summary>
    public string Value { get; set; } = "0,0,4,4,#000";

    /// <inheritdoc />
    protected override object OnValueRequested(object serviceProvider)
    {
        float dx = 0, dy = 0, sx = 0, sy = 0;
        var colorText = "#000";
        var split = Value.Split(',');
        float F(int i) => float.TryParse(split[i], out var v) ? v : 0;

        switch (split.Length)
        {
            case 5: dx = F(0); dy = F(1); sx = F(2); sy = F(3); colorText = split[4]; break;
            case 4: dx = F(0); dy = F(1); sx = sy = F(2); colorText = split[3]; break;
            case 3: dx = dy = F(0); sx = sy = F(1); colorText = split[2]; break;
            case 2: dx = dy = F(0); sx = sy = F(1); colorText = "#555"; break;
            default: break;
        }

        if (!LvcColor.TryParse(colorText, out var color)) color = new(0, 0, 0);
        return new LvcDropShadow(dx, dy, sx, sy, color);
    }
}

/// <summary>Creates a padding: "4", "4,8" or "1,2,3,4".</summary>
public class PaddingExtension : BaseExtension
{
    /// <summary>Gets or sets the value.</summary>
    public string Value { get; set; } = "0,0";

    /// <inheritdoc />
    protected override object OnValueRequested(object serviceProvider) => Parsers.Padding(Value);
}

/// <summary>Creates a margin: "4", "4,8" or "1,2,3,4".</summary>
public class MarginExtension : BaseExtension
{
    /// <summary>Gets or sets the value.</summary>
    public string Value { get; set; } = "0,0";

    /// <inheritdoc />
    protected override object OnValueRequested(object serviceProvider) => Parsers.Margin(Value);
}

/// <summary>Creates a point: "x,y".</summary>
public class PointExtension : BaseExtension
{
    /// <summary>Gets or sets the value.</summary>
    public string Value { get; set; } = "0,0";

    /// <inheritdoc />
    protected override object OnValueRequested(object serviceProvider) => Parsers.Point(Value);
}

/// <summary>Creates an array of colors, hexadecimal values separated by commas.</summary>
public class ColorArrayExtension : BaseExtension
{
    /// <summary>Gets or sets the colors.</summary>
    public string Values { get; set; } = "#000";

    /// <inheritdoc />
    protected override object OnValueRequested(object serviceProvider) =>
        Values.Split(',').Select(c => LvcColor.TryParse(c.Trim(), out var color) ? color : new LvcColor(0, 0, 0, 0)).ToArray();
}

/// <summary>Creates a color from hexadecimal.</summary>
public class ColorExtension : BaseExtension
{
    /// <summary>Gets or sets the color.</summary>
    public string Hex { get; set; } = "#00000000";

    /// <inheritdoc />
    protected override object OnValueRequested(object serviceProvider)
    {
        LvcColor? response = LvcColor.TryParse(Hex, out var c) ? c : null;
        return response!;
    }
}

/// <summary>Creates a float.</summary>
public class FloatExtension : BaseExtension
{
    /// <summary>Gets or sets the value.</summary>
    public string Value { get; set; } = "0";

    /// <inheritdoc />
    protected override object OnValueRequested(object serviceProvider) =>
        float.TryParse(Value, out var value) ? value : 0f;
}

/// <summary>Creates a list of numbers from text, WinUI has no type converter for it.</summary>
public class ValuesExtension : BaseExtension
{
    /// <summary>Gets or sets the numbers, separated by commas.</summary>
    public string? FromString { get; set; }

    /// <inheritdoc />
    protected override object OnValueRequested(object serviceProvider)
    {
        if (FromString is null) return new List<double>();

        var list = new List<double>();
        foreach (var item in FromString.Split(','))
            if (double.TryParse(item, out var value)) list.Add(value);

        return list;
    }
}
