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

using System.Diagnostics;
using System.Text;
using LiveChartsCore.Drawing;
using LiveChartsCore.SkiaSharpView.Drawing.Geometries;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;
using SkiaSharp.HarfBuzz;

namespace LiveChartsCore.SkiaSharpView.Drawing;

internal static class DrawingTextExtensions
{
    internal static readonly PositionedBlob s_newLine = new(SKTextBlob.Create(string.Empty, new()), -1);
    private static readonly Dictionary<string, SKShaper> s_knownShapers = [];
    private static readonly object s_lock = new();
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<SKTypeface, SKShaper> s_shaperByTypeface = new();
    [ThreadStatic] private static List<string>? t_tokens;

    internal static void DrawLabel(this SKCanvas canvas, LabelGeometry label, float opacity = 1)
    {
        label.PeekPaintInfo(out var paint, out _);

        var blobArray = label.BlobArray;
        var size = blobArray.Size;

        var x = label.X;
        var y = label.Y;

        // relative horizontal/vertical alignment, the alignment is relative to the x and y coordinates
        var rha = GetRelativeX(label.HorizontalAlign, size);
        var rva = GetRelativeY(label.VerticalAlign, size);

        // relative aligned x and y coordinates
        var rax = x + rha;
        var ray = y + rva;

#if DEBUG
        if (BaseLabelGeometry.ShowDebugLines)
        {
            using var debugPaint = new SKPaint
            {
                Color = SKColors.Gray.WithAlpha(50),
                Style = SKPaintStyle.Fill,
                StrokeWidth = 3
            };
            using var debugPaint2 = new SKPaint
            {
                Color = SKColors.Red.WithAlpha(100),
                Style = SKPaintStyle.Fill,
                StrokeWidth = 3
            };

            // draws the rectangle where the text will be drawn
            canvas.DrawRect(rax, ray, size.Width, size.Height, debugPaint);

            // highlights the relative alignenment, this draws the original coordinates
            canvas.DrawRect(x - 4f, y - 4f, 8, 8, debugPaint2);
        }
#endif

        if (label.Background != LvcColor.Empty)
        {
            var bg = label.Background;

            var c = new SKColor(bg.R, bg.G, bg.B, (byte)(bg.A * opacity));
            using var bgPaint = new SKPaint { Color = c };

            canvas.DrawRect(rax, ray, size.Width, size.Height, bgPaint);
        }

        var contentWidth = size.Width - label.Padding.Left - label.Padding.Right;

        foreach (var pb in blobArray.Blobs)
        {
            if (pb == s_newLine)
                continue;

            var blobPosition = pb.Position;

            // line alignment offset.
            var lao = blobArray.IsRTL
                ? contentWidth - blobArray.LineWidths[pb.Line]
                : label.LinesAlignment switch
                {
                    Align.Middle => (contentWidth - blobArray.LineWidths[pb.Line]) * 0.5f,
                    Align.End => contentWidth - blobArray.LineWidths[pb.Line],
                    _ => 0f
                };

            canvas.DrawText(
                pb.Blob,
                (int)(rax + blobPosition.X + lao), // truncate to avoid subpixel rendering issues
                (int)(ray + blobPosition.Y),
                paint);
        }
    }

    internal static BlobArray AsBlobArray(this LabelGeometry label)
    {
        label.PeekPaintInfo(out var skPaint, out var skFont);

        var tokenResult = Tokenize(label.Text, skFont);

        if (tokenResult.SuggestedTypeface is not null)
        {
            // a suggested typeface is found when the current typeface does not support
            // the characters in the text, as a default we will use this typeface
            // as the global typeface in the library, the user can override this
            // by defining its own typeface globally or per paint instance.

            LiveChartsSkiaSharp.DefaultTextSettings.DefaultTypeface ??= tokenResult.SuggestedTypeface;
            skFont = label.GetOwnFont(skPaint, skFont);
            skFont.Typeface = tokenResult.SuggestedTypeface;
            skPaint.Typeface = tokenResult.SuggestedTypeface;
        }

        var horizontalPadding = label.Padding.Left + label.Padding.Right;
        return BlobArray.Create(tokenResult, skPaint, skFont, label.MaxWidth - horizontalPadding, label.Padding);
    }

    // The size AsBlobArray(label).Size would have, without building the blobs: each token is shaped for its width
    // only, and the lines are laid out as BlobArray.Measure lays them out.
    internal static LvcSize MeasureText(this LabelGeometry label)
    {
        label.PeekPaintInfo(out var skPaint, out var skFont);

        // a text measured with the paint's kept font is measured once (the fallback typeface is never kept)
        var lvcPaint = (SkiaPaint)label.Paint!;
        var padding = label.Padding;
        var key = new SkiaPaint.TextSizeKey(
            label.Text, label.MaxWidth, padding.Left, padding.Top, padding.Right, padding.Bottom);
        if (lvcPaint.TryGetTextSize(skFont, key, out var keptSize)) return keptSize;
        var keptFont = skFont;

        var tokenResult = Tokenize(label.Text, skFont);

        if (tokenResult.SuggestedTypeface is not null)
        {
            // the same fallback as AsBlobArray
            LiveChartsSkiaSharp.DefaultTextSettings.DefaultTypeface ??= tokenResult.SuggestedTypeface;
            skFont = label.GetOwnFont(skPaint, skFont);
            skFont.Typeface = tokenResult.SuggestedTypeface;
            skPaint.Typeface = tokenResult.SuggestedTypeface;
        }

        var maxWidth = label.MaxWidth - (padding.Left + padding.Right);
        var metrics = skFont.Metrics;
        var lineHeight = metrics.Descent - metrics.Ascent + metrics.Leading;
        var tokens = tokenResult.Tokens;

        var x = 0f;
        var y = 0f;
        var knownWidth = 0f;
        var knownHeight = 0f;

        for (var j = 0; j < tokens.Length; j++)
        {
            var token = tokens[j];
            var isNewLine = token == "\n";
            var w = isNewLine ? s_newLine.Width : GetShaper(skFont).Shape(token, skPaint).Width;

            if (x + w > maxWidth || isNewLine)
            {
                x = 0;
                y += lineHeight;
                knownHeight = y;
            }

            x += w;
            if (x > knownWidth) knownWidth = x;
        }

        knownHeight += lineHeight;

        var size = new LvcSize(
            width: knownWidth + padding.Left + padding.Right,
            height: knownHeight + padding.Top + padding.Bottom);

        if (tokenResult.SuggestedTypeface is null) lvcPaint.KeepTextSize(keptFont, key, size);

        return size;
    }

    private static SKShaper GetShaper(SKFont font)
    {
        var typeface = font.Typeface ??
            throw new Exception("A Typeface is required at this point.");

        // the shaper of a family is the one built for its first typeface; a typeface remembers it, reading its family
        // name allocates.
        if (s_shaperByTypeface.TryGetValue(typeface, out var known)) return known;

        lock (s_lock)
        {
            if (s_shaperByTypeface.TryGetValue(typeface, out known)) return known;

            if (!s_knownShapers.TryGetValue(typeface.FamilyName, out var shaper))
            {
                shaper = new SKShaper(typeface);
                s_knownShapers[typeface.FamilyName] = shaper;
            }

            s_shaperByTypeface.Add(typeface, shaper);
            return shaper;
        }
    }

    private static TokenResult Tokenize(string text, SKFont currentFont)
    {
        // a text with carriage returns or surrogates takes the general path below; any other text is split by index
        // into the same tokens, and a single token is the text itself.
        for (var i = 0; i < text.Length; i++)
            if (text[i] == '\r' || char.IsSurrogate(text[i])) return TokenizeByCodepoint(text, currentFont);

        var tokens = t_tokens ??= [];
        tokens.Clear();
        var isRTL = false;
        SKTypeface? suggestedTypeface = null;
        var start = 0;

        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];

            if (c == '\n')
            {
                if (i > start) tokens.Add(text.Substring(start, i - start));
                tokens.Add("\n");
                start = i + 1;
                continue;
            }

            if (IsRTL(c)) isRTL = true;

            if (suggestedTypeface is null && !currentFont.Typeface.ContainsGlyph((int)c))
            {
                suggestedTypeface = SKFontManager.Default.MatchCharacter((int)c);
#if DEBUG
                if (suggestedTypeface is not null)
                {
                    Trace.WriteLine(
                        $"[LiveCharts] Missing glyph for U+{(int)c:X}, " +
                        $"{suggestedTypeface.FamilyName} will be used as a fallback," +
                        $"You could instead configure LiveCharts with your own typeface.");
                }
#endif
            }

            if (char.IsWhiteSpace(c))
            {
                tokens.Add(start == 0 && i == text.Length - 1 ? text : text.Substring(start, i + 1 - start));
                start = i + 1;
            }
        }

        if (start < text.Length) tokens.Add(start == 0 ? text : text.Substring(start));

        return AsTokenResult([.. tokens], isRTL, suggestedTypeface);
    }

    private static TokenResult TokenizeByCodepoint(string text, SKFont currentFont)
    {
        var tokens = new List<string>(text.Length);
        var sb = new StringBuilder();
        var isRLT = false;
        SKTypeface? suggestedTypeface = null;

        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            int codepoint;

            // CRLF normalization: drop the CR so it does not render as a notdef
            // glyph; the following LF still produces the line break.
            if (c == '\r') continue;

            // custom "GetRunes", we cant use System.Text.Rune in net462 or netstandard2.0
            if (char.IsHighSurrogate(c) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
            {
                codepoint = char.ConvertToUtf32(c, text[i + 1]);
                i++; // Skip low surrogate
            }
            else
            {
                codepoint = c;
            }

            // Line break: flush the buffer WITHOUT the '\n', then emit "\n" as
            // its own token so ShapeAndPlace recognises it and returns s_newLine.
            // Issue #2266: a bare '\n' with no preceding whitespace used to be
            // glued to the previous token (e.g. "9.4700\n") and shaped as a tofu
            // glyph instead of breaking the line.
            if (codepoint == '\n')
            {
                if (sb.Length > 0)
                {
                    tokens.Add(sb.ToString());
                    _ = sb.Clear();
                }
                tokens.Add("\n");
                continue;
            }

            // Append full character (could be surrogate pair)
            _ = sb.Append(char.ConvertFromUtf32(codepoint));

            // is RTL?
            if (IsRTL(codepoint))
                isRLT = true;

            // is char supported by the typeface?
            if (suggestedTypeface is null && !currentFont.Typeface.ContainsGlyph(codepoint))
            {
                suggestedTypeface = SKFontManager.Default.MatchCharacter(codepoint);
#if DEBUG
                if (suggestedTypeface is not null)
                {
                    Trace.WriteLine(
                        $"[LiveCharts] Missing glyph for U+{codepoint:X}, " +
                        $"{suggestedTypeface.FamilyName} will be used as a fallback," +
                        $"You could instead configure LiveCharts with your own typeface.");
                }
#endif
            }

            // Token boundary (other whitespace stays glued to the preceding token)
            if (IsTokenBoundary(codepoint) && sb.Length > 0)
            {
                tokens.Add(sb.ToString());
                _ = sb.Clear();
            }
        }

        if (sb.Length > 0)
            tokens.Add(sb.ToString());

        return AsTokenResult([.. tokens], isRLT, suggestedTypeface);
    }

    // In a right to left text, the words of a left to right name ("New York", "iPhone 15") keep their order: they are
    // a group, placed as a single word. The next word is at the left, so the space that ends a word, or a group, goes
    // at its left. The shaper does it in the words it writes from right to left, in the others the space is moved.
    private static TokenResult AsTokenResult(string[] tokens, bool isRTL, SKTypeface? suggestedTypeface)
    {
        if (!isRTL) return new(tokens, false, suggestedTypeface);

        var groups = new int[tokens.Length];

        for (var i = 0; i < tokens.Length;)
        {
            var end = GetGroupEnd(tokens, i);
            for (var j = i; j <= end; j++) groups[j] = i;

            var token = tokens[end];
            var last = token.Length - 1;

            if (last > 0 && char.IsWhiteSpace(token[last]) && !IsShapedRightToLeft(token))
            {
                tokens[end] = token.Substring(0, last);
                tokens[i] = token[last] + tokens[i];
            }

            i = end + 1;
        }

        return new(tokens, true, suggestedTypeface, groups);
    }

    // The last token of the group that starts at the given one: the group goes on while there are left to right words,
    // or numbers, as a number after a left to right word belongs to it.
    private static int GetGroupEnd(string[] tokens, int start)
    {
        var end = start;
        if (!HasLeftToRightLetter(tokens[start])) return end;

        for (var i = start + 1; i < tokens.Length; i++)
        {
            var token = tokens[i];
            if (token == "\n" || HasRightToLeftCharacter(token)) break;
            if (HasLeftToRightLetter(token) || HasDigit(token)) end = i;
        }

        return end;
    }

    private static bool HasLeftToRightLetter(string token)
    {
        if (HasRightToLeftCharacter(token)) return false;

        for (var i = 0; i < token.Length; i++)
            if (char.IsLetter(token, i)) return true;

        return false;
    }

    private static bool HasRightToLeftCharacter(string token)
    {
        for (var i = 0; i < token.Length; i++)
            if (IsRTL(char.IsSurrogatePair(token, i) ? char.ConvertToUtf32(token, i) : token[i])) return true;

        return false;
    }

    private static bool HasDigit(string token)
    {
        for (var i = 0; i < token.Length; i++)
            if (char.IsDigit(token[i])) return true;

        return false;
    }

    private static bool IsShapedRightToLeft(string token)
    {
        for (var i = 0; i < token.Length; i++)
        {
            var codepoint = char.IsSurrogatePair(token, i) ? char.ConvertToUtf32(token, i) : token[i];

            // the arabic-indic digits belong to no script, the shaper writes them from left to right.
            if (IsRTL(codepoint) && codepoint is not (>= 0x0660 and <= 0x0669)) return true;
        }

        return false;
    }

    private static bool IsTokenBoundary(int codepoint)
    {
        // Line breaks
        if (codepoint is '\n' or '\r')
            return true;

        // Other whitespace
        return char.IsWhiteSpace(char.ConvertFromUtf32(codepoint), 0);
    }

    private static bool IsRTL(int codepoint)
    {
        return codepoint is
            // Core RTL scripts
            (>= 0x0590 and <= 0x05FF) or // Hebrew
            (>= 0x0600 and <= 0x06FF) or // Arabic
            (>= 0x0700 and <= 0x074F) or // Syriac
            (>= 0x0750 and <= 0x077F) or // Arabic Supplement
            (>= 0x0780 and <= 0x07BF) or // Thaana
            (>= 0x07C0 and <= 0x07FF) or // N'Ko
            (>= 0x0800 and <= 0x083F) or // Samaritan
            (>= 0x0840 and <= 0x085F) or // Mandaic
            (>= 0x08A0 and <= 0x08FF) or // Arabic Extended-A

            // RTL presentation forms
            (>= 0xFB1D and <= 0xFDFF) or // Hebrew and Arabic presentation forms
            (>= 0xFE70 and <= 0xFEFC) or // Arabic presentation forms-B

            // RTL formatting characters
            0x200F or // Right-to-Left Mark
            0x202B or // Right-to-Left Embedding
            0x202E or // Right-to-Left Override

            // Optional: Rumi Numeral Symbols (used in Arabic contexts)
            (>= 0x10E60 and <= 0x10E7F);
    }

    private static float GetRelativeX(Align align, LvcSize size)
    {
        return align switch
        {
            Align.Start => 0f,
            Align.Middle => -size.Width / 2f,
            Align.End => -size.Width,
            _ => throw new ArgumentOutOfRangeException(nameof(align), align, null)
        };
    }

    private static float GetRelativeY(Align align, LvcSize size)
    {
        return align switch
        {
            Align.Start => 0f,
            Align.Middle => -size.Height / 2f,
            Align.End => -size.Height,
            _ => throw new ArgumentOutOfRangeException(nameof(align), align, null)
        };
    }

    internal class BlobArray
    {
        private BlobArray() { }

        public PositionedBlob[] Blobs { get; private set; } = [];
        public bool IsRTL { get; private set; }
        public List<float> LineWidths { get; private set; } = [];
        public LvcSize Size { get; private set; }

        public static BlobArray Empty() => new();

        public static BlobArray Create(
            TokenResult tokenResult, SKPaint paint, SKFont font, float maxWidth, Padding padding)
        {
            var tokens = tokenResult.Tokens;
            var blobs = new PositionedBlob[tokens.Length];
            for (var i = 0; i < tokens.Length; i++) blobs[i] = ShapeAndPlace(tokens[i], font, paint);

            var (size, lineWidths) = Measure(blobs, font, maxWidth, padding, tokenResult.Groups);

            return new BlobArray
            {
                Blobs = blobs,
                IsRTL = tokenResult.IsRTL,
                LineWidths = lineWidths,
                Size = size
            };
        }

        private static PositionedBlob ShapeAndPlace(string text, SKFont font, SKPaint paint)
        {
            if (text == "\n")
                return s_newLine;

            var result = GetShaper(font).Shape(text, paint);
            var glyphs = Array.ConvertAll(result.Codepoints, cp => (ushort)cp);

            var builder = new SKTextBlobBuilder();
            var runBuffer = builder.AllocatePositionedRun(font, glyphs.Length);

            runBuffer.SetGlyphs(glyphs);
            runBuffer.SetPositions(result.Points);

            return new(builder.Build(), result.Width);
        }

        private static (LvcSize Size, List<float> LineWidths) Measure(
            PositionedBlob[] blobs, SKFont font, float maxWidth, Padding padding, int[]? groups)
        {
            var lineCount = 0;
            var x = 0f;
            var y = 0f;
            var knownWidth = 0f;
            var knownHeight = 0f;
            var metrics = font.Metrics;
            var lineHeight = metrics.Descent - metrics.Ascent + metrics.Leading;
            var widths = new List<float>();

            // Fonts disagree on how much room their ascent reserves above the capitals
            // (Segoe UI ~1.08em, Helvetica ~0.77em), so a baseline at -Ascent drew the text
            // low on Windows and high on macOS. Centering the cap height in the line box
            // places the visible text at the same spot whatever the platform font is.
            var baseline = metrics.CapHeight > 0
                ? (lineHeight + metrics.CapHeight) * 0.5f
                : -metrics.Ascent;

            for (var i = 0; i < blobs.Length; i++)
            {
                var pb = blobs[i];
                var b = pb.Blob;
                var w = pb.Width;

                if (x + w > maxWidth || pb == s_newLine)
                {
                    lineCount++;
                    widths.Add(x); // Store the width of the line, so we can use it later for alignment.
                    x = 0;
                    y += lineHeight;
                    knownHeight = y;
                }

                pb.Line = lineCount;
                pb.Position = new SKPoint(x + padding.Left, y + padding.Top + baseline);
                x += w;

                if (x > knownWidth)
                    knownWidth = x;
            }

            widths.Add(x);
            knownHeight += lineHeight;

            // in RTL text, the first group of each line is at the right.
            if (groups is not null)
            {
                var line = -1;
                var right = 0f;

                for (var i = 0; i < blobs.Length;)
                {
                    if (blobs[i] == s_newLine)
                    {
                        i++;
                        continue;
                    }

                    if (blobs[i].Line != line)
                    {
                        line = blobs[i].Line;
                        right = padding.Left + widths[line];
                    }

                    // the words of the group that are in this line, a group can wrap.
                    var end = i;
                    var width = 0f;
                    while (end < blobs.Length && groups[end] == groups[i] && blobs[end].Line == line)
                        width += blobs[end++].Width;

                    right -= width;

                    for (var left = right; i < end; i++)
                    {
                        blobs[i].Position = new SKPoint(left, blobs[i].Position.Y);
                        left += blobs[i].Width;
                    }
                }
            }

            var size = new LvcSize(
                width: knownWidth + padding.Left + padding.Right,
                height: knownHeight + padding.Top + padding.Bottom);

            return (size, widths);
        }
    }

    internal class PositionedBlob(SKTextBlob blob, float width)
    {
        public int Line { get; set; }
        public SKPoint Position { get; set; }
        public float Width { get; } = width;
        public SKTextBlob Blob { get; } = blob;
#if DEBUG
        public string Text = string.Empty;
#endif
    }

    internal class TokenResult(
        string[] tokens, bool isRTL, SKTypeface? suggestedTypeface, int[]? groups = null)
    {
        public string[] Tokens { get; } = tokens;
        public bool IsRTL { get; } = isRTL;

        // The index of the first token of the group each token belongs to, null in left to right texts.
        public int[]? Groups { get; } = groups;
        public SKTypeface? SuggestedTypeface { get; } = suggestedTypeface;
    }
}
