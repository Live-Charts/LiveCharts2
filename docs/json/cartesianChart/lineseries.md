<!--
To get help on editing this file, see {{ source_url }}docs/readme.md
Samples are pulled from the repository with render_sample, the code shown always matches the samples.
-->

# Line and step line series

A `line` series joins its points with a line, straight or curved, and can fill the area below it. A `stepLine` series
joins them with horizontal and vertical segments instead. Both series share almost every property, so this article covers
them together: everything below applies to both, except `lineSmoothness`, which only the line series has.

:::info
This article highlights the most used features. A property in the JSON has the name it has in C#, starting with a lower
case letter, so the API explorer lists all of them:
[LineSeries]({{ website_url }}/api/{{ version }}/LiveChartsCore.SkiaSharpView.LineSeries-3) and
[StepLineSeries]({{ website_url }}/api/{{ version }}/LiveChartsCore.SkiaSharpView.StepLineSeries-3).
:::

## Basic line

A chart is a {{ if python }}dictionary{{ else }}JSON object{{ end }}. Add an object to `series` with `"type": "line"` and the numbers to draw in `values`. Every
point is drawn with a geometry, a circle by default; `geometry` changes it, the second series in this sample uses a
`star`.

{{ render_sample "lines/basic" }}

## Straight or smooth lines

`lineSmoothness` goes from `0` to `1`: `0` draws straight segments between the points and `1` draws the most curved
line. Values outside that range are clamped to it. Setting `geometrySize` to `0` hides the points, see also
[point geometries](#point-geometries).

{{ render_sample "lines/straight" }}

## Area

The `fill` paint fills the area under the line. Set `fill` to `null` to draw only the line, or set `stroke` and the
geometry paints to `null` to draw only the area.

{{ render_sample "lines/area" }}

## Stroke and fill paints

When `stroke`, `fill`, `geometryStroke` or `geometryFill` are not in the JSON, LiveCharts picks them from the current
theme, based on the position of the series in the chart. Set them to use your own colors: `null` draws nothing, a text
is a color, and an object is a paint with more options.

`stroke` draws the line, `strokeThickness` is its width in pixels:

::: live
![Three lines, each with its own color and thickness]({{ assets_url }}docs/_assets/linestroke.png)

```json
{
  "series": [
    {
      "type": "line",
      "values": [4, 4, 7, 2, 8],
      "stroke": { "type": "solid", "color": "#0000ff", "strokeThickness": 4 },
      "fill": null,
      "geometryFill": null,
      "geometryStroke": null
    },
    {
      "type": "line",
      "values": [7, 5, 3, 2, 6],
      "stroke": { "type": "solid", "color": "#ff0000", "strokeThickness": 8 },
      "fill": null,
      "geometryFill": null,
      "geometryStroke": null
    },
    {
      "type": "line",
      "values": [4, 2, 5, 3, 9],
      "stroke": { "type": "solid", "color": "#008000", "strokeThickness": 1 },
      "fill": null,
      "geometryFill": null,
      "geometryStroke": null
    }
  ]
}
```
:::

`fill` draws the area. A color with 8 digits is `#aarrggbb`, the first two are the opacity, from `00` (transparent) to
`ff` (opaque):

::: live
![Three transparent areas, one over the other]({{ assets_url }}docs/_assets/linefill.png)

```json
{
  "series": [
    {
      "type": "line",
      "values": [4, 4, 7, 2, 8],
      "fill": "#5a0000ff",
      "stroke": null,
      "geometryFill": null,
      "geometryStroke": null
    },
    {
      "type": "line",
      "values": [7, 5, 3, 2, 6],
      "fill": "#5aff0000",
      "stroke": null,
      "geometryFill": null,
      "geometryStroke": null
    },
    {
      "type": "line",
      "values": [4, 2, 5, 3, 9],
      "fill": "#5a008000",
      "stroke": null,
      "geometryFill": null,
      "geometryStroke": null
    }
  ]
}
```
:::

## Point geometries

`geometryFill` and `geometryStroke` paint the shape drawn at each point, and `geometrySize` sets its size. While
`geometryStroke` is not set, the theme derives it from the `stroke` of the series (when it is a solid color), so the
points match the line.

::: live
![Two lines, their circles with other colors]({{ assets_url }}docs/_assets/geometrystrokefill.png)

```json
{
  "series": [
    {
      "type": "line",
      "values": [4, 4, 7, 2, 8],
      "stroke": { "type": "solid", "color": "#0000ff", "strokeThickness": 4 },
      "fill": null,
      "geometryFill": "#f0f8ff",
      "geometryStroke": { "type": "solid", "color": "#808080", "strokeThickness": 4 }
    },
    {
      "type": "line",
      "values": [7, 5, 3, 2, 6],
      "stroke": { "type": "solid", "color": "#ff0000", "strokeThickness": 8 },
      "fill": null,
      "geometryFill": "#cd5c5c",
      "geometryStroke": { "type": "solid", "color": "#e9967a", "strokeThickness": 8 }
    }
  ]
}
```
:::

When the points are so close that their geometries would overlap, for example a long line in a small chart or a
zoomed out chart, the series does not draw them: the line shows the data, and the point under the pointer still shows
its geometry. They come back when the points are far enough apart again. This is `"geometryVisibility": "auto"`, the
default; a point alone between two gaps (see [Gaps](#gaps)) always keeps its geometry, it is the only thing that
shows it. `"always"` draws the geometries whatever the spacing, and `"never"` never draws them.

The shape itself can be any geometry. The next sample uses, in order, the default circle, a `star` (there are more, such
as `cross`, `diamond` and `rectangle`), and two SVG paths in `geometrySvg`.

{{ render_sample "lines/custom" }}

{{~ if javascript ~}}
## Customize each point

The `pointMeasured` event runs every time a point gets its size and position. The JSON has the name of the function,
with an `@` before it, and the function goes with the chart when it is loaded. It receives the point: `point.model` is
the item of `values`, and `point.visual` is the shape. This sample stores a wind direction in each item and rotates an
arrow to match it, `mapping` says which property of the item is drawn.

{{ render_sample "lines/custompoints" }}
{{~ end ~}}

## Gaps

A `null` in `values` creates a gap in the line. This is controlled by `enableNullSplitting`, which is `true` by default;
disabling it saves some work when your data never contains nulls. The third series of this sample sets both X and Y, each
value is `[x, y]`.

{{ render_sample "general/nullPoints" }}

## Step lines

A `stepLine` series takes the same properties as the line series, except `lineSmoothness`. All the paints, geometries,
gaps and data labels in this article work the same way on it.

{{ render_sample "steplines/basic" }}

## Data labels

Data labels draw a label next to every point. `dataLabelsFormatter` is the text: `{value:N2}` is the value
with 2 decimals, in the culture of the browser, and the rest is written as it is. {{ if javascript }}It can also be a function, `"@name"`, that receives the point and returns
the text. {{ end }} All the positions are in the
[API explorer]({{ website_url }}/api/{{ version }}/LiveChartsCore.Measure.DataLabelsPosition).

::: live
![A line with the value of each point above it]({{ assets_url }}docs/_assets/1.8.datalabels.png)

```json
{
  "series": [
    {
      "type": "line",
      "values": [2, 1, 3, 5, 3, 4, 6],
      "fill": null,
      "dataLabelsSize": 20,
      "dataLabelsPaint": "#0000ff",
      "dataLabelsPosition": "top",
      "dataLabelsFormatter": "${value:N2}"
    }
  ]
}
```
:::

## Data padding

`dataPadding` is the space between the first and last points and the edges of the chart, measured in axis ticks
(the distance between two separators). The first number is for the horizontal edges and the second for the vertical ones.

::: live
![A line that starts and ends at the edges of the chart]({{ assets_url }}docs/_assets/1.8.padding00.png)

```json
{
  "series": [
    {
      "type": "line",
      "values": [2, 1, 3, 5, 3, 4, 6],
      "dataPadding": [0, 0],
      "geometryStroke": null,
      "geometryFill": null,
      "fill": null
    }
  ]
}
```
:::

## Data, names and updates

- Give the series an `id` to change it later, the chart animates every added, removed or replaced value:

{{~ if javascript ~}}
```js
const chart = await JsonChart.load(canvas, {
  series: [{ type: 'line', id: 'sales', values: [2, 5, 4] }]
});

const sales = chart.get('sales');
sales.values.add(7);        // also insert(index, item), removeAt(index) and clear()
sales.values[0] = 3;
sales.stroke = '#ff0000';
```

- An item of `values` can be a number, `[x, y]`, or your own object with a `mapping`, as in
  [customize each point](#customize-each-point).
{{~ else if python ~}}
```python
chart = JsonChart({
    "series": [{"type": "line", "id": "sales", "values": [2, 5, 4]}]
})

sales = chart.get("sales")
sales.values.add(7)         # also insert(index, item), removeAt(index) and clear()
sales.values[0] = 3
sales.stroke = "#ff0000"
```

- An item of `values` can be a number, `[x, y]`, or a row of a table with a `mapping`, see
  [your data]({{ website_url }}/docs/{{ platform }}/{{ version }}/Overview.Installation#your-data).
{{~ end ~}}
- `name` is shown in tooltips and legends. When it is not set, the tooltip shows the values without a series name.
- `zIndex` sets which series draws on top, and `isVisible` shows or hides the series.
