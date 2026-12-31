<!--
To get help on editing this file, see {{ source_url }}docs/readme.md
Samples are pulled from the repository with render_sample, the code shown always matches the samples.
-->

# Column and row series

A `column` series draws a vertical bar for each value, a `row` series draws a horizontal one. Both are bar series and
share every property, so this article covers them together: a row series is a column series turned on its side, the
values go on the X axis and the categories on the Y axis.

:::info
Every property is listed in the API explorer:
[ColumnSeries]({{ website_url }}/api/{{ version }}/LiveChartsCore.SkiaSharpView.ColumnSeries-3) and
[RowSeries]({{ website_url }}/api/{{ version }}/LiveChartsCore.SkiaSharpView.RowSeries-3). A property in the JSON has the name it
has in C#, starting with a lower case letter.
:::

## Basic columns

Set the `values` of each series. Columns that share the same X coordinate are placed side by side, one per series. The X axis
in this sample uses `labels` to name each category, and each series has a name for the tooltip and legend.

{{ render_sample "bars/basic" }}

## Rows

A `row` series takes the same properties. This sample also shows data labels: `showDataLabels` turns them on and
`dataLabelsPosition` places them at the `end`, `middle` or `start` of each bar. When `dataLabelsPaint` is missing,
the theme picks a paint that contrasts with the bar, a light one for `middle` (inside the bar) and a dark one
otherwise. Setting `dataLabelsPaint` also turns the labels on.

{{ render_sample "bars/rowsWithLabels" }}

## Stroke and fill paints

When `fill` is missing, LiveCharts picks it from the theme, based on the position of the series in the chart. The theme draws
bars with no `stroke`.

:::: variations

::: live
![Two column series drawn only with a blue and a red border]({{ assets_url }}docs/_assets/columnstroke.png)

`stroke` draws the border of each bar.

```json
{
  "series": [
    {
      "type": "column",
      "values": [4, 4, 7, 2, 8],
      "stroke": { "type": "solid", "color": "#0000ff", "strokeThickness": 4 },
      "fill": null
    },
    {
      "type": "column",
      "values": [7, 5, 3, 2, 6],
      "stroke": { "type": "solid", "color": "#ff0000", "strokeThickness": 8 },
      "fill": null
    }
  ]
}
```
:::

::: live
![Two column series filled in blue and red, without a border]({{ assets_url }}docs/_assets/columnfill.png)

`fill` paints the inside of each bar.

```json
{
  "series": [
    { "type": "column", "values": [4, 4, 7, 2, 8], "fill": "#0000ff" },
    { "type": "column", "values": [7, 5, 3, 2, 6], "fill": "#ff0000" }
  ]
}
```
:::

::::

## Rounded corners

`rx` and `ry` set the radius of the corners, in pixels, on the X and Y directions. The theme rounds them by `3` pixels.

::: live
![Columns with round corners]({{ assets_url }}docs/_assets/columnr.png)

```json
{ "series": [{ "type": "column", "values": [4, 4, 7, 2, 8], "rx": 50, "ry": 50 }] }
```
:::

## Width and spacing

The space of each category is shared by the bar series in it, then two properties adjust each bar:

- `maxBarWidth` limits the width of a bar, in pixels. It is `50` by default, so bars stop growing on wide charts.
- `padding` is the space between the bars, in pixels. It is `2` by default.

:::: variations

::: live
![Thin columns, ten pixels wide]({{ assets_url }}docs/_assets/columnmw10.png)

With a `maxBarWidth` of 10 the bars are thin.

```json
{ "series": [{ "type": "column", "values": [4, 4, 7, 2, 8], "maxBarWidth": 10 }] }
```
:::

::: live
![Columns that take all the width of their category]({{ assets_url }}docs/_assets/columnmwmax.png)

With a very large `maxBarWidth` the bars take all the space they get.

```json
{ "series": [{ "type": "column", "values": [4, 4, 7, 2, 8], "maxBarWidth": 10000 }] }
```
:::

::: live
![Columns that touch each other]({{ assets_url }}docs/_assets/columnmwmaxp0.png)

And with a `padding` of 0 too, the bars touch each other.

```json
{ "series": [{ "type": "column", "values": [4, 4, 7, 2, 8], "maxBarWidth": 10000, "padding": 0 }] }
```
:::

::::

This sample uses both to draw a histogram-like chart:

{{ render_sample "bars/spacing" }}

## Backgrounds and layers

By default, bars that share a coordinate are placed side by side. With `ignoresBarPosition` set to `true`, a series
takes the whole space of the category and is drawn over or under the other series. A common use is a background for
each column: the first series in this sample draws light bars with the maximum value of the axis, and sets
`isHoverable` to `false` so they are not shown in tooltips.

{{ render_sample "bars/withBackground" }}

With a different `maxBarWidth` for each series, the same property layers the bars, here a thin series in front of a
wide one:

{{ render_sample "bars/layered" }}

## Custom geometries

`geometry` is the shape of each bar: `circle`, `cross`, `diamond`, `heart`, `oval`, `rectangle`, `roundedRectangle` or `star`.
For any other shape, `geometrySvg` takes an SVG path. This sample uses, in order, the default geometry, a diamond and an SVG
path.

{{ render_sample "bars/custom" }}

{{~ if javascript ~}}
## Customize each bar

The `pointMeasured` event receives each point and its shape, so a bar can have its own color, see the
[mappers article]({{ website_url }}/docs/{{ platform }}/{{ version }}/Overview.Mappers#customize-visuals).
{{~ end ~}}

## Data, names and updates

- A new value, `chart.get('sales').values.add(7)`, is animated, see
  [automatic updates]({{ website_url }}/docs/{{ platform }}/{{ version }}/Overview.Automatic%20updates).
- To plot your own objects, or set both X and Y, see [mappers]({{ website_url }}/docs/{{ platform }}/{{ version }}/Overview.Mappers).
- `name` is shown in tooltips and legends. When it is missing, the tooltip shows the values without a series name.
- `zIndex` sets which series draws on top, and `isVisible` shows or hides the series.
- To stack the bars of several series, see
  [stacked series]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Stacked%20series).
