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
using LiveChartsCore.DrawCommands.Drawing;

namespace LiveChartsCore.DrawCommands.Painting.ImageFilters;

/// <summary>
/// Creates a drop shadow image filter.
/// </summary>
/// <seealso cref="ImageFilter" />
/// <remarks>
/// Initializes a new instance of the <see cref="DropShadow"/> class.
/// </remarks>
/// <param name="dx">The dx.</param>
/// <param name="dy">The dy.</param>
/// <param name="sigmaX">The sigma x.</param>
/// <param name="sigmaY">The sigma y.</param>
/// <param name="color">The color.</param>
public class DropShadow(
    float dx,
    float dy,
    float sigmaX,
    float sigmaY,
    LvcColor color)
        : ImageFilter(s_key)
{
    internal static object s_key = new();

    // internal so the drawing context can floor a per-element shadow at the paint's own shadow.
    internal float Dx { get; } = dx;
    internal float Dy { get; } = dy;
    internal float SigmaX { get; } = sigmaX;
    internal float SigmaY { get; } = sigmaY;
    internal LvcColor Color { get; } = color;

    /// <inheritdoc cref="ImageFilter.Write(CommandsWriter)"/>
    protected internal override int Write(CommandsWriter commands) =>
        commands.DropShadow(Dx, Dy, SigmaX, SigmaY, Color);

    /// <inheritdoc cref="ImageFilter.Transitionate(float, ImageFilter)"/>
    protected override ImageFilter Transitionate(float progress, ImageFilter target)
    {
        var dropShadow = (DropShadow)target;

        return new DropShadow(
            Dx + (dropShadow.Dx - Dx) * progress,
            Dy + (dropShadow.Dy - Dy) * progress,
            SigmaX + (dropShadow.SigmaX - SigmaX) * progress,
            SigmaY + (dropShadow.SigmaY - SigmaY) * progress,
            new LvcColor(
                (byte)(Color.R + (dropShadow.Color.R - Color.R) * progress),
                (byte)(Color.G + (dropShadow.Color.G - Color.G) * progress),
                (byte)(Color.B + (dropShadow.Color.B - Color.B) * progress),
                (byte)(Color.A + (dropShadow.Color.A - Color.A) * progress)));
    }
}
