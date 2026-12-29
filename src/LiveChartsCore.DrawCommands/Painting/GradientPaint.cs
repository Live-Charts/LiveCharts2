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

namespace LiveChartsCore.DrawCommands.Painting;

/// <summary>
/// The base of the gradients.
/// </summary>
/// <param name="tileMode">What to draw out of the gradient.</param>
public abstract class GradientPaint(GradientTileMode tileMode) : CommandsPaint
{
    private Gradient? _gradient;

    internal GradientTileMode TileMode { get; } = tileMode;

    /// <summary>Gets the gradient in pixels.</summary>
    /// <param name="area">The area that the gradient fills.</param>
    protected abstract Gradient GetGradient(LvcRectangle area);

    internal override void OnPaintStarted(DrawingContext drawingContext, IDrawnElement? drawnElement)
    {
        var context = (CommandsDrawingContext)drawingContext;
        var gradient = GetGradient(context.Commands.GetClip());

        // the same one is written once per frame
        if (_gradient is null || !IsEqual(_gradient, gradient)) _gradient = gradient;
        context.ActiveStyle = GetStyle(new(0, 0, 0, 255), drawnElement) with { Gradient = _gradient };
    }

    internal override void ApplyOpacityMask(DrawingContext context, float opacity, IDrawnElement? drawnElement)
    {
        if (opacity > 0.99) return;
        SetOpacity(context, (byte)(255 * opacity));
    }

    internal override void RestoreOpacityMask(DrawingContext context, float opacity, IDrawnElement? drawnElement) =>
        SetOpacity(context, 255);

    // the alpha of the color is the opacity of the gradient
    private static void SetOpacity(DrawingContext context, byte opacity)
    {
        var commands = (CommandsDrawingContext)context;
        commands.ActiveStyle = commands.ActiveStyle with { Color = new(0, 0, 0, opacity) };
    }

    private static bool IsEqual(Gradient a, Gradient b) =>
        a.Start == b.Start && a.End == b.End && a.Radius == b.Radius && a.Colors == b.Colors && a.Positions == b.Positions;
}
