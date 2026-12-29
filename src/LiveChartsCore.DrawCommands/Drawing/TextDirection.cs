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

namespace LiveChartsCore.DrawCommands.Drawing;

/// <summary>
/// Splits a text that has right to left characters in words of a single direction.
/// </summary>
internal static class TextDirection
{
    private enum Direction { None, LeftToRight, RightToLeft }

    /// <summary>Gets whether a text must be written from right to left.</summary>
    public static bool IsRightToLeft(string text)
    {
        for (var i = 0; i < text.Length; i++)
        {
            // most of the characters end here
            if (text[i] < 0x0590) continue;
            if (IsRightToLeft(GetCodepoint(text, i))) return true;
        }

        return false;
    }

    // In a right to left text, the words of a left to right name ("New York", "iPhone 15") keep their order: they are
    // a group, placed as a single word. The next word is at the left, so the space that ends a word, or a group, goes
    // at its left. The painter does it in the words written from right to left, in the others the space is moved.
    public static List<Token> Split(List<string> words)
    {
        var tokens = SplitByDirection(words);

        for (var i = 0; i < tokens.Count;)
        {
            var end = GetGroupEnd(tokens, i);
            for (var j = i; j <= end; j++) tokens[j] = tokens[j] with { Group = i };

            var text = tokens[end].Text;
            var last = text.Length - 1;

            if (last > 0 && char.IsWhiteSpace(text[last]) && !tokens[end].IsRightToLeft)
            {
                tokens[end] = tokens[end] with { Text = text[..last] };
                tokens[i] = tokens[i] with { Text = text[last] + tokens[i].Text };
            }

            i = end + 1;
        }

        return tokens;
    }

    // The last token of the group that starts at the given one: the group goes on while there are left to right words,
    // or numbers, as a number after a left to right word belongs to it.
    private static int GetGroupEnd(List<Token> tokens, int start)
    {
        var end = start;
        if (!HasLeftToRightLetter(tokens[start].Text)) return end;

        for (var i = start + 1; i < tokens.Count; i++)
        {
            var text = tokens[i].Text;
            if (text == "\n" || IsRightToLeft(text)) break;
            if (HasLeftToRightLetter(text) || HasDigit(text)) end = i;
        }

        return end;
    }

    private static bool HasLeftToRightLetter(string text) => !IsRightToLeft(text) && HasLetter(text);

    private static bool HasLetter(string text)
    {
        for (var i = 0; i < text.Length; i++)
            if (char.IsLetter(text, i)) return true;

        return false;
    }

    private static bool HasDigit(string text)
    {
        foreach (var c in text)
            if (char.IsDigit(c)) return true;

        return false;
    }

    // A word is written in a single direction, but numbers go from left to right also when they are next to a right to
    // left letter, or when they are written with arabic digits: such a word is split where its direction changes.
    private static List<Token> SplitByDirection(List<string> words)
    {
        var tokens = new List<Token>(words.Count);

        // whether the last letter is a left to right one, then a parenthesis after a number closes the one of a name.
        var isName = false;

        foreach (var word in words)
        {
            var start = 0;
            var direction = GetDirection(word, 0, isName);

            for (var i = 1; i < word.Length; i++)
            {
                // a space stays at the end of its word.
                if (char.IsLowSurrogate(word[i]) || char.IsWhiteSpace(word[i])) continue;

                var next = GetDirection(word, i, isName);
                if (next == direction) continue;

                tokens.Add(new(word[start..i], direction == Direction.RightToLeft));
                start = i;
                direction = next;
            }

            tokens.Add(new(word[start..], direction == Direction.RightToLeft));

            for (var i = word.Length - 1; i >= 0; i--)
            {
                if (!char.IsLetter(word, i)) continue;
                isName = GetOwnDirection(word, i) == Direction.LeftToRight;
                break;
            }
        }

        return tokens;
    }

    // The direction of a character inside its word: letters and numbers have their own, a sign takes the one of the
    // characters around it.
    private static Direction GetDirection(string word, int index, bool isName)
    {
        var own = GetOwnDirection(word, index);
        if (own != Direction.None) return own;
        if (!isName && IsOpenParenthesis(word, index)) return Direction.RightToLeft;

        var previous = Direction.None;
        for (var i = index - 1; i >= 0 && previous == Direction.None; i--) previous = GetOwnDirection(word, i);

        var next = Direction.None;
        for (var i = index + 1; i < word.Length && next == Direction.None; i++) next = GetOwnDirection(word, i);

        // only signs, or signs at the start or the end of the word.
        if (previous == Direction.None) return next == Direction.None ? Direction.LeftToRight : next;
        if (next == Direction.None) return previous;

        // between a number and a right to left letter: "50%" is a single number, any other sign goes with the letter.
        return previous == next || (previous == Direction.LeftToRight && word[index] == '%')
            ? previous
            : Direction.RightToLeft;
    }

    private static Direction GetOwnDirection(string word, int index)
    {
        var c = word[index];

        // the arabic percent is at the left of the arabic-indic digits, and at the right of the persian ones.
        if (c == '\u066A' && index > 0 && word[index - 1] is >= '\u0660' and <= '\u0669') return Direction.RightToLeft;

        // the percent, and the decimal and thousands separators of the numbers written with arabic digits.
        if (char.IsDigit(c) || c is >= '\u066A' and <= '\u066C') return Direction.LeftToRight;
        if (char.IsLowSurrogate(c) && index > 0) index--;

        return IsRightToLeft(GetCodepoint(word, index))
            ? Direction.RightToLeft
            : char.IsLetter(word, index) ? Direction.LeftToRight : Direction.None;
    }

    // a parenthesis next to a number, whose pair is in another word: "(price 100)".
    private static bool IsOpenParenthesis(string word, int index) => word[index] switch
    {
        '(' => !HasLetter(word) && word.IndexOf(')', index) < 0,
        ')' => !HasLetter(word) && word.LastIndexOf('(', index) < 0,
        _ => false,
    };

    private static int GetCodepoint(string text, int index) =>
        char.IsSurrogatePair(text, index) ? char.ConvertToUtf32(text, index) : text[index];

    private static bool IsRightToLeft(int codepoint) => codepoint is
        (>= 0x0590 and <= 0x085F) or // Hebrew, Arabic, Syriac, Thaana, N'Ko, Samaritan and Mandaic
        (>= 0x08A0 and <= 0x08FF) or // Arabic Extended-A
        (>= 0xFB1D and <= 0xFDFF) or // Hebrew and Arabic presentation forms
        (>= 0xFE70 and <= 0xFEFC) or // Arabic presentation forms-B
        0x200F or 0x202B or 0x202E or // Right to left mark, embedding and override
        (>= 0x10E60 and <= 0x10E7F); // Rumi numerals

    internal readonly record struct Token(string Text, bool IsRightToLeft, int Group = 0);
}
