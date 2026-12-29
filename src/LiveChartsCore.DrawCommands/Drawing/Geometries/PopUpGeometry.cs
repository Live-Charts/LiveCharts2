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
using LiveChartsCore.Measure;

namespace LiveChartsCore.DrawCommands.Drawing.Geometries;

/// <summary>
/// Defines a pop-up geometry.
/// </summary>
public class PopUpGeometry : BoundedDrawnGeometry, IDrawnElement<CommandsDrawingContext>
{
    /// <summary>
    /// Gets or sets the wedge size.
    /// </summary>
    public double Wedge { get; set; } = 15;

    /// <summary>
    /// Gets or sets the wedge thickness, it controls the width of the wedge,
    /// the value is normalized, where 1 means the <see cref="Wedge"/> size, default is 2.
    /// </summary>
    public double WedgeThickness { get; set; } = 2;

    /// <summary>
    /// Gets or sets the border radius.
    /// </summary>
    public double BorderRadius { get; set; } = 10;

    /// <summary>
    /// Gets or sets the placement.
    /// </summary>
    public PopUpPlacement Placement { get; set; } = PopUpPlacement.Bottom;

    /// <inheritdoc cref="IDrawnElement{TDrawingContext}.Draw(TDrawingContext)" />
    public virtual void Draw(CommandsDrawingContext context)
    {
        var commands = context.Commands;
        commands.BeginPath();

        var wedge = (float)Wedge;
        var br = (float)BorderRadius;
        var wf = (float)WedgeThickness;
        var x = X + (Placement == PopUpPlacement.Right ? 1 : 0) * wedge;
        var y = Y + (Placement == PopUpPlacement.Bottom ? 1 : 0) * wedge;
        var w = Width - (Placement is PopUpPlacement.Right or PopUpPlacement.Left ? 1 : 0) * wedge;
        var h = Height - (Placement is PopUpPlacement.Bottom or PopUpPlacement.Top ? 1 : 0) * wedge;

        commands.MoveTo(x + br, y);

        if (Placement == PopUpPlacement.Bottom)
        {
            commands.LineTo(x + (w * 0.5f - wedge * wf * 0.5f), y);
            commands.LineTo(x + w * 0.5f, y - wedge);
            commands.LineTo(x + (w * 0.5f + wedge * wf * 0.5f), y);
        }

        commands.LineTo(x + w - br, y);
        commands.Arc(x + w - br, y, br, br, 270, 90);

        if (Placement == PopUpPlacement.Left)
        {
            commands.LineTo(x + w, y + (h * 0.5f - wedge * wf * 0.5f));
            commands.LineTo(x + w + wedge, y + h * 0.5f);
            commands.LineTo(x + w, y + (h * 0.5f + wedge * wf * 0.5f));
        }

        commands.LineTo(x + w, y + h - br);
        commands.Arc(x + w - br, y + h - br, br, br, 0, 90);

        if (Placement == PopUpPlacement.Top)
        {
            commands.LineTo(x + (w * 0.5f + wedge * wf * 0.5f), y + h);
            commands.LineTo(x + w * 0.5f, y + h + wedge);
            commands.LineTo(x + (w * 0.5f - wedge * wf * 0.5f), y + h);
        }

        commands.LineTo(x + br, y + h);
        commands.Arc(x, y + h - br, br, br, 90, 90);

        if (Placement == PopUpPlacement.Right)
        {
            commands.LineTo(x, y + (h * 0.5f + wedge * wf * 0.5f));
            commands.LineTo(x - wedge, y + h * 0.5f);
            commands.LineTo(x, y + (h * 0.5f - wedge * wf * 0.5f));
        }

        commands.LineTo(x, y + br);
        commands.Arc(x, y, br, br, 180, 90);

        commands.Close();
        commands.EndPath();

        context.Shape().DrawPath();
    }
}
