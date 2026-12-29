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
using LiveChartsCore.DrawCommands.Drawing.Geometries;
using LiveChartsCore.DrawCommands.Drawing.Layouts;

namespace LiveChartsCore.Json;

/// <summary>
/// The label of a point: a text, or the element of the "dataLabel" of the series. In C# it is an argument of the series, a class
/// that inherits <see cref="LabelGeometry"/> and draws something else; here the series is always the same class.
/// </summary>
internal sealed class PointLabel : LabelGeometry
{
    // a layout moves its children, and draws them with their own paints
    private AbsoluteLayout? _content;

    /// <summary>Sets what is drawn in the place of the text.</summary>
    public void SetContent(IDrawnElement<CommandsDrawingContext> element) => _content = new() { Children = [element] };

    /// <inheritdoc cref="IDrawnElement{TDrawingContext}.Draw(TDrawingContext)" />
    public override void Draw(CommandsDrawingContext context)
    {
        if (_content is null)
        {
            base.Draw(context);
            return;
        }

        (_content.X, _content.Y) = (X, Y);
        _content.Draw(context);
    }
}
