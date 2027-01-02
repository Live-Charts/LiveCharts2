# LiveChartsCore.JavaScript

LiveCharts for JavaScript. It is the same C# code of the other platforms, compiled to a `.wasm`: a page gives it the
[JSON of a chart](../LiveChartsCore.Json/README.md), and gets [what must be drawn](../LiveChartsCore.DrawCommands/README.md).

> Work in progress, it is not published.

```
JSON -> LiveCharts.wasm -> a frame of drawing commands -> js/painter.js, in a canvas
```

## Build

The compiler is [NetWasm](https://github.com/zion-sati/netwasm). It needs the .NET SDK 10.0.303, or a newer one, so this folder has its
own `global.json`: run the command here.

```bash
cd src/LiveChartsCore.JavaScript
dotnet publish -c Release -o out
```

The files are in `out/browser`, a page needs all of them. This project is not in the solutions, only who builds it needs that SDK and the compiler. NuGet
downloads the compiler, it is free for small companies and open source, but it is not MIT: read
[its license](https://github.com/zion-sati/netwasm) before you use it. The license is for who compiles, a page that uses the `.wasm`
does not need it.

## Use

```html
<canvas id="canvas" style="width: 600px; height: 400px"></canvas>

<script type="module">
  import { JsonChart } from './livecharts.js';

  const chart = await JsonChart.load(document.getElementById('canvas'), {
    series: [{ type: 'column', id: 'sales', values: [2, 5, 4] }],
    yAxes: [{ labeler: '@money' }],
    pointerPressed: '@pressed'
  }, {
    money: value => `$${value}`,
    pressed: ({ chart, pointerPosition }) => console.log(chart.scalePixelsToData(pointerPosition))
  });

  chart.get('sales').values.add(7);
</script>
```

The chart has the size of the canvas, and follows it. A JSON with an error is an error of `load`, the message says the place.
[livecharts.d.ts](js/livecharts.d.ts) has the types.

[JavaScriptSample](../../samples/JavaScriptSample) has the samples of the other platforms.

### Change the chart

`chart.get('id')` gives an object of the JSON by its `id`, and `chart.view` is the chart. The names are the ones of C#:

```js
const axis = chart.get('x');
axis.minLimit = -0.5;
axis.labelsPaint = '#f00';
console.log(axis.minLimit);

const { values } = chart.get('sales');
values.add(5);              // also insert(index, item), removeAt(index), clear()
values[0] = 3;
values[1].value = 8;        // an object, when the values are objects
console.log(values.length, values.map(x => x * 2)); // it is read as an array

chart.view.series.add({ type: 'line', values: [1, 2] });
```

What is read of a list is a copy, `values.push(5)` is an error. `chart.unload()` removes the chart, when its canvas is not in the page
anymore.

`SharedAxes.set(chart.get('x'), other.get('x'))` gives the same limits to the axes of two charts, also when one of them zooms.

### The wheel and the fingers

| | The zoom and the pan are off | They are on |
|---|---|---|
| The wheel | scrolls the page | zooms the chart, with only the pan it scrolls the page |
| A finger that goes up or down | scrolls the page | pans the chart |
| A finger that goes sideways | moves the tooltip | pans the chart |
| Two fingers | zoom the page | zoom the chart |

They are off by default, see `zoomMode`, and `interactionMode` in a map. To change what the fingers do in a chart without zoom, set
[touch-action](https://developer.mozilla.org/docs/Web/CSS/touch-action) in the `style` of the canvas before the chart is loaded.

### Functions

The JSON names a function, `"@money"`, and the function goes with the chart. It receives the same as in C#:

| In the JSON | In JavaScript |
|---|---|
| `labeler`, `dateFormatter`, `timeFormatter` | `value => text`: a number, a `Date`, or milliseconds |
| `dataLabelsFormatter`, `yToolTipLabelFormatter`, ... | `point => text` |
| `pointMeasured`, `pointCreated`, ... | `point => { point.visual.fill = '#f00'; }` |
| `mapping` | `(model, index) => ({ x: index, y: model.people })`, also `weight`, or `high`, `open`, `close`, `low`; null is a gap |
| `easingFunction` | `progress => progress`, from 0 to 1 |
| `pointerPressed`, `pointerMove`, `pointerReleased` | `({ chart, pointerPosition }) => { }` |
| `dataPointerDown` | `points => { }` |
| `hoveredPointsChanged` | `({ chart, newPoints, oldPoints }) => { }` |
| `updateStarted` | `({ chart }) => { }` |
| `visualElementsPointerDown` | `({ chart, pointerLocation, visualElements, closestToPointerVisualElement }) => { }` |
| `pointerDown`, of a visual | `({ chart, pointerLocation, visualElement }) => { }` |
| `labelMapper`, of a sankey | `node => text`, a node has its `name` |
| `nodeColorMapper`, `linkColorMapper`, of a sankey | `node => '#f00'`, `({ source, target, weight }) => '#f00'` |
| a text or a color of a tooltip, or of a `dataLabel` | `point => text`, or `points => text` in the `content` of a tooltip |

A map only has `dataPointerDown`, `hoveredPointsChanged` and `visualElementsPointerDown`, the events that the map of C#
raises. The `model` of its points is the land, `{ name, shortName }`.

A point has `value`, `index`, `model` (the item of the values), `series`, `visual` (the shape) and `label`. The shape and the label are
the real ones:

```js
point.visual.fill = '#f00';           // null is the paint of the series again
point.visual.setState('Danger');      // one of the "visualStates" of the series, and clearState
point.visual.setTransition({ duration: 800, easing: 'bounceOut' }); // or a function
```

When a function fails, the console has its error, only the first time, and the chart goes on without the result.

### Dates and cultures

A chart has no time zones, as in C#. A `Date` is the date and the hour that the user sees, when it is written and when it is read.

The culture is the one of the browser, `"culture": "es-ES"` also sets the side where a tooltip starts. `getCulture('es-ES')` gives its
texts, to change some of them.

### Browsers

It works in Chrome and Edge 137, Firefox 131, Safari 18.4, and newer: the `.wasm` uses the exceptions of WebAssembly, older browsers do
not have them. For the same reason, the tests need Node.js 25 or newer.

## The painter

[painter.js](js/painter.js) reads the numbers of a [frame](../LiveChartsCore.DrawCommands/Drawing/DrawCommand.cs) and draws them, it
knows nothing about series or axes. [texts.js](js/texts.js) measures the texts with the same fonts. It draws the same as SkiaSharp,
with these differences:

- A blur, or a shadow, has one size. When `x` and `y` are different, it uses the average.
- A browser finds a font for each letter, SkiaSharp uses one for all the text.
- Safari can not blur a shape with a gradient, it draws it without the blur. Its blurred shadow of a dashed line has other dashes in
  a screen with more than one pixel per unit.

## How it works

A chart is a number in the `.wasm`. [Exports.cs](Exports.cs) has the functions that a page can call, and [Host.cs](Host.cs) has what
LiveCharts asks to the page: a frame, the size of a text, or to call a function. They are only the door, what the functions do is in
[_Shared.Exports](../_Shared.Exports), and it does not depend on JavaScript. The code of the charts is the same as in the other platforms, the
animations, the tooltips and the zoom use the timers of .NET.

The world map is not in the `.wasm`, it is `world.geojson`, next to it. [maps.js](js/maps.js) downloads it, once, when a chart is a map
without an `activeMap`.

[wasm.js](js/wasm.js) opens the `.wasm`. NetWasm also writes its own scripts next to it (`LiveCharts.mjs` and the `netwasm.*` files),
but they are for any program and they are larger, a page does not need them. `wasm.js` follows the internal rules of a version of
NetWasm: when the version changes in the project, run all the tests.

When JavaScript reads an object, it gets the number of the object of C# ([Objects.cs](../_Shared.Exports/Objects.cs)), and
[objects.js](js/objects.js) asks for each property. C# only keeps the object while it is in the chart.

## Tests

[JavaScriptTests](../../tests/JavaScriptTests) create the same charts with .NET and with the `.wasm`, and compare the numbers of the
frames. They need Node.js, and the `.wasm` in `out`:

```bash
dotnet run --project tests/JavaScriptTests
```

[JavaScriptPainterTests](../../tests/JavaScriptPainterTests) paint the same frames with SkiaSharp and in a browser, and compare the
images. They need Chrome or Edge, but not the `.wasm`:

```bash
dotnet run --project tests/JavaScriptPainterTests
```

[JavaScriptApiTests](../../tests/JavaScriptApiTests) use the API in a page, and open all the samples, they need both:

```bash
dotnet run --project tests/JavaScriptApiTests
```
