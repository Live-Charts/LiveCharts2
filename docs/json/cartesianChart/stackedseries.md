<!--
To get help on editing this file, see {{ source_url }}docs/readme.md
Samples are pulled from the repository with render_sample, the code shown always matches the samples.
-->

# Stacked series

A stacked series adds its values to the values of the series below it, so each point starts where the previous series
ended at the same X coordinate. There are four stacked series: `stackedArea` and `stackedStepArea` are line series,
`stackedColumn` and `stackedRow` are bar series. Each one takes the properties of the series it is based on, so this
article covers only what stacking changes; for the rest see the
[line and step line series]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Line%20and%20step%20line%20series)
and the [column and row series]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Column%20and%20row%20series)
articles.

:::info
Every property is listed in the API explorer:
[StackedAreaSeries]({{ website_url }}/api/{{ version }}/LiveChartsCore.SkiaSharpView.StackedAreaSeries-3),
[StackedStepAreaSeries]({{ website_url }}/api/{{ version }}/LiveChartsCore.SkiaSharpView.StackedStepAreaSeries-3),
[StackedColumnSeries]({{ website_url }}/api/{{ version }}/LiveChartsCore.SkiaSharpView.StackedColumnSeries-3) and
[StackedRowSeries]({{ website_url }}/api/{{ version }}/LiveChartsCore.SkiaSharpView.StackedRowSeries-3). A property in the
JSON has the name it has in C#, starting with a lower case letter.
:::

## Stacked area

Add two or more `stackedArea` series to the chart and they stack in the order of the `series`: the first one is at the
bottom. A stacked area takes the same properties as a `line` series, such as `lineSmoothness`, only the defaults of the
theme change: each area is filled with a solid color, with no line and no point geometries.

{{ render_sample "stackedArea/basic" }}

## Stacked step area

A `stackedStepArea` series stacks step lines the same way and takes the same properties as a `stepLine` series. Step areas
and smooth areas do not stack with each other: every `stackedStepArea` in the chart forms one stack, and every
`stackedArea` forms another.

{{ render_sample "stackedArea/stepArea" }}

## Stacked columns

A `stackedColumn` series stacks bars vertically. Positive values stack up from zero and negative values stack down from
zero, each sign on its own. The theme draws stacked bars with square corners, and places data labels in the middle of each
bar when `showDataLabels` is `true`.

In the texts of a stacked series, `{stacked.start}`, `{stacked.end}` and `{stacked.total}` are the values of the stack, and
`{stacked.share}` is the part of the point in the total of its sign at that X coordinate, from `0` to `1`. This sample
shows the share in the tooltip with `yToolTipLabelFormatter`, see the
[tooltips article]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Tooltips%20and%20crosshairs#stacked-values)
for more.

{{ render_sample "stackedBars/basic" }}

## Stacked rows

A `stackedRow` series takes the same properties and stacks bars horizontally: the values go on the X axis and the
categories on the Y axis.

::: live
```json
{
  "series": [
    { "type": "stackedRow", "values": [3, 5, 3, 2] },
    { "type": "stackedRow", "values": [4, 2, 3, 2] },
    { "type": "stackedRow", "values": [4, 6, 6, 5] }
  ]
}
```
:::

## Stack groups

Stacked columns and rows have a `stackGroup` property, `0` by default. Series with the same group stack together, and each
group gets its own bar in the category, placed side by side in the order the groups first appear in the `series`. This
sample stacks the first two series in group `0` and the last two in group `1`.

{{ render_sample "stackedBars/groups" }}

Stacked area and step area series have no `stackGroup`.

## Stroke and fill paints

When `fill` is missing, LiveCharts picks it from the theme, based on the position of the series in the chart. The theme
draws stacked series with no `stroke`.

:::: variations

::: live
![Three stacked areas drawn only with their lines]({{ assets_url }}docs/_assets/stackedareastroke.png)

`stroke` draws the line on top of each area.

```json
{
  "series": [
    {
      "type": "stackedArea",
      "values": [4, 4, 7, 2, 8],
      "stroke": { "type": "solid", "color": "#0000ff", "strokeThickness": 4 },
      "fill": null
    },
    {
      "type": "stackedArea",
      "values": [7, 5, 3, 2, 6],
      "stroke": { "type": "solid", "color": "#ff0000", "strokeThickness": 8 },
      "fill": null
    },
    {
      "type": "stackedArea",
      "values": [4, 2, 5, 3, 9],
      "stroke": { "type": "solid", "color": "#008000", "strokeThickness": 1 },
      "fill": null
    }
  ]
}
```
:::

::: live
![Three stacked areas with transparent colors that mix]({{ assets_url }}docs/_assets/stackedareafill.png)

`fill` paints each area. Every area is filled down to the bottom of the chart and the lower series are drawn on top of the
upper ones, so with a transparent fill the colors of the layers mix.

```json
{
  "series": [
    { "type": "stackedArea", "values": [4, 4, 7, 2, 8], "fill": "#5a0000ff" },
    { "type": "stackedArea", "values": [7, 5, 3, 2, 6], "fill": "#5aff0000" },
    { "type": "stackedArea", "values": [4, 2, 5, 3, 9], "fill": "#5a008000" }
  ]
}
```
:::

::: live
![Three stacked columns drawn only with their borders]({{ assets_url }}docs/_assets/stackedcolstroke.png)

On stacked columns and rows, `stroke` draws the border of each bar.

```json
{
  "series": [
    {
      "type": "stackedColumn",
      "values": [3, 5, 3, 2, 5, 4, 2],
      "stroke": { "type": "solid", "color": "#ff0000", "strokeThickness": 4 },
      "fill": null
    },
    {
      "type": "stackedColumn",
      "values": [4, 2, 3, 2, 3, 4, 2],
      "stroke": { "type": "solid", "color": "#0000ff", "strokeThickness": 8 },
      "fill": null
    },
    {
      "type": "stackedColumn",
      "values": [4, 6, 6, 5, 4, 3, 2],
      "stroke": { "type": "solid", "color": "#008000", "strokeThickness": 12 },
      "fill": null
    }
  ]
}
```
:::

::: live
![Three stacked columns in red, blue and green]({{ assets_url }}docs/_assets/stackedcolfill.png)

And `fill` paints the inside of each bar.

```json
{
  "series": [
    { "type": "stackedColumn", "values": [3, 5, 3, 2, 5, 4, 2], "fill": "#ff0000" },
    { "type": "stackedColumn", "values": [4, 2, 3, 2, 3, 4, 2], "fill": "#0000ff" },
    { "type": "stackedColumn", "values": [4, 6, 6, 5, 4, 3, 2], "fill": "#008000" }
  ]
}
```
:::

::::

## Point geometries

Stacked area and step area series hide their point geometries: `geometrySize` is `0` by default. Set `geometrySize`,
`geometryFill` and `geometryStroke` to show them.

::: live
![Stacked areas with a circle at each point]({{ assets_url }}docs/_assets/stackedareageometrystrokefill.png)

```json
{
  "series": [
    {
      "type": "stackedArea",
      "values": [4, 4, 7, 2, 8],
      "geometrySize": 20,
      "geometryFill": "#f5f5f5",
      "geometryStroke": { "type": "solid", "color": "#ff0000", "strokeThickness": 3 }
    },
    {
      "type": "stackedArea",
      "values": [7, 5, 3, 2, 6],
      "geometrySize": 20,
      "geometryFill": "#f5f5f5",
      "geometryStroke": { "type": "solid", "color": "#008000", "strokeThickness": 6 }
    },
    {
      "type": "stackedArea",
      "values": [4, 2, 5, 3, 9],
      "geometrySize": 20,
      "geometryFill": "#f5f5f5",
      "geometryStroke": { "type": "solid", "color": "#0000ff", "strokeThickness": 10 }
    }
  ]
}
```
:::

## Rounded corners

`rx` and `ry` set the radius of the corners of each bar, in pixels. On stacked bars the theme sets them to `0`, a `column`
series gets `3`.

::: live
![Stacked columns with round corners]({{ assets_url }}docs/_assets/stackedcolcr.png)

```json
{
  "series": [
    { "type": "stackedColumn", "values": [3, 5, 3, 2, 5, 4, 2], "rx": 50, "ry": 50 },
    { "type": "stackedColumn", "values": [4, 2, 3, 2, 3, 4, 2], "rx": 50, "ry": 50 },
    { "type": "stackedColumn", "values": [4, 6, 6, 5, 4, 3, 2], "rx": 50, "ry": 50 }
  ]
}
```
:::

`maxBarWidth` and `padding` work as on a column series, see
[width and spacing]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Column%20and%20row%20series#width-and-spacing).
The space of a category is shared by the stack groups, not by the series.

## Data, names and updates

- A new value, `chart.get('sales').values.add(7)`, is animated, see
  [automatic updates]({{ website_url }}/docs/{{ platform }}/{{ version }}/Overview.Automatic%20updates).
- Points stack when they have the same X coordinate (Y on rows). To plot your own objects, or set both X and Y, see
  [mappers]({{ website_url }}/docs/{{ platform }}/{{ version }}/Overview.Mappers).
- `name` is shown in tooltips and legends. When it is missing, the tooltip shows the values without a series name.
- `isVisible` shows or hides the series. `zIndex` sets which series draws on top; when it is missing, the series of a
  stacked area draw from the top layer to the bottom one.
