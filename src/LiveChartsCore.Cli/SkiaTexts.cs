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


using System.Globalization;
using System.Text;
using LiveChartsCore.DrawCommands.Drawing;
using SkiaSharp;
using SkiaSharp.HarfBuzz;

namespace LiveChartsCore.Cli;

/// <summary>
/// Measures and draws the texts with SkiaSharp and HarfBuzz, with the fonts of the machine.
/// </summary>
public class SkiaTexts : ITextMeasurer
{
    private readonly Dictionary<(string Family, int Weight, int Slant), SKTypeface> _typefaces = [];
    private readonly Dictionary<SKTypeface, SKShaper> _shapers = [];

    /// <inheritdoc/>
    public virtual string DefaultFamily => SKTypeface.Default.FamilyName;

    /// <inheritdoc/>
    public virtual bool HasFamily(string family) =>
        SKFontManager.Default.MatchFamily(family) is { } found &&
        string.Equals(found.FamilyName, family, StringComparison.OrdinalIgnoreCase);

    /// <inheritdoc/>
    public FontMetrics GetMetrics(string family, int weight, int slant)
    {
        using var font = GetFont(family, weight, slant, LabelFont.MetricsSize);
        var metrics = font.Metrics;
        return new(-metrics.Ascent, metrics.Descent, metrics.Leading, metrics.CapHeight);
    }

    /// <inheritdoc/>
    public int[] GetAdvances(string family, int weight, int slant, string text)
    {
        using var font = GetFont(family, weight, slant, LabelFont.AdvancesSize);
        return GetAdvances(text, font);
    }

    /// <summary>Gets the width of each character.</summary>
    /// <param name="text">The text.</param>
    /// <param name="font">The font.</param>
    protected virtual int[] GetAdvances(string text, SKFont font)
    {
        using var paint = new SKPaint();
        var result = Shape(text, font, null, paint);

        // the character of each glyph: a character can have many glyphs, and a glyph can have many characters
        var characters = new List<int>();
        var count = 0;
        foreach (var rune in text.EnumerateRunes())
        {
            for (var i = 0; i < rune.Utf16SequenceLength; i++) characters.Add(count);
            count++;
        }

        var advances = new int[count];
        for (var i = 0; i < result.Points.Length; i++)
        {
            var end = i + 1 < result.Points.Length ? result.Points[i + 1].X : result.Width;
            advances[characters[(int)result.Clusters[i]]] += (int)MathF.Round(end - result.Points[i].X);
        }

        return advances;
    }

    /// <inheritdoc/>
    public virtual string? GetFallbackFamily(string family, int weight, int slant, string text)
    {
        using var font = GetFont(family, weight, slant, 10);

        foreach (var rune in text.EnumerateRunes())
        {
            if (IsInvisible(rune)) continue;
            if (!font.Typeface.ContainsGlyph(rune.Value)) return SKFontManager.Default.MatchCharacter(rune.Value)?.FamilyName;
        }

        return null;
    }

    /// <summary>Gets a font, the size is in pixels.</summary>
    /// <param name="family">The family.</param>
    /// <param name="weight">The weight.</param>
    /// <param name="slant">The slant.</param>
    /// <param name="size">The size.</param>
    public SKFont GetFont(string family, int weight, int slant, float size)
    {
        if (!_typefaces.TryGetValue((family, weight, slant), out var typeface))
            _typefaces[(family, weight, slant)] = typeface = GetTypeface(family, weight, slant);

        return CreateFont(typeface, size);
    }

    /// <summary>Creates a font, the size is in pixels.</summary>
    /// <param name="typeface">The typeface.</param>
    /// <param name="size">The size.</param>
    protected static SKFont CreateFont(SKTypeface typeface, float size) =>
        new(typeface, size) { Edging = SKFontEdging.SubpixelAntialias, Hinting = SKFontHinting.Normal };

    /// <summary>A new line, or a mark of the direction of a text, no font needs to have it.</summary>
    /// <param name="character">The character.</param>
    protected static bool IsInvisible(Rune character) =>
        Rune.GetUnicodeCategory(character) is UnicodeCategory.Control or UnicodeCategory.Format;

    /// <summary>Draws a text.</summary>
    /// <param name="canvas">The canvas.</param>
    /// <param name="text">The text.</param>
    /// <param name="position">The start of the text, over its baseline.</param>
    /// <param name="font">The font.</param>
    /// <param name="isRightToLeft">Whether the text is read from right to left.</param>
    /// <param name="paint">The paint.</param>
    /// <returns>The width of the text.</returns>
    public virtual float Draw(SKCanvas canvas, string text, SKPoint position, SKFont font, bool isRightToLeft, SKPaint paint)
    {
        var result = Shape(text, font, isRightToLeft, paint);
        if (result.Codepoints.Length == 0) return 0;

        using var builder = new SKTextBlobBuilder();
        var run = builder.AllocatePositionedRun(font, result.Codepoints.Length);
        run.SetGlyphs(Array.ConvertAll(result.Codepoints, x => (ushort)x));
        run.SetPositions(result.Points);
        using var blob = builder.Build();
        canvas.DrawText(blob, position.X, position.Y, paint);

        return result.Width;
    }

    /// <summary>Gets a font of a family, or the default one when there is no such family.</summary>
    /// <param name="family">The family.</param>
    /// <param name="weight">The weight.</param>
    /// <param name="slant">The slant.</param>
    protected virtual SKTypeface GetTypeface(string family, int weight, int slant) =>
        family == DefaultFamily && weight == 400 && slant == 0
            ? SKTypeface.Default
            : SKTypeface.FromFamilyName(family, weight, (int)SKFontStyleWidth.Normal, (SKFontStyleSlant)slant);

    private SKShaper.Result Shape(string text, SKFont font, bool? isRightToLeft, SKPaint paint)
    {
        (paint.Typeface, paint.TextSize) = (font.Typeface, font.Size);

        if (!_shapers.TryGetValue(font.Typeface, out var shaper))
            _shapers[font.Typeface] = shaper = new(font.Typeface);

        using var buffer = new HarfBuzzSharp.Buffer();
        buffer.AddUtf16(text);
        buffer.GuessSegmentProperties();
        if (isRightToLeft is { } value)
            buffer.Direction = value ? HarfBuzzSharp.Direction.RightToLeft : HarfBuzzSharp.Direction.LeftToRight;

        return shaper.Shape(buffer, paint);
    }
}
