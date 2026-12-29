using LiveChartsCore.DrawCommands.Drawing;
using SkiaSharp;
using SkiaSharp.HarfBuzz;

namespace DrawCommandsTests;

/// <summary>
/// Measures and draws the texts with SkiaSharp and HarfBuzz, the same way as the SkiaSharp backend.
/// </summary>
public sealed class SkiaTexts : ITextMeasurer
{
    public static SKTypeface Default { get; } = SKTypeface.Default;

    public string DefaultFamily => Default.FamilyName;

    public bool HasFamily(string family) =>
        SKFontManager.Default.MatchFamily(family) is { } found &&
        string.Equals(found.FamilyName, family, StringComparison.OrdinalIgnoreCase);

    public FontMetrics GetMetrics(string family, int weight, int slant)
    {
        using var font = GetFont(family, weight, slant, LabelFont.MetricsSize);
        var metrics = font.Metrics;
        return new(-metrics.Ascent, metrics.Descent, metrics.Leading, metrics.CapHeight);
    }

    public int[] GetAdvances(string family, int weight, int slant, string text)
    {
        using var font = GetFont(family, weight, slant, LabelFont.AdvancesSize);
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

    public string? GetFallbackFamily(string family, int weight, int slant, string text)
    {
        using var font = GetFont(family, weight, slant, 10);

        foreach (var rune in text.EnumerateRunes())
            if (rune.Value != '\n' && !font.Typeface.ContainsGlyph(rune.Value))
                return SKFontManager.Default.MatchCharacter(rune.Value)?.FamilyName;

        return null;
    }

    public static SKFont GetFont(string family, int weight, int slant, float size)
    {
        var typeface = family == Default.FamilyName && weight == 400 && slant == 0
            ? Default
            : SKTypeface.FromFamilyName(family, weight, (int)SKFontStyleWidth.Normal, (SKFontStyleSlant)slant);

        return new(typeface, size) { Edging = SKFontEdging.SubpixelAntialias, Hinting = SKFontHinting.Normal };
    }

    public static void Draw(SKCanvas canvas, string text, SKPoint position, SKFont font, bool isRightToLeft, SKPaint paint)
    {
        var result = Shape(text, font, isRightToLeft, paint);
        if (result.Codepoints.Length == 0) return;

        using var builder = new SKTextBlobBuilder();
        var run = builder.AllocatePositionedRun(font, result.Codepoints.Length);
        run.SetGlyphs(Array.ConvertAll(result.Codepoints, x => (ushort)x));
        run.SetPositions(result.Points);
        using var blob = builder.Build();
        canvas.DrawText(blob, position.X, position.Y, paint);
    }

    private static SKShaper.Result Shape(string text, SKFont font, bool? isRightToLeft, SKPaint paint)
    {
        (paint.Typeface, paint.TextSize) = (font.Typeface, font.Size);

        using var shaper = new SKShaper(font.Typeface);
        using var buffer = new HarfBuzzSharp.Buffer();
        buffer.AddUtf16(text);
        buffer.GuessSegmentProperties();
        if (isRightToLeft is { } value)
            buffer.Direction = value ? HarfBuzzSharp.Direction.RightToLeft : HarfBuzzSharp.Direction.LeftToRight;

        return shaper.Shape(buffer, paint);
    }
}
