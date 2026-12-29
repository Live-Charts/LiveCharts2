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

using LiveChartsCore.DrawCommands.Drawing;

namespace LiveChartsCore.JavaScript;

/// <summary>
/// The page measures the texts, with the same fonts that it draws.
/// </summary>
internal sealed class PageTexts : ITextMeasurer
{
    /// <inheritdoc/>
    public string DefaultFamily => field ??= Page.GetDefaultFamily();

    /// <inheritdoc/>
    public bool HasFamily(string family) => Page.HasFamily(family);

    /// <inheritdoc/>
    public FontMetrics GetMetrics(string family, int weight, int slant)
    {
        var m = Page.GetMetrics(family, weight, slant);
        return new((float)m[0], (float)m[1], (float)m[2], (float)m[3]);
    }

    /// <inheritdoc/>
    public int[] GetAdvances(string family, int weight, int slant, string text) =>
        Page.GetAdvances(family, weight, slant, text);
}
