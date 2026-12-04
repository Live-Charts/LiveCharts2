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

using System.Numerics;
using LiveChartsCore.Drawing;
using LiveChartsCore.Win2D.Drawing;
using LiveChartsCore.Win2D.Painting;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Effects;

namespace LiveChartsCore.Win2D.Painting.Effects;

/// <summary>
/// Draws a blurred shadow under the content.
/// </summary>
/// <param name="dx">The horizontal offset of the shadow.</param>
/// <param name="dy">The vertical offset of the shadow.</param>
/// <param name="blur">The blur, the standard deviation of the gaussian blur in pixels.</param>
/// <param name="color">The color of the shadow.</param>
public class DropShadow(float dx, float dy, float blur, LvcColor color) : Win2DEffect
{
    /// <summary>Gets the horizontal offset.</summary>
    public float Dx { get; } = dx;

    /// <summary>Gets the vertical offset.</summary>
    public float Dy { get; } = dy;

    /// <summary>Gets the blur.</summary>
    public float Blur { get; } = blur;

    /// <summary>Gets the color.</summary>
    public LvcColor Color { get; } = color;

    /// <inheritdoc />
    public override void Draw(Win2DDrawingContext context, CanvasCommandList content)
    {
        var shadow = new ShadowEffect
        {
            Source = content,
            BlurAmount = Blur,
            ShadowColor = Color.AsWinColor()
        };
        context.KeepUntilEndOfFrame(shadow);

        context.DrawingSession.DrawImage(shadow, new Vector2(Dx, Dy));
        context.DrawingSession.DrawImage(content);
    }
}
