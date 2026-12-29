<!--
To get help on editing this file, see {{ source_url }}docs/readme.md
Samples are pulled from the repository with render_sample, the code shown always matches the samples.
-->

# Box series and error bars

A `box` series draws a box and whisker plot: for each value it draws a box between the first and third quartiles, a line at
the median and whiskers that reach the minimum and the maximum. Error bars are a different feature: column, row, line and
scatter series can draw a line around each point to show the error of the value. Both show how far the data spreads, so
this article covers them together.

:::info
Every property is listed in the API explorer:
[BoxSeries]({{ website_url }}/api/{{ version }}/LiveChartsCore.SkiaSharpView.BoxSeries-3). A property in the JSON has the
name it has in C#, starting with a lower case letter.
:::

## Box series

Set `modelType` to `boxValue`, then each value has its `max`, `thirdQuartile`, `firstQuartile`, `min` and `median`. The X
coordinate is the index of the value. Box series that share the same X coordinate are placed side by side, one per series,
and the tooltip shows the values of each box.

{{ render_sample "box/basic" }}

## Stroke and fill paints

`stroke` draws the whiskers, the median line and the border of the box. `fill` paints the inside of the box. When `fill` is
missing, LiveCharts picks it from the theme, based on the position of the series in the chart. The theme draws the `stroke`
in dark gray, or light gray on dark themes, 2 pixels thick.

:::: variations

::: live
![Boxes drawn only with red lines]({{ assets_url }}docs/_assets/box-stroke.png)

A `stroke` with no `fill`.

```json
{
  "series": [
    {
      "type": "box",
      "modelType": "boxValue",
      "stroke": { "type": "solid", "color": "#ff0000", "strokeThickness": 3 },
      "fill": null,
      "values": [
        { "max": 100, "thirdQuartile": 80, "firstQuartile": 60, "min": 20, "median": 70 },
        { "max": 90, "thirdQuartile": 70, "firstQuartile": 50, "min": 30, "median": 60 },
        { "max": 80, "thirdQuartile": 60, "firstQuartile": 40, "min": 10, "median": 50 }
      ]
    }
  ]
}
```
:::

::: live
![Boxes filled in red]({{ assets_url }}docs/_assets/box-filll.png)

A `fill` with the `stroke` of the theme.

```json
{
  "series": [
    {
      "type": "box",
      "modelType": "boxValue",
      "fill": "#ff0000",
      "values": [
        { "max": 100, "thirdQuartile": 80, "firstQuartile": 60, "min": 20, "median": 70 },
        { "max": 90, "thirdQuartile": 70, "firstQuartile": 50, "min": 30, "median": 60 },
        { "max": 80, "thirdQuartile": 60, "firstQuartile": 40, "min": 10, "median": 50 }
      ]
    }
  ]
}
```
:::

::::

## Width and spacing

The space of each category is shared by the box series in it, then two properties adjust each box:

- `maxBarWidth` limits the width of a box, in pixels. The theme sets it to `60`.
- `padding` is the space between the boxes, in pixels. It is `5` by default.

:::: variations

::: live
![Thin boxes, ten pixels wide]({{ assets_url }}docs/_assets/box-mw10.png)

With a `maxBarWidth` of 10 the boxes are thin.

```json
{
  "series": [
    {
      "type": "box",
      "modelType": "boxValue",
      "maxBarWidth": 10,
      "values": [
        { "max": 100, "thirdQuartile": 80, "firstQuartile": 60, "min": 20, "median": 70 },
        { "max": 90, "thirdQuartile": 70, "firstQuartile": 50, "min": 30, "median": 60 },
        { "max": 80, "thirdQuartile": 60, "firstQuartile": 40, "min": 10, "median": 50 }
      ]
    }
  ]
}
```
:::

::: live
![Boxes that touch each other]({{ assets_url }}docs/_assets/box-mw-p0.png)

With a very large `maxBarWidth` and a `padding` of 0, the boxes take all the space and touch each other.

```json
{
  "series": [
    {
      "type": "box",
      "modelType": "boxValue",
      "maxBarWidth": 10000,
      "padding": 0,
      "values": [
        { "max": 100, "thirdQuartile": 80, "firstQuartile": 60, "min": 20, "median": 70 },
        { "max": 90, "thirdQuartile": 70, "firstQuartile": 50, "min": 30, "median": 60 },
        { "max": 80, "thirdQuartile": 60, "firstQuartile": 40, "min": 10, "median": 50 }
      ]
    }
  ]
}
```
:::

::::

## Error bars

`column`, `row`, `line` and `scatter` series can draw error bars. Set `modelType` to one of the error types below and
`showError` to `true`; it is `false` by default. This sample draws the same kind of data with column, line and scatter
series.

{{ render_sample "error/basic" }}

## Error values

The error of a point is stored in its value. There are three types for it:

| `modelType`          | Value                                                                                        |
| -------------------- | -------------------------------------------------------------------------------------------- |
| `errorValue`         | `y` and its error. The X coordinate is the index of the value.                                |
| `errorPoint`         | `x` and `y`, with an error in X and an error in Y.                                            |
| `errorDateTimePoint` | A `dateTime` as X, and `y`, with an error in X and an error in Y.                             |

Errors are distances from the value, in the units of the axis: a `y` of `65` with a `yError` of `6` draws a line from `59`
to `71`. Each error is one number for both sides, `yError` and `xError`, or two numbers, one per side: `yErrorI` (top) and
`yErrorJ` (bottom), `xErrorI` (left) and `xErrorJ` (right).

::: live
```json
{
  "series": [
    {
      "type": "scatter",
      "modelType": "errorPoint",
      "showError": true,
      "values": [
        { "x": 0, "y": 50, "xError": 0.2, "yError": 8 },
        { "x": 1, "y": 45, "xErrorI": 0.1, "xErrorJ": 0.3, "yErrorI": 15, "yErrorJ": 4 },
        { "x": 2, "y": 25, "xError": 0.3, "yError": 4 }
      ]
    }
  ]
}
```
:::

## Error paint

`errorPaint` draws the error lines. When `showError` is `true` and `errorPaint` is missing, the theme sets it: dark gray on
light themes, light gray on dark themes. Setting `errorPaint` also turns the error bars on.

::: live
```json
{
  "series": [
    {
      "type": "column",
      "modelType": "errorValue",
      "errorPaint": { "type": "solid", "color": "#ff0000", "strokeThickness": 2 },
      "values": [{ "y": 65, "yError": 6 }, { "y": 70, "yErrorI": 15, "yErrorJ": 4 }, { "y": 35, "yError": 4 }]
    }
  ]
}
```
:::

## Data, names and updates

- A new value, `chart.get('sales').values.add({ ... })`, is animated, see
  [automatic updates]({{ website_url }}/docs/{{ platform }}/{{ version }}/Overview.Automatic%20updates).
- `name` is shown in tooltips and legends. When it is missing, the tooltip shows the values without a series name.
- `zIndex` sets which series draws on top, and `isVisible` shows or hides the series.
- For the other properties of the series that draw error bars, see
  [column and row series]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Column%20and%20row%20series),
  [line series]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Line%20and%20step%20line%20series) and
  [scatter series]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Scatter%20and%20bubble%20series).
