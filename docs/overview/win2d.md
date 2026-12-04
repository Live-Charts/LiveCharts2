<!--
To get help on editing this file, see {{ source_url }}docs/readme.md
-->

# Win2D backend (preview)

LiveCharts draws with SkiaSharp. On WinUI it can also draw with [Win2D](https://github.com/microsoft/Win2D),
Microsoft's library over Direct2D and DirectWrite: the charts render on the GPU through the same stack
WinUI uses, and the app doesn't ship the SkiaSharp native library.

:::tip
The Win2D backend is a preview. It ships as prerelease packages, apart from the stable LiveCharts
releases, and its API can change. Tell us what you think in the
[LiveCharts2 issues](https://github.com/Live-Charts/LiveCharts2/issues); that decides whether it becomes
a stable package.
:::

## Install

Install the `LiveChartsCore.Win2D.WinUI` package, with prereleases included:

```bash
dotnet add package LiveChartsCore.Win2D.WinUI --prerelease
```

It replaces `LiveChartsCore.SkiaSharpView.WinUI`, don't install both: LiveCharts has one backend per
process. The package brings the backend (`LiveChartsCore.Win2D`) and a preview build of `LiveChartsCore`
of the same version. It needs .NET 10, the Windows App SDK 1.8 or later and an app built for a platform
(x64 or ARM64), as Win2D asks: it ships a native library per platform.

## Use it

The controls and classes keep their names, in their own namespaces: `LiveChartsCore.SkiaSharpView`
becomes `LiveChartsCore.Win2D` and `LiveChartsCore.SkiaSharpView.WinUI` becomes
`LiveChartsCore.Win2D.WinUI`.

```xml
<Page
    x:Class="MyApp.MainPage"
    xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
    xmlns:lvc="using:LiveChartsCore.Win2D.WinUI">

    <lvc:CartesianChart>
        <lvc:CartesianChart.Series>
            <lvc:SeriesCollection>
                <lvc:XamlLineSeries
                    Values="{Binding Values}"
                    Stroke="{lvc:SolidColorPaint Color='#1976D2', StrokeWidth=2}" />
            </lvc:SeriesCollection>
        </lvc:CartesianChart.Series>
    </lvc:CartesianChart>

</Page>
```

The charts set up the backend, the default theme and the mappers the first time one is created. To set
them yourself, call `LiveCharts.Configure` when the app starts, with the Win2D versions of the SkiaSharp
methods:

```csharp
using LiveChartsCore;
using LiveChartsCore.Win2D;

LiveCharts.Configure(config => config
    .AddWin2D()                 // AddSkiaSharp() in the SkiaSharp backend
    .AddDefaultMappers()
    .AddWin2DDefaultTheme());   // or AddWin2DLightTheme(), AddWin2DDarkTheme()
```

WinUI XAML names a control by its CLR namespace only (`using:`), so a page uses one backend: moving a page
to Win2D means changing its `using:` namespace.

## What changes

The core API is the same: series, axes, data, mappers, events, and the tooltip and legend settings. So
are the controls and their properties, and the paints XAML builds from color strings
(`{lvc:SolidColorPaint Color='#1976D2', StrokeWidth=2}`). What draws has its own API: paints, effects,
geometries and custom drawing, there is no flat conversion from SkiaSharp code.

### Paints

The paints take an `LvcColor` instead of an `SKColor`:

```csharp
using LiveChartsCore.Drawing;
using LiveChartsCore.Win2D.Painting;
using Microsoft.UI;

var stroke = new SolidColorPaint(LvcColor.Parse("#1976D2"), 3);
var fill = new SolidColorPaint(Colors.Black.AsLvcColor());
```

`SolidColorPaint`, `LinearGradientPaint` and `RadialGradientPaint` exist in both backends. In XAML the
markup extensions keep the SkiaSharp names for the common properties (`Color`, `Colors`, `StrokeWidth`,
`FontFamily`), the rest use the Win2D vocabulary:

| SkiaSharp | Win2D |
| --- | --- |
| `StrokeCap` (`SKStrokeCap`) | `StrokeCap` (`CanvasCapStyle`: `Flat`, `Round`, `Square`, `Triangle`) |
| `StrokeJoin` (`SKStrokeJoin`) | `StrokeJoin` (`CanvasLineJoin`) |
| `PathEffect = new DashEffect(...)`, `{lvc:Dashed}` | `DashArray` (pixels) and `DashOffset` |
| `ImageFilter = new DropShadow(...)`, `new Blur(...)` | `Effect = new DropShadow(dx, dy, blur, color)`, `new Blur(amount)`, `{lvc:DropShadowEffect}`, `{lvc:BlurEffect}` |
| `SKTypeface`, `FontWeight` (`SKFontStyleWeight`), `FontWidth`, `FontSlant` | `FontFamily`, `FontWeight` (a name or 1-999), `FontStretch` (`Condensed`, `Expanded`...), `FontStyle` |
| `TileMode` (`SKShaderTileMode`) | `EdgeBehavior` (`CanvasEdgeBehavior`) |

```xml
<lvc:XamlLineSeries
    Values="{Binding Values}"
    Stroke="{lvc:SolidColorPaint Color='#1976D2', StrokeWidth=3, DashArray='6, 6', StrokeCap=Round}" />
```

Code that builds paints and must run on both backends can use the theme defaults, or
`Paint.Parse("#1976D2")`, which asks the active backend for a solid color paint.

### Custom drawing

A custom geometry implements `IDrawnElement<Win2DDrawingContext>` instead of
`IDrawnElement<SkiaSharpDrawingContext>`, and draws with the context (`DrawRectangle`, `DrawLine`,
`DrawEllipse`, `DrawPath`) or with its Win2D `DrawingSession`, where a SkiaSharp geometry draws on an
`SKCanvas`. See the [Win2D documentation](https://microsoft.github.io/Win2D/WinUI3/html/Introduction.htm)
for the drawing session.

### Charts as images

`Win2DCartesianChart`, `Win2DPieChart`, `Win2DPolarChart`, `Win2DSankeyChart`, `Win2DTreemapChart` and
`Win2DGeoMap` (namespace `LiveChartsCore.Win2D.InMemory`) replace `SKCartesianChart` and the others: they
draw a chart to a bitmap without a window, with `GetImage()`, `GetPixels()` and `SaveImageAsync(path)`.
Win2D falls back to its software renderer when the machine has no usable GPU, and
`LiveChartsWin2D.ForceSoftwareRenderer` forces it. The heat legend of a map is `Win2DHeatLegend`.

## Not supported yet

- The corner radius of the circular sankey nodes: Direct2D has no corner path effect.

## Samples

Every WinUI sample of these docs is also written for the Win2D backend, in the
[WinUISample.Win2D](https://github.com/Live-Charts/LiveCharts2/tree/feat/win2d-backend/samples/WinUISample/WinUISample.Win2D)
app, on the branch of the preview.
