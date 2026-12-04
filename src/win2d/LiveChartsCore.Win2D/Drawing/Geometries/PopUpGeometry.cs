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

namespace LiveChartsCore.Win2D.Drawing.Geometries;

/// <summary>The rounded box with a wedge that tooltips draw.</summary>
public class PopUpGeometry : BoundedDrawnGeometry, IDrawnElement<Win2DDrawingContext>
{
    /// <summary>Gets or sets the size of the wedge.</summary>
    public double Wedge { get; set; } = 15;

    /// <summary>Gets or sets the thickness of the wedge.</summary>
    public double WedgeThickness { get; set; } = 2;

    /// <summary>Gets or sets the radius of the corners.</summary>
    public double BorderRadius { get; set; } = 10;

    /// <summary>Gets or sets where the wedge points.</summary>
    public PopUpPlacement Placement { get; set; } = PopUpPlacement.Bottom;

    /// <inheritdoc cref="IDrawnElement{TDrawingContext}.Draw(TDrawingContext)" />
    public virtual void Draw(Win2DDrawingContext context)
    {
        var wedge = (float)Wedge;
        var br = (float)BorderRadius;
        var wf = (float)WedgeThickness;

        var x = X + (Placement == PopUpPlacement.Right ? 1 : 0) * wedge;
        var y = Y + (Placement == PopUpPlacement.Bottom ? 1 : 0) * wedge;
        var w = Width - (Placement is PopUpPlacement.Right or PopUpPlacement.Left ? 1 : 0) * wedge;
        var h = Height - (Placement is PopUpPlacement.Bottom or PopUpPlacement.Top ? 1 : 0) * wedge;

        context.DrawPath(path =>
        {
            path.MoveTo(x + br, y);

            if (Placement == PopUpPlacement.Bottom)
            {
                path.LineTo(x + (w * 0.5f - wedge * wf * 0.5f), y);
                path.LineTo(x + w * 0.5f, y - wedge);
                path.LineTo(x + (w * 0.5f + wedge * wf * 0.5f), y);
            }

            path.LineTo(x + w - br, y);
            path.ArcTo(x + w - br, y, br, br, 270, 90);

            if (Placement == PopUpPlacement.Left)
            {
                path.LineTo(x + w, y + (h * 0.5f - wedge * wf * 0.5f));
                path.LineTo(x + w + wedge, y + h * 0.5f);
                path.LineTo(x + w, y + (h * 0.5f + wedge * wf * 0.5f));
            }

            path.LineTo(x + w, y + h - br);
            path.ArcTo(x + w - br, y + h - br, br, br, 0, 90);

            if (Placement == PopUpPlacement.Top)
            {
                path.LineTo(x + (w * 0.5f + wedge * wf * 0.5f), y + h);
                path.LineTo(x + w * 0.5f, y + h + wedge);
                path.LineTo(x + (w * 0.5f - wedge * wf * 0.5f), y + h);
            }

            path.LineTo(x + br, y + h);
            path.ArcTo(x, y + h - br, br, br, 90, 90);

            if (Placement == PopUpPlacement.Right)
            {
                path.LineTo(x, y + (h * 0.5f + wedge * wf * 0.5f));
                path.LineTo(x - wedge, y + h * 0.5f);
                path.LineTo(x, y + (h * 0.5f - wedge * wf * 0.5f));
            }

            path.LineTo(x, y + br);
            path.ArcTo(x, y, br, br, 180, 90);
            path.Close();
        });
    }
}
