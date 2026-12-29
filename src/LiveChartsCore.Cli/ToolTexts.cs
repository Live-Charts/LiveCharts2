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


using System.Text;
using SkiaSharp;

namespace LiveChartsCore.Cli;

/// <summary>
/// The texts of the tool. The default font is Open Sans, it is inside the tool, so an image does not depend on the fonts of the
/// machine. The characters that it does not have use another font, see <see cref="FontLibrary"/>: a text can have many fonts.
/// </summary>
public sealed class ToolTexts : SkiaTexts
{
    // regular, bold, italic, bold and italic
    private readonly SKTypeface[] _openSans =
        [Open("OpenSans-Regular"), Open("OpenSans-Bold"), Open("OpenSans-Italic"), Open("OpenSans-BoldItalic")];

    // the font of a character that the font of the text does not have
    private readonly Dictionary<(int Character, int Weight, bool IsItalic), SKTypeface?> _others = [];

    /// <summary>Gets the other fonts.</summary>
    public FontLibrary Fonts { get; } = new();

    /// <summary>Gets the characters that no font has, they are not in the images.</summary>
    public SortedSet<int> Missing { get; } = [];

    /// <inheritdoc/>
    public override string DefaultFamily => "Open Sans";

    /// <inheritdoc/>
    public override bool HasFamily(string family) => IsDefault(family) || Fonts.Find(family, 400, 0) is not null;

    /// <inheritdoc/>
    protected override SKTypeface GetTypeface(string family, int weight, int slant)
    {
        var openSans = _openSans[(weight >= 600 ? 1 : 0) + (slant != 0 ? 2 : 0)];

        return IsDefault(family) ? openSans : Fonts.Find(family, weight, slant) ?? openSans;
    }

    /// <inheritdoc/>
    public override string? GetFallbackFamily(string family, int weight, int slant, string text) => null;

    /// <inheritdoc/>
    protected override int[] GetAdvances(string text, SKFont font)
    {
        var advances = new List<int>();

        foreach (var (part, typeface) in Split(text, font.Typeface))
        {
            using var partFont = CreateFont(typeface, font.Size);
            advances.AddRange(base.GetAdvances(part, partFont));
        }

        return [.. advances];
    }

    /// <inheritdoc/>
    public override float Draw(SKCanvas canvas, string text, SKPoint position, SKFont font, bool isRightToLeft, SKPaint paint)
    {
        var parts = Split(text, font.Typeface);
        if (isRightToLeft) parts.Reverse(); // the first one is at the right
        var width = 0f;

        foreach (var (part, typeface) in parts)
        {
            using var partFont = CreateFont(typeface, font.Size);
            width += base.Draw(canvas, part, new(position.X + width, position.Y), partFont, isRightToLeft, paint);
        }

        return width;
    }

    // the parts of a text, each one with a font that has its characters
    private List<(string Text, SKTypeface Typeface)> Split(string text, SKTypeface main)
    {
        var parts = new List<(string, SKTypeface)>();
        var (start, end, current) = (0, 0, main);

        foreach (var character in text.EnumerateRunes())
        {
            var typeface = GetTypeface(character, main, current);

            if (typeface != current)
            {
                if (end > start) parts.Add((text[start..end], current));
                (start, current) = (end, typeface);
            }

            end += character.Utf16SequenceLength;
        }

        if (end > start) parts.Add((text[start..end], current));

        return parts;
    }

    private SKTypeface GetTypeface(Rune character, SKTypeface main, SKTypeface current)
    {
        // a space stays with the text before it
        if (IsInvisible(character) || (Rune.IsWhiteSpace(character) && current.ContainsGlyph(character.Value))) return current;
        if (main.ContainsGlyph(character.Value)) return main;

        var key = (character.Value, main.FontWeight, main.IsItalic);

        if (!_others.TryGetValue(key, out var other))
        {
            var slant = main.IsItalic ? SKFontStyleSlant.Italic : SKFontStyleSlant.Upright;
            _others[key] = other = Fonts.FindFamily(character.Value) is { } family
                // the same object for all the characters of a family
                ? _others.Values.FirstOrDefault(x => x?.FamilyName == family && x.FontWeight == main.FontWeight && x.IsItalic == main.IsItalic)
                    ?? Fonts.Find(family, main.FontWeight, (int)slant)
                : null;

            if (other is null) _ = Missing.Add(character.Value);
        }

        return other ?? main;
    }

    private bool IsDefault(string family) => string.Equals(family, DefaultFamily, StringComparison.OrdinalIgnoreCase);

    private static SKTypeface Open(string name)
    {
        using var stream = typeof(ToolTexts).Assembly.GetManifestResourceStream(name)!;
        return SKTypeface.FromStream(stream);
    }
}
