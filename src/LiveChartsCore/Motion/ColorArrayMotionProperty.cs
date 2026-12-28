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

namespace LiveChartsCore.Motion;

/// <summary>
/// Defines a motion property for an array of colors, it only animates when both arrays have the same length.
/// </summary>
/// <param name="defaultValue">The default value.</param>
public class ColorArrayMotionProperty(LvcColor[]? defaultValue = null)
    : MotionProperty<LvcColor[]>(defaultValue ?? [])
{
    /// <inheritdoc cref="MotionProperty{T}.CanTransitionate"/>
    protected override bool CanTransitionate =>
        FromValue is not null && ToValue is not null && FromValue.Length == ToValue.Length;

    /// <inheritdoc cref="MotionProperty{T}.OnGetMovement(float)" />
    protected override LvcColor[] OnGetMovement(float progress)
    {
        var (from, to) = (FromValue!, ToValue!);
        var result = new LvcColor[to.Length];

        for (var i = 0; i < to.Length; i++)
            result[i] = new LvcColor(
                (byte)(from[i].R + progress * (to[i].R - from[i].R)),
                (byte)(from[i].G + progress * (to[i].G - from[i].G)),
                (byte)(from[i].B + progress * (to[i].B - from[i].B)),
                (byte)(from[i].A + progress * (to[i].A - from[i].A)));

        return result;
    }
}
