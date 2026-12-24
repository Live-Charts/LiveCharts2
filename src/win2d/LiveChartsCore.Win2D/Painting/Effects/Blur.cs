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

using LiveChartsCore.Win2D.Drawing;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Effects;

namespace LiveChartsCore.Win2D.Painting.Effects;

/// <summary>
/// Blurs the content.
/// </summary>
/// <param name="amount">The standard deviation of the gaussian blur, in pixels.</param>
public class Blur(float amount) : Win2DEffect
{
    /// <summary>Gets the amount of blur.</summary>
    public float Amount { get; } = amount;

    /// <inheritdoc />
    public override void Draw(Win2DDrawingContext context, CanvasCommandList content)
    {
        var blur = new GaussianBlurEffect { Source = content, BlurAmount = Amount };
        context.KeepUntilEndOfFrame(blur);
        context.DrawingSession.DrawImage(blur);
    }
}
