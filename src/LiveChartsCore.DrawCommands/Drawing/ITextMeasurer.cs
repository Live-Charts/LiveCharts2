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
/// Measures the texts, the only question this backend asks to the platform: it depends on the fonts of each one.
/// The answers do not depend on the size of the text, so they are asked once.
/// </summary>
public interface ITextMeasurer
{
    /// <summary>Gets the family used when a paint has none.</summary>
    string DefaultFamily { get; }

    /// <summary>Gets the heights of a font, at <see cref="LabelFont.MetricsSize"/>.</summary>
    /// <param name="family">The family.</param>
    /// <param name="weight">The weight.</param>
    /// <param name="slant">The slant.</param>
    FontMetrics GetMetrics(string family, int weight, int slant);

    /// <summary>Gets the width of each character of a text (a unicode code point), at <see cref="LabelFont.AdvancesSize"/>.</summary>
    /// <param name="family">The family.</param>
    /// <param name="weight">The weight.</param>
    /// <param name="slant">The slant.</param>
    /// <param name="text">The text.</param>
    int[] GetAdvances(string family, int weight, int slant, string text);

    /// <summary>Gets whether a font family can be used, a text with an unknown one uses the default family.</summary>
    /// <param name="family">The family.</param>
    bool HasFamily(string family);

    /// <summary>Gets another family for a text that has characters that the family of its paint can not draw.</summary>
    /// <param name="family">The family of the paint.</param>
    /// <param name="weight">The weight.</param>
    /// <param name="slant">The slant.</param>
    /// <param name="text">The text.</param>
    /// <returns>The family, or null when the text can be drawn, or when the painter finds the characters by itself.</returns>
    string? GetFallbackFamily(string family, int weight, int slant, string text) => null;
}
