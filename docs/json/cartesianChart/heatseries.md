<!--
To get help on editing this file, see {{ source_url }}docs/readme.md
Samples are pulled from the repository with render_sample, the code shown always matches the samples.
-->

# Heat series

A `heat` series draws a grid of cells. Each point has an X and a Y coordinate, which place the cell, and a weight, which
sets its color: the weight is mapped to a gradient that goes from the lowest weight in the series to the highest.

:::info
Every property is listed in the API explorer:
[HeatSeries]({{ website_url }}/api/{{ version }}/LiveChartsCore.SkiaSharpView.HeatSeries-3). A property in the JSON has
the name it has in C#, starting with a lower case letter.
:::

## Basic heat map

Each value is `[x, y, weight]`. In this sample X is the person and Y the month, and both axes use `labels` to name them.

Each cell is centered at its X and Y. Its size is the smallest distance between two X values, and between two Y values,
of the series, so the points do not need to be one unit apart. The tooltip shows the label of the Y axis and the weight
of the cell.

The chart in this sample also sets a `heatLegend` as its `legend`, which draws the colors of the `heatMap` as a
gradient, with the lowest and highest weights at its ends.

{{ render_sample "heat/basic" }}

## Heat map colors

`heatMap` is a list of colors, it needs at least two. The first color is used for the lowest weight (the "coldest") and
the last one for the highest (the "hottest"), any weight in between gets a color between them. You can add as many colors
as you need.

::: live
![A heat map from yellow to black and then blue]({{ assets_url }}docs/_assets/heathm.png)

```json
{
  "series": [
    {
      "type": "heat",
      "heatMap": ["#ffff00", "#000000", "#0000ff"],
      "values": [
        [0, 0, 150], [0, 1, 123], [0, 2, 310], [1, 0, 432], [1, 1, 312], [1, 2, 135],
        [2, 0, 543], [2, 1, 134], [2, 2, 524], [3, 0, 90], [3, 1, 223], [3, 2, 70]
      ]
    }
  ]
}
```
:::

By default the gradient goes from the lowest to the highest weight in the series. Set `minValue` and `maxValue` to fix
that range, for example to keep the same colors while the data changes. Weights outside the range take the first or the
last color.

## Color stops

By default the colors in the `heatMap` are spread evenly along the gradient. `colorStops` sets where each color is
placed, from `0` (the coldest) to `1` (the hottest), and must have one item for each color. In this example the black to
blue part of the gradient only takes the last 10% of the range, and the yellow to black part takes the other 90%.

::: live
![A heat map where only the highest weights are blue]({{ assets_url }}docs/_assets/heatcs.png)

```json
{
  "series": [
    {
      "type": "heat",
      "heatMap": ["#ffff00", "#000000", "#0000ff"],
      "colorStops": [0, 0.9, 1],
      "values": [
        [0, 0, 150], [0, 1, 123], [0, 2, 310], [1, 0, 432], [1, 1, 312], [1, 2, 135],
        [2, 0, 543], [2, 1, 134], [2, 2, 524], [3, 0, 90], [3, 1, 223], [3, 2, 70]
      ]
    }
  ]
}
```
:::

## Point padding

`pointPadding` is the space, in pixels, between the edges of the cell and the drawn rectangle. It is `4` on every side by
default.

::: live
![A heat map with space around each cell]({{ assets_url }}docs/_assets/heatp.png)

```json
{
  "series": [
    {
      "type": "heat",
      "pointPadding": 20,
      "heatMap": ["#FFF176", "#2F4F4F", "#0000FF"],
      "values": [
        [0, 0, 150], [0, 1, 123], [0, 2, 310], [1, 0, 432], [1, 1, 312], [1, 2, 135],
        [2, 0, 543], [2, 1, 134], [2, 2, 524], [3, 0, 90], [3, 1, 223], [3, 2, 70]
      ]
    }
  ]
}
```
:::

## Data labels

`dataLabelsPaint` draws a label on every cell, in the middle of the cell by default. The default label is the Y
coordinate of the point. To show the weight instead, set `modelType` to `weightedPoint`, then the text can read the
`model` of the point:

::: live
```json
{
  "series": [
    {
      "type": "heat",
      "modelType": "weightedPoint",
      "heatMap": ["#90caf9", "#0d47a1"],
      "dataLabelsPaint": "#ffffff",
      "dataLabelsSize": 14,
      "dataLabelsFormatter": "{model.weight:N0}",
      "values": [
        { "x": 0, "y": 0, "weight": 150 },
        { "x": 0, "y": 1, "weight": 123 },
        { "x": 1, "y": 0, "weight": 432 },
        { "x": 1, "y": 1, "weight": 312 },
        { "x": 2, "y": 0, "weight": 543 },
        { "x": 2, "y": 1, "weight": 134 }
      ]
    }
  ]
}
```
:::

## Data, names and updates

- A new value, `chart.get('sales').values.add([4, 0, 250])`, is animated, see
  [automatic updates]({{ website_url }}/docs/{{ platform }}/{{ version }}/Overview.Automatic%20updates).
- To plot your own objects, see [mappers]({{ website_url }}/docs/{{ platform }}/{{ version }}/Overview.Mappers).
- `name` is shown in tooltips. When it is missing, the tooltip shows the values without a series name.
- `zIndex` sets which series draws on top, and `isVisible` shows or hides the series.
