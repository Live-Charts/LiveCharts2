# LiveChartsCore.DrawCommands

A backend that does not draw. It writes what must be drawn as a list of numbers, the *frame*, and a small *painter* draws
it with the graphics library of a platform.

> Work in progress, this package is not published. It supports the cartesian series, without texts.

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

Some things are defined once and then used by their id: paths, gradients, shadows, blurs and dashes. This is a triangle:

```
16, 0, 10,  1, 0, 0,  2, 50, 0,  2, 25, 40,  5         Path: id, count of numbers, move, line, line, close
55, 0, 1, 1, 0, 0                                      DrawPath: id, scale x, scale y, x, y
```

A SVG path is written with the same steps, so a painter does not need to know SVG.

[DrawCommand.cs](Drawing/DrawCommand.cs) has all the commands and their arguments. A frame does not depend on the ones
before it, and it starts with the version of the format.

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
