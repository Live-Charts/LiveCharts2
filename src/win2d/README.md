# Win2D backend (preview)

A LiveCharts rendering backend built on [Win2D](https://github.com/microsoft/Win2D) (Direct2D and
DirectWrite) for WinUI, as an alternative to SkiaSharp. It is a preview: it ships as prerelease
packages, apart from the stable LiveCharts releases, and the API can change. Tell us what you think in
the [LiveCharts2 issues](https://github.com/beto-rodriguez/LiveCharts2/issues).

## Install

```
dotnet add package LiveChartsCore.Win2D.WinUI --prerelease
```

The package brings the backend (`LiveChartsCore.Win2D`) and a preview build of `LiveChartsCore` of the
same version. It needs .NET 10, the Windows App SDK 1.8 or later and an app built for a platform (x64 or
ARM64), as Win2D asks: it ships a native library per platform.

| Project | What it is |
| --- | --- |
| `LiveChartsCore.Win2D` | The backend: drawing context, paints, geometries, series, axes, theme, tooltip, legend and in-memory (image) charts. It references `LiveChartsCore` only, no SkiaSharp. |
| `LiveChartsCore.Win2D.WinUI` | The WinUI controls (`CartesianChart`, `PieChart`, `PolarChart`, `SankeyChart`, `TreemapChart`, `GeoMap`), the XAML wrappers and markup extensions. The chart controls, pointer handling and XAML wrappers are the code the SkiaSharp WinUI package compiles, only the canvas (a Win2D `CanvasControl`) differs. |

Build with `dotnet build LiveCharts.Win2D.slnx` on Windows.

## Using it

The classes keep the names of the SkiaSharp backend in their own namespaces:
`LiveChartsCore.SkiaSharpView` becomes `LiveChartsCore.Win2D` and `LiveChartsCore.SkiaSharpView.WinUI`
becomes `LiveChartsCore.Win2D.WinUI`.

```xml
<Page xmlns:lvc="using:LiveChartsCore.Win2D.WinUI">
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

```csharp
LiveCharts.Configure(config => config.UseWin2DDefaults());
```

### Paints

The paints are Win2D paints, they take an `LvcColor` (`SolidColorPaint`, `LinearGradientPaint`,
`RadialGradientPaint`). The XAML markup extensions keep the SkiaSharp names for the common properties
(`Color`, `Colors`, `StrokeWidth`, `FontFamily`), so most XAML works with both backends. The rest use
the Win2D vocabulary:

| SkiaSharp | Win2D |
| --- | --- |
| `StrokeCap` (`SKStrokeCap`) | `StrokeCap` (`CanvasCapStyle`: `Flat`, `Round`, `Square`, `Triangle`) |
| `StrokeJoin` (`SKStrokeJoin`) | `StrokeJoin` (`CanvasLineJoin`) |
| `PathEffect = new DashEffect(...)`, `{lvc:Dashed}` | `DashArray` (pixels) and `DashOffset` |
| `ImageFilter = new DropShadow(...)`, `new Blur(...)` | `Effect = new DropShadow(dx, dy, blur, color)`, `new Blur(amount)`, `{lvc:DropShadowEffect}`, `{lvc:BlurEffect}` |
| `SKTypeface`, `FontWeight` (`SKFontStyleWeight`), `FontWidth`, `FontSlant` | `FontFamily`, `FontWeight` (a name or 1-999), `FontStretch` (`Condensed`, `Expanded`...), `FontStyle` |
| `TileMode` (`SKShaderTileMode`) | `EdgeBehavior` (`CanvasEdgeBehavior`) |

Code that builds paints in C# and wants to run on both backends can use the theme defaults or
`Paint.Parse("#hex")`, which asks the active backend for a solid color paint.

### Images

`Win2DCartesianChart`, `Win2DPieChart`, `Win2DPolarChart`, `Win2DSankeyChart`, `Win2DTreemapChart` and `Win2DGeoMap`
(namespace `LiveChartsCore.Win2D.InMemory`) draw a chart to a bitmap without a window, as the SkiaSharp
`SKCartesianChart` does: `GetImage()`, `GetPixels()`, `SaveImageAsync(path)`. Win2D falls back to its
software renderer when the machine has no usable GPU, `LiveChartsWin2D.ForceSoftwareRenderer` forces it.

### Maps

`GeoMap` and `HeatLandSeries` work as in SkiaSharp, with every projection (Mercator, orthographic, the
default equirectangular one), zoom, pan, the geo tooltip and custom GeoJSON maps. A land keeps its outline
in managed memory (`LandPath`) and turns it into a Direct2D geometry only when it changes, zoom and pan
transform the drawing session. The heat legend is `Win2DHeatLegend`.

### Moving from SkiaSharp

The backend has its own API for what draws: paints, effects, geometries and custom drawing. There is no
flat conversion from SkiaSharp code, the rest is shared.

- **Unchanged:** the core API (series, axes, data, mappers, events, tooltips and legends settings), the
  controls and their properties, and the paints XAML builds from color strings
  (`{lvc:SolidColorPaint Color='#1976D2', StrokeWidth=2}`).
- **Namespaces and setup:** `using:LiveChartsCore.Win2D.WinUI` in XAML, `LiveChartsCore.Win2D` in C#,
  and `AddWin2D()` and `AddWin2DDefaultTheme()` (or the light and dark ones) in `LiveCharts.Configure`.
  WinUI XAML names a control by its CLR namespace only (`using:`), so a page can't serve both backends.
- **Paints in C#:** they take an `LvcColor` (`new SolidColorPaint(LvcColor.Parse("#1976D2"))`,
  `new SolidColorPaint(Colors.Black.AsLvcColor(), 3)`), not an `SKColor`. The property names that differ
  are in the table above.
- **Custom drawing:** a geometry implements `IDrawnElement<Win2DDrawingContext>` and draws with the
  context (`DrawRectangle`, `DrawLine`, `DrawPath`) or its `DrawingSession`, where a SkiaSharp one
  implements `IDrawnElement<SkiaSharpDrawingContext>` and draws on an `SKCanvas`.
- **Images:** `Win2DCartesianChart` and friends instead of `SKCartesianChart`, `Win2DHeatLegend` instead
  of `SKHeatLegend`.

## Not supported yet

- The corner radius of the circular sankey nodes (Direct2D has no corner path effect).

LiveCharts has one backend per process: the provider and theme are global (`LiveCharts.DefaultSettings`),
so an app uses either the SkiaSharp or the Win2D backend.

## Samples and tests

- `samples/WinUISample/WinUISample.Win2D` has every page of the WinUI sample, written with the Win2D
  API: its own pages, the shared ViewModels (`samples/ViewModelsSamples`, linked in the project file) and
  Win2D versions of the ones that build SkiaSharp paints, geometries or visuals, at the same path in
  `ViewModels`.
- `samples/Win2DBenchmark` compares frame rates and app size with SkiaSharp.
