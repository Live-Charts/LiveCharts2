# LiveChartsCore.DrawCommands

A backend that does not draw. It writes what must be drawn as a list of numbers, the *frame*, and a small *painter* draws
it with the graphics library of a platform.

> Work in progress, this package is not published. It supports all the charts: cartesian, pie, polar, maps, sankeys and treemaps, with their tooltips, legends and themes.

## How it works

```
data -> LiveChartsCore (the same engine) -> a frame of drawing commands -> painter
```

The core calculates everything: the axes, the positions, the colors and the animations. The geometries of this backend
inherit the ones of the core, and only override `Draw`:

```csharp
public class RectangleGeometry : BoundedDrawnGeometry, IDrawnElement<CommandsDrawingContext>
{
    public virtual void Draw(CommandsDrawingContext context) =>
        context.Shape().Rectangle(X, Y, Width, Height);
}
```

## The frame

Each command is its number and then its arguments, all of them are `float`. A blue rectangle is:

```
20, 0, 33, 150, 243, 255, 1, 0, 0, 0, 1, -1, -1, -1    Paint: fill, r, g, b, a, thickness, cap, join, miter,
                                                       smooth edges, no gradient, no filter, no dashes
50, 10, 20, 110, 70                                    Rectangle: left, top, right, bottom
```

Some things are defined once and then used by their id: paths, gradients, shadows, blurs, dashes and fonts. This is a triangle:

```
16, 0, 10,  1, 0, 0,  2, 50, 0,  2, 25, 40,  5         Path: id, count of numbers, move, line, line, close
55, 0, 1, 1, 0, 0                                      DrawPath: id, scale x, scale y, x, y
```

A SVG path is written with the same steps, so a painter does not need to know SVG.

[DrawCommand.cs](Drawing/DrawCommand.cs) has all the commands and their arguments. A frame does not depend on the ones
before it, and it starts with the version of the format.

## The texts

The size of a text depends on the fonts of each platform, it is the only thing this backend asks for. A platform implements
[ITextMeasurer.cs](Drawing/ITextMeasurer.cs), and gives it when the app starts:

```csharp
LiveChartsDrawCommands.Configure(config => config.UseDefaults(new MyTextMeasurer()));
```

The backend splits the text in lines and words, and places them. The painter only draws a word at a point, this is "Hi":

```
17, 0, 400, 0, 16, 5, 65, 114, 105, 97, 108            Font: id, weight, italic, size, count, A, r, i, a, l
56, 0, 10, 30, 0, 2, 72, 11.5, 105, 3.6                Text: font, x, y, right to left, count, H, its width, i, its width
```

A painter that places the characters by itself, as a browser does, does not need the widths.

## A painter

A painter reads the numbers in order and calls its graphics library. It knows nothing about series or axes, so it does not
change when LiveCharts adds one. [SkiaPainter.cs](../../tests/DrawCommandsTests/SkiaPainter.cs), used by the tests, is a
complete example.

## A chart

There is no user interface in this package. The control of a platform tells the chart its size and its pointer, and asks for
a frame each time the screen refreshes:

```csharp
var writer = new CommandsWriter();
var chart = new CartesianChart
{
    Series = [new ColumnSeries<double> { Values = [2, 5, 4], Fill = new SolidColorPaint(new(33, 150, 243)) }]
};

chart.Resize(600, 400);
chart.Load();

// when the screen refreshes, false means that the last frame is still valid
if (chart.DrawFrame(writer)) painter.Paint(canvas, writer.Frame);

// when the pointer moves
chart.PointerMove(x, y);
```

The settings of this backend are in `LiveChartsDrawCommands.Configure`, so its charts can be used next to the ones of
SkiaSharp in the same app.
