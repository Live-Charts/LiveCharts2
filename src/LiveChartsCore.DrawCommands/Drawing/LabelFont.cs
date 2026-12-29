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
/// The font of a label.
/// </summary>
/// <param name="Family">The family.</param>
/// <param name="Weight">The weight, 400 is normal and 700 is bold.</param>
/// <param name="Slant">The slant, 0 is normal and 1 is italic.</param>
/// <param name="Size">The size.</param>
public readonly record struct LabelFont(string Family, int Weight, int Slant, float Size)
{
    /// <summary>The size of the font <see cref="ITextMeasurer.GetAdvances"/> measures with.</summary>
    public const int AdvancesSize = 512;

    /// <summary>The size of the font <see cref="ITextMeasurer.GetMetrics"/> measures with.</summary>
    public const int MetricsSize = 2048;
}
