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

using System.Collections.Concurrent;
using LiveChartsCore.Drawing;
using LiveChartsCore.DrawCommands.Painting;

namespace LiveChartsCore.DrawCommands.Drawing;

/// <summary>
/// A text split in words, each one in its place.
/// </summary>
internal sealed class TextLayout
{
    private static readonly ConcurrentDictionary<(string, int, int), FontMetrics> s_metrics = [];
    private static readonly ConcurrentDictionary<string, bool> s_families = [];
    private static readonly ConcurrentDictionary<(string, int, int, string), int[]> s_advances = [];
    private static readonly ConcurrentDictionary<(string, LabelFont, float, float, float, float, float), TextLayout> s_layouts = [];

    // a bound for labels that never repeat, such as a clock
    private const int MaxKept = 2048;

    private TextLayout() { }

    public LabelFont Font { get; private init; }
    public List<Word> Words { get; } = [];
    public List<float> LineWidths { get; } = [];
    public LvcSize Size { get; private set; }

    /// <summary>Gets whether the lines start at the right.</summary>
    public bool IsRightToLeft { get; private set; }

    public static bool HasFamily(string family) =>
        s_families.GetOrAdd(family, static (f, m) => m.HasFamily(f), LiveChartsDrawCommands.TextMeasurer);

    // a chart asks for the same labels on every measure, their layouts are kept
    public static TextLayout Get(string text, CommandsPaint paint, float size, Padding padding, float maxWidth)
    {
        var measurer = LiveChartsDrawCommands.TextMeasurer;
        var font = new LabelFont(
            paint.FontFamily is { } family && HasFamily(family) ? family : measurer.DefaultFamily, paint.FontWeight, paint.FontSlant, size);
        var key = (text, font, maxWidth, padding.Left, padding.Top, padding.Right, padding.Bottom);
        if (s_layouts.TryGetValue(key, out var layout)) return layout;

        if (s_layouts.Count >= MaxKept) s_layouts.Clear();
        if (s_advances.Count >= MaxKept) s_advances.Clear();
        return s_layouts[key] = Create(measurer, text, font, padding, maxWidth);
    }

    private static TextLayout Create(ITextMeasurer measurer, string text, LabelFont font, Padding padding, float maxWidth)
    {
        // a label can have no text, for example a tooltip that is not shown yet
        if (string.IsNullOrEmpty(text)) return new() { Font = font };

        text = text.Replace("\r", string.Empty);
        if (measurer.GetFallbackFamily(font.Family, font.Weight, font.Slant, text) is { } fallback)
            font = font with { Family = fallback };

        var (family, size) = (font.Family, font.Size);
        var layout = new TextLayout { Font = font };
        if (text.Length == 0) return layout;

        var metrics = s_metrics.GetOrAdd(
            (family, font.Weight, font.Slant), static (k, m) => m.GetMetrics(k.Item1, k.Item2, k.Item3), measurer);
        var metricsScale = (double)size / LabelFont.MetricsSize;
        float ascent = (float)(metrics.Ascent * metricsScale), descent = (float)(metrics.Descent * metricsScale),
            capHeight = (float)(metrics.CapHeight * metricsScale);
        var lineHeight = descent + ascent + (float)(metrics.Leading * metricsScale);

        // the capital letters are centered in the line, so the text is in the same place with any font
        var baseline = capHeight > 0 ? (lineHeight + capHeight) * 0.5f : ascent;
        var maxLineWidth = maxWidth - padding.Left - padding.Right;
        float x = 0, y = 0, width = 0;

        var words = Split(text);
        layout.IsRightToLeft = TextDirection.IsRightToLeft(text);
        var tokens = layout.IsRightToLeft
            ? TextDirection.Split(words)
            : words.ConvertAll(word => new TextDirection.Token(word, false));

        foreach (var token in tokens)
        {
            if (token.Text == "\n")
            {
                NewLine();
                continue;
            }

            var advances = s_advances.GetOrAdd(
                (family, font.Weight, font.Slant, token.Text),
                static (k, m) => m.GetAdvances(k.Item1, k.Item2, k.Item3, k.Item4), measurer);
            var wordWidth = 0f;
            foreach (var advance in advances) wordWidth += advance * (size / LabelFont.AdvancesSize);

            if (x + wordWidth > maxLineWidth) NewLine();
            layout.Words.Add(new(
                token.Text, advances, wordWidth, x + padding.Left, y + padding.Top + baseline, layout.LineWidths.Count,
                token.IsRightToLeft, token.Group));
            x += wordWidth;
            width = Math.Max(width, x);
        }

        layout.LineWidths.Add(x);
        if (layout.IsRightToLeft) layout.StartAtTheRight(padding.Left);
        layout.Size = new(width + padding.Left + padding.Right, y + lineHeight + padding.Top + padding.Bottom);
        return layout;

        void NewLine()
        {
            layout.LineWidths.Add(x);
            x = 0;
            y += lineHeight;
        }
    }

    // the first group of each line is at the right.
    private void StartAtTheRight(float left)
    {
        var line = -1;
        var right = 0f;

        for (var i = 0; i < Words.Count;)
        {
            var first = Words[i];
            if (first.Line != line)
            {
                line = first.Line;
                right = left + LineWidths[line];
            }

            // the words of the group that are in this line, a group can wrap.
            var end = i;
            var width = 0f;
            while (end < Words.Count && Words[end].Group == first.Group && Words[end].Line == line)
                width += Words[end++].Width;

            right -= width;

            for (var x = right; i < end; i++)
            {
                Words[i] = Words[i] with { X = x };
                x += Words[i].Width;
            }
        }
    }

    // a space goes with the word before it, a new line is a word.
    private static List<string> Split(string text)
    {
        var words = new List<string>();
        var start = 0;

        for (var i = 0; i < text.Length; i++)
        {
            if (!char.IsWhiteSpace(text[i])) continue;

            var isNewLine = text[i] == '\n';
            var end = isNewLine ? i : i + 1;
            if (end > start) words.Add(text[start..end]);
            if (isNewLine) words.Add("\n");
            start = i + 1;
        }

        if (start < text.Length) words.Add(text[start..]);
        return words;
    }

    internal readonly record struct Word(
        string Text, int[] Advances, float Width, float X, float Y, int Line, bool IsRightToLeft, int Group);
}
