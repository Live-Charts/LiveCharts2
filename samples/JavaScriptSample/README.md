# JavaScriptSample

The samples of LiveCharts in a web page, with [LiveCharts for JavaScript](../../src/LiveChartsCore.JavaScript/README.md). There is no
framework and nothing to install: a page, a JSON for each chart, and the `.wasm`.

## Run

Build the `.wasm` once, its [README](../../src/LiveChartsCore.JavaScript/README.md#build) says what it needs:

```bash
cd src/LiveChartsCore.JavaScript
dotnet publish -c Release -o out
```

Then use any web server in the root of the repository, for example the one of Python:

```bash
python3 -m http.server 8080
```

And open http://localhost:8080/samples/JavaScriptSample/

## The files

| | |
|---|---|
| `samples/Lines/Basic.json` | the chart, a list when the sample has more than one |
| `samples/Lines/AutoUpdate.js` | only for the samples that need code: `functions` has the ones that the JSON names, and the default function has the buttons and the timers |
| `samples/index.json` | the list of the samples, in the order of [Index.cs](../ViewModelsSamples/Index.cs) |
| [site.js](site.js) | opens a sample |

Each one draws the same chart as the other platforms. The ones in `Test` and `VisualTest` are not here, they are for the tests of the
controls.

When you add a sample, add its name to `index.json`: [JavaScriptApiTests](../../tests/JavaScriptApiTests) opens all of them.
