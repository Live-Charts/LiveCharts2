# LiveChartsCore.JavaScript

LiveCharts for JavaScript. It is the same C# code of the other platforms, compiled to a `.wasm`: a page gives it the
[JSON of a chart](../LiveChartsCore.Json/README.md), and gets [what must be drawn](../LiveChartsCore.DrawCommands/README.md).

> Work in progress, it is not published. This folder only has the `.wasm`, a page still needs a painter.

```
JSON -> LiveCharts.wasm -> a frame of drawing commands -> painter, in a canvas
```

## Build

The compiler is [NetWasm](https://github.com/zion-sati/netwasm). It needs the .NET SDK 10.0.303, or a newer one, so this folder has its
own `global.json`: run the command here.

```bash
cd src/LiveChartsCore.JavaScript
dotnet publish -c Release -o out
```

The files are in `out/browser`. This project is not in the solutions, only who builds it needs that SDK and the compiler. NuGet
downloads the compiler, it is free for small companies and open source, but it is not MIT: read
[its license](https://github.com/zion-sati/netwasm) before you use it. The license is for who compiles, a page that uses the `.wasm`
does not need it.

## Use

```js
import { open } from './LiveCharts.mjs';

const lvc = await open({ modules: { livecharts: page } });

const chart = lvc.Load('{ "series": [{ "type": "column", "values": [2, 5, 4] }] }');
lvc.Resize(chart, 600, 400);

// when the screen refreshes, null means that the last frame is still valid
const frame = lvc.GetFrame(chart);
```

[Charts.cs](Charts.cs) has all the functions: the pointer, `Apply` to change the chart, and `Unload`. A chart is a number, 0 when the
JSON has an error.

`page` is what LiveCharts asks to the page, see [Page.cs](Page.cs):

| | |
|---|---|
| `requestFrame(chart)` | the chart changed, call `GetFrame` when the screen refreshes, until it returns null |
| `setError(message)` | why the call that is running failed |
| `getDefaultFamily()`, `hasFamily(family)` | the fonts of the page |
| `getMetrics(family, weight, slant)` | the heights of a font at 2048 pixels: ascent, descent, leading and capital letter |
| `getAdvances(family, weight, slant, text)` | the width of each character at 512 pixels |

The animations, the tooltips and the zoom use the timers of .NET, they work here as in any other platform.

It works in Chrome and Edge 137, Firefox 131, Safari 18.4, and newer: the `.wasm` uses the exceptions of WebAssembly, older browsers do
not have them. For the same reason, the tests need Node.js 25 or newer.

## What it does not do yet

- Functions and events, `"@money"`, a chart with one is an error.
- The name of a culture, `"es-ES"`, there are no cultures in the `.wasm`. The texts of a culture can be written in the JSON.

## Tests

[JavaScriptTests](../../tests/JavaScriptTests) create the same charts with .NET and with the `.wasm`, and compare the numbers of the
frames. They need Node.js, and the `.wasm` in `out`:

```bash
dotnet run --project tests/JavaScriptTests
```
