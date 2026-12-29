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

namespace LiveChartsCore.DrawCommands.Painting;

/// <summary>
/// A gradient in pixels, ready to be drawn.
/// </summary>
/// <param name="start">The start of a linear gradient, the center of a radial one.</param>
/// <param name="end">The end of a linear gradient.</param>
/// <param name="radius">The radius of a radial gradient, null when it is linear.</param>
/// <param name="colors">The colors.</param>
/// <param name="positions">The position of each color from 0 to 1, null to space them equally.</param>
/// <param name="tileMode">What to draw out of the gradient.</param>
public sealed class Gradient(
    LvcPoint start, LvcPoint end, float? radius, LvcColor[] colors, float[]? positions, GradientTileMode tileMode)
{
    /// <summary>Gets the start of a linear gradient, the center of a radial one.</summary>
    public LvcPoint Start { get; } = start;

    /// <summary>Gets the end of a linear gradient.</summary>
    public LvcPoint End { get; } = end;

    /// <summary>Gets the radius of a radial gradient, null when it is linear.</summary>
    public float? Radius { get; } = radius;

    /// <summary>Gets the colors.</summary>
    public LvcColor[] Colors { get; } = colors;

    /// <summary>Gets the position of each color, null when they are spaced equally.</summary>
    public float[]? Positions { get; } = positions;

    /// <summary>Gets what to draw out of the gradient.</summary>
    public GradientTileMode TileMode { get; } = tileMode;
}
