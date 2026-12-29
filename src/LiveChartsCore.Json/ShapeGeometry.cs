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

namespace LiveChartsCore.Json;

/// <summary>
/// The shape of a point: any geometry of LiveCharts, or a SVG path. In C# the shape is an argument of the series,
/// LineSeries&lt;double, StarGeometry&gt;; here the series is always the same class, and this one draws the shape.
/// </summary>
/// <remarks>
/// It inherits <see cref="BaseRoundedRectangleGeometry"/> because a bar series gives its corners only to that type.
/// </remarks>
internal sealed class ShapeGeometry : BaseRoundedRectangleGeometry, IDrawnElement<CommandsDrawingContext>, IVariableSvgPath
{
    // a series only gives the "geometrySvg" to its shapes, so the name of a geometry travels there
    private const string NamePrefix = "geometry:";

    private BoundedDrawnGeometry? _shape;

    /// <summary>The value of "geometrySvg" that draws a geometry.</summary>
    public static string GetPath(string name) => NamePrefix + name;

    /// <summary>The name of a shape in <see cref="GetPath"/>, null when it is a SVG path.</summary>
    public static string? GetName(string? path) =>
        path is not null && path.StartsWith(NamePrefix, StringComparison.Ordinal) ? path[NamePrefix.Length..] : null;

    /// <inheritdoc cref="IVariableSvgPath.SVGPath"/>
    public string? SVGPath
    {
        get;
        set
        {
            if (value == field) return;
            field = value;
            _shape = null;
        }
    }

    /// <summary>A geometry by its name, null when there is no geometry with that name.</summary>
    public static BoundedDrawnGeometry? Create(string name) => name switch
    {
        "circle" => new CircleGeometry(),
        "cross" => new CrossGeometry(),
        "diamond" => new DiamondGeometry(),
        "heart" => new HeartGeometry(),
        "oval" => new OvalGeometry(),
        "rectangle" => new RectangleGeometry(),
        "roundedRectangle" => new RoundedRectangleGeometry(),
        "star" => new StarGeometry(),
        _ => null
    };

    /// <inheritdoc cref="IDrawnElement{TDrawingContext}.Draw(TDrawingContext)" />
    public void Draw(CommandsDrawingContext context)
    {
        var shape = _shape ??= SVGPath is { } path && !path.StartsWith(NamePrefix, StringComparison.Ordinal)
            ? new VariableSVGPathGeometry { SVGPath = path }
            : Create(SVGPath?[NamePrefix.Length..] ?? "circle")!;

        // this geometry has the animations, the other one is only drawn with the values of this frame
        (shape.X, shape.Y, shape.Width, shape.Height) = (X, Y, Width, Height);
        if (shape is BaseRoundedRectangleGeometry rounded) rounded.BorderRadius = BorderRadius;

        ((IDrawnElement<CommandsDrawingContext>)shape).Draw(context);
    }
}
