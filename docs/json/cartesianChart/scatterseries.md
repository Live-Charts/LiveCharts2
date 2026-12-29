<!--
To get help on editing this file, see {{ source_url }}docs/readme.md
Samples are pulled from the repository with render_sample, the code shown always matches the samples.
-->

# Scatter and bubble series

A `scatter` series draws a geometry at the X and Y coordinates of each point, a circle by default, without joining the
points. When the points also carry a weight, the size of each geometry follows that weight and the series becomes a
bubble chart. Both cases use the same series, so this article covers them together.

:::info
Every property is listed in the API explorer:
[ScatterSeries]({{ website_url }}/api/{{ version }}/LiveChartsCore.SkiaSharpView.ScatterSeries-3). A property in the JSON
has the name it has in C#, starting with a lower case letter.
:::

## Basic scatter

Set the `values` of the series: `[x, y]` sets both coordinates of a point. Plain numbers also work, then the index of
each value is used as X. The tooltip shows the X and Y of the point.

{{ render_sample "scatter/basic" }}

## Geometry size

`geometrySize` sets the width and height of the geometry, in pixels. It is `24` by default.

::: live
![Small squares and large circles]({{ assets_url }}docs/_assets/scattergeometrysize.png)

```json
{
  "series": [
    {
      "type": "scatter",
      "geometry": "rectangle",
      "geometrySize": 10,
      "values": [[2, 5], [4, 14], [7, 9], [9, 17], [12, 3], [15, 11], [18, 6]]
    },
    {
      "type": "scatter",
      "geometrySize": 30,
      "values": [[1, 11], [5, 3], [8, 15], [11, 8], [14, 18], [16, 2], [19, 13]]
    }
  ]
}
```
:::

## Bubbles

A third number in a value is its weight: `[x, y, weight]`. When the weights of a series are not all equal, the size of
each geometry goes between two properties: the point with the smallest weight gets `minGeometrySize` (`6` by default)
and the point with the largest weight gets `geometrySize` (`24` by default). The tooltip of a weighted series also shows
the weight, as `W`.

In this example the geometries of both series go from `15` to `40` pixels:

::: live
![Squares and circles, larger where the weight is larger]({{ assets_url }}docs/_assets/scattermgs.png)

```json
{
  "series": [
    {
      "type": "scatter",
      "geometry": "roundedRectangle",
      "geometrySize": 40,
      "minGeometrySize": 15,
      "values": [[2, 5, 3], [4, 14, 12], [7, 9, 19], [9, 17, 7], [12, 3, 15], [15, 11, 1], [18, 6, 10]]
    },
    {
      "type": "scatter",
      "geometrySize": 40,
      "minGeometrySize": 15,
      "values": [[1, 11, 8], [5, 3, 17], [8, 15, 2], [11, 8, 13], [14, 18, 20], [16, 2, 5], [19, 13, 11]]
    }
  ]
}
```
:::

By default each series scales its weights on its own, so the largest weight of every series gets the same size. Series
that share a `stackGroup` share one scale instead. In this sample the weights of the second and third series are ten
times larger than the weights of the first one. The first series has its own scale, the second and third share the
`stackGroup` `1`, so their sizes can be compared with each other.

{{ render_sample "scatter/bubbles" }}

To use your own objects as weighted points, set the `weight` in the `mapping`, see
[mappers]({{ website_url }}/docs/{{ platform }}/{{ version }}/Overview.Mappers).

## Stroke and fill paints

When `stroke` or `fill` are missing, LiveCharts picks them from the theme, based on the position of the series in the
chart. The theme draws the geometries with a semi-transparent `fill` and no `stroke`.

:::: variations

::: live
![Circles drawn only with a blue border]({{ assets_url }}docs/_assets/scatterstroke.png)

`stroke` draws the border of each geometry.

```json
{
  "series": [
    {
      "type": "scatter",
      "values": [[2.2, 5.4], [4.5, 2.5], [4.2, 7.4], [6.4, 9.9], [8.9, 3.9], [9.9, 5.2]],
      "stroke": { "type": "solid", "color": "#0000ff", "strokeThickness": 4 },
      "fill": null
    }
  ]
}
```
:::

::: live
![Circles filled in blue, without a border]({{ assets_url }}docs/_assets/scatterfill.png)

`fill` paints the inside of each geometry.

```json
{
  "series": [
    {
      "type": "scatter",
      "values": [[2.2, 5.4], [4.5, 2.5], [4.2, 7.4], [6.4, 9.9], [8.9, 3.9], [9.9, 5.2]],
      "fill": "#0000ff"
    }
  ]
}
```
:::

::::

## Custom geometries

`geometry` is the shape of each point: `circle`, `cross`, `diamond`, `heart`, `oval`, `rectangle`, `roundedRectangle` or
`star`. For any other shape, `geometrySvg` takes an SVG path.

{{ render_sample "scatter/custom" }}

## Data labels

`dataLabelsPaint` draws a label next to each point, and `showDataLabels` draws it with a paint of the theme. The label
shows the Y value, use `dataLabelsFormatter` to change it. With `modelType` set to `observablePoint`, the text can read the
`x` and the `y` of the point:

::: live
```json
{
  "series": [
    {
      "type": "scatter",
      "modelType": "observablePoint",
      "values": [{ "x": 2.2, "y": 5.4 }, { "x": 3.6, "y": 9.6 }, { "x": 9.9, "y": 5.2 }],
      "dataLabelsPaint": "#0000ff",
      "dataLabelsSize": 14,
      "dataLabelsPosition": "right",
      "dataLabelsFormatter": "{model.x}, {model.y}"
    }
  ],
  "xAxes": [{ "maxLimit": 13 }]
}
```
:::

## Data, names and updates

- A new value, `chart.get('sales').values.add([4, 7])`, is animated, see
  [automatic updates]({{ website_url }}/docs/{{ platform }}/{{ version }}/Overview.Automatic%20updates).
- To plot your own objects, see [mappers]({{ website_url }}/docs/{{ platform }}/{{ version }}/Overview.Mappers).
- `name` is shown in tooltips and legends. When it is missing, the tooltip shows the values without a series name.
- `zIndex` sets which series draws on top, and `isVisible` shows or hides the series.
- `dataPadding` leaves one axis tick of space on each side of the data by default.
- A scatter series can also draw error bars, see
  [box series and error bars]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Box%20series%20and%20error%20bars).
