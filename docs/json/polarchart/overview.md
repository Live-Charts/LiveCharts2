<!--
To get help on editing this file, see {{ source_url }}docs/readme.md
Samples are pulled from the repository with render_sample, the code shown always matches the samples.
-->

# Polar charts

A chart with `"chart": "polar"` plots data in the
[polar coordinate system](https://en.wikipedia.org/wiki/Polar_coordinate_system): every point has an angle and a radius. It
draws `polarLine` series, a line series whose points go around a circle instead of along an X axis, and it has two kinds of
axes: the angle axes, around the circle, and the radius axes, from the center out. This article covers the chart, the series
and the axes together.

:::info
Every property is listed in the API explorer:
[PolarLineSeries]({{ website_url }}/api/{{ version }}/LiveChartsCore.SkiaSharpView.PolarLineSeries-3) and
[PolarAxis]({{ website_url }}/api/{{ version }}/LiveChartsCore.SkiaSharpView.PolarAxis). A property in the JSON has the name it
has in C#, starting with a lower case letter.
:::

## Polar line series

Each value of a `polarLine` series is the radius of a point, and its position in the `values` is the angle. The angle axis
goes from the first index to one past the last one, so the points are spread evenly around the circle and the last point
does not land on the first one. The first point is at the top and the next ones follow clockwise.

This sample also draws a label on each point (see [data labels](#data-labels)), sets the `maxLimit` of the radius axis and
the angle of its labels, and rotates the labels of the angle axis (see
[labels position and rotation](#labels-position-and-rotation)).

{{ render_sample "polar/basic" }}

`geometry` changes the shape drawn at each point, as in a line series: `"geometry": "star"`.

## Closed and open lines

`isClosed` is `true` by default: when the series has more than two points, the line goes back from the last point to the
first one. Set it to `false` to leave the line open:

::: live
```json
{
  "chart": "polar",
  "series": [
    {
      "type": "polarLine",
      "values": [15, 14, 13, 12, 11, 10, 9, 8, 7, 6, 5, 4, 3, 2, 1],
      "fill": null,
      "isClosed": false
    }
  ]
}
```
:::

## Radial area

The theme fills the area inside the line with the color of the series, mostly transparent. Set `fill` to use your own paint,
or to `null` to draw only the line. `lineSmoothness` goes from `0` to `1`, `0.65` by default: `0` draws straight segments
between the points and `1` the most curved line. This sample compares both, with no point geometries (`geometrySize` is
`0`), and names each angle with the `labels` of the angle axis.

{{ render_sample "polar/radialArea" }}

The sample also sets `initialRotation` to `-45`, see [initial rotation](#initial-rotation).

## Polar coordinates

To set both the angle and the radius of each point, set `modelType` to `observablePolarPoint`; each value has then its
`angle` and `radius`. The angle is in the scale of the angle axis, so this sample sets the `minLimit` of the angle axis to
`0` and its `maxLimit` to `360` to read the angles as degrees. `minStep` and `forceStepToMin` draw a label every 30 degrees,
and the `labeler` adds the degree sign.

{{ render_sample "polar/coordinates" }}

To plot your own objects, see [mappers]({{ website_url }}/docs/{{ platform }}/{{ version }}/Overview.Mappers): in a polar
series the X of the mapping is the angle and the Y is the radius.

## Stroke and fill paints

When `stroke`, `fill`, `geometryStroke` or `geometryFill` are missing, LiveCharts picks them from the theme, based on the
position of the series in the chart. A polar line series takes the same paints, point geometries and `geometrySize` as a line
series; the
[line series article]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Line%20and%20step%20line%20series#stroke-and-fill-paints)
explains them in detail.

::: live
```json
{
  "chart": "polar",
  "series": [
    {
      "type": "polarLine",
      "values": [4, 4, 7, 2, 8],
      "stroke": { "type": "solid", "color": "#0000ff", "strokeThickness": 4 },
      "fill": "#5a0000ff",
      "geometryFill": "#f0f8ff",
      "geometryStroke": { "type": "solid", "color": "#808080", "strokeThickness": 4 },
      "geometrySize": 10
    },
    {
      "type": "polarLine",
      "values": [7, 5, 3, 2, 6],
      "stroke": { "type": "solid", "color": "#ff0000", "strokeThickness": 8 },
      "fill": null,
      "geometryFill": null,
      "geometryStroke": null
    }
  ]
}
```
:::

## Gaps

A `null` value creates a gap in the line. This is controlled by `enableNullSplitting`, which is `true` by default. `isClosed`
applies to each piece of the line, so this example sets it to `false` to keep the pieces open:

::: live
![A polar line with a gap where the value is null]({{ assets_url }}docs/_assets/polarlinesnullsplit.png)

```json
{
  "chart": "polar",
  "series": [
    { "type": "polarLine", "values": [5, 4, 2, null, 3, 8, 6], "lineSmoothness": 0, "isClosed": false }
  ]
}
```
:::

## Data labels

`showDataLabels` draws a label on every point, with a paint from the theme; setting `dataLabelsPaint` also turns them on.
`dataLabelsPosition` places them: `middle` centers the label on the point, `end` moves it away from the center of the chart
and `start` moves it toward the center.

`dataLabelsRotation` rotates the labels, in degrees. Two names make the labels follow the circle: `tangent` turns each label
along the tangent of the circle at its point, and `cotangent` along the line from the center to the point, as in the
[polar line series](#polar-line-series) sample.

::: live
```json
{
  "chart": "polar",
  "series": [
    {
      "type": "polarLine",
      "values": [15, 14, 13, 12, 11, 10, 9, 8],
      "dataLabelsPaint": "#000000",
      "dataLabelsSize": 10,
      "dataLabelsPosition": "end",
      "dataLabelsRotation": "tangent",
      "dataLabelsFormatter": "{value:N1}"
    }
  ],
  "radiusAxes": [{ "maxLimit": 20 }]
}
```
:::

## Angle and radius axes

The chart has the `angleAxes` and `radiusAxes` properties, each a list of axes. When a list is missing or empty, the chart
uses one default axis. The separators of an angle axis are lines from the center, the separators of a radius axis are
circles. `labelsPaint` and `separatorsPaint` set their paints, and `textSize` the size of the labels:

::: live
![A polar chart with blue and green labels]({{ assets_url }}docs/_assets/polar-axes-style.png)

```json
{
  "chart": "polar",
  "series": [{ "type": "polarLine", "values": [5, 2, 1, 4, 3, 3] }],
  "radiusAxes": [
    {
      "textSize": 10,
      "labelsPaint": "#0000ff",
      "separatorsPaint": { "type": "solid", "color": "#778899", "strokeThickness": 2 }
    }
  ],
  "angleAxes": [
    {
      "textSize": 20,
      "labelsPaint": "#008000",
      "separatorsPaint": {
        "type": "solid",
        "color": "#778899",
        "strokeThickness": 2,
        "pathEffect": { "type": "dash", "array": [3, 3] }
      }
    }
  ]
}
```
:::

A polar axis shares most of its properties with a Cartesian axis: `labels`, `labeler`, `minLimit`, `maxLimit`, `minStep`,
`forceStepToMin`, `customSeparators`, `showSeparatorLines`, `isInverted` and `isVisible` work as described in the
[axes article]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Axes). With more than one axis,
`scalesAngleAt` and `scalesRadiusAt` set the index of the axes a series uses, `0` by default.

## Labels and labelers

`labels` names each position of the axis: the label at index `i` is drawn at the value `i`, and values outside the list get
no label. With `labels` the axis step is at least `1`; `forceStepToMin` makes it exactly `1`, so every label is drawn.
`labeler` formats the values instead. This radar chart names the angles and formats the radius with two decimals:

::: live
![A radar chart with the name of a skill at each corner]({{ assets_url }}docs/_assets/polar-star.png)

```json
{
  "chart": "polar",
  "defaults": { "polarLine": { "geometrySize": 0, "stroke": null, "lineSmoothness": 0.2 } },
  "series": [
    { "type": "polarLine", "values": [5, 2, 1, 4, 3, 3] },
    { "type": "polarLine", "values": [3, 5, 2, 3, 4, 5] }
  ],
  "radiusAxes": [{ "labeler": "{value:N2}" }],
  "angleAxes": [
    {
      "labels": ["strength", "stamina", "resistance", "power", "hit points", "mana"],
      "forceStepToMin": true
    }
  ]
}
```
:::

## Labels position and rotation

The labels of a radius axis are drawn along a line from the center. By default that line goes halfway between the first two
spokes of the angle axis, so the labels never sit on a spoke, where the points and the angle labels are. `labelsAngle` sets
the angle of the line in degrees instead: `0` points right, the angle grows clockwise and `initialRotation` does not change
it. It has no effect on an angle axis.

`labelsRotation` rotates the labels, in degrees. On an angle axis, `tangent` and `cotangent` make each label follow the
circle, as they do for [data labels](#data-labels).

:::: variations

::: live
![Angle labels along the circle and rotated radius labels]({{ assets_url }}docs/_assets/polar-labels-rotation.png)

The radius labels are rotated 45 degrees and the angle labels follow the tangent.

```json
{
  "chart": "polar",
  "series": [{ "type": "polarLine", "values": [5, 2, 1, 4, 3, 3] }],
  "radiusAxes": [{ "labelsRotation": 45 }],
  "angleAxes": [{ "labelsRotation": "tangent", "labeler": "angle {value}" }]
}
```
:::

::: live
![Angle labels that point to the center]({{ assets_url }}docs/_assets/polar-labels-rotation2.png)

With `cotangent` the angle labels point to the center.

```json
{
  "chart": "polar",
  "series": [{ "type": "polarLine", "values": [5, 2, 1, 4, 3, 3] }],
  "angleAxes": [{ "labelsRotation": "cotangent", "labeler": "angle {value}" }]
}
```
:::

::::

## Initial rotation

`initialRotation` sets, in degrees, where the angle axis starts. It is `-90` by default, the top of the circle; `0` is the
right side, and positive values turn clockwise.

Changes to `initialRotation`, `innerRadius` and `totalAngle` are animated like any other update.

## Inner radius

`innerRadius` leaves an empty circle at the center of the chart, in pixels, `0` by default. The radius axis starts at its
edge.

## Total angle

`totalAngle` is the angle, in degrees, that the whole angle axis covers, `360` by default. A smaller value draws the chart on
part of the circle. This example uses the three properties to draw a half circle with a hole in the center:

::: live
```json
{
  "chart": "polar",
  "initialRotation": 180,
  "totalAngle": 180,
  "innerRadius": 40,
  "series": [{ "type": "polarLine", "values": [5, 2, 1, 4, 3, 3], "isClosed": false, "fill": null }]
}
```
:::

`fitToBounds`, `false` by default, moves the center of the chart and scales it so the series fill the chart area, which
helps when they use only part of the circle.

## Tooltips and legends

Tooltips and legends work as in a Cartesian chart, see the
[tooltips and crosshairs]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Tooltips%20and%20crosshairs)
and [legends]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Legends) articles. What differs:

- The tooltip shows the points under the pointer; the area of each point is at least 16 pixels wide. There is no finding
  strategy to set.
- Each row shows the radius, formatted with the `labels` or the `labeler` of the radius axis. The header shows the angle only
  when the angle axis has `labels` or a `labeler`.
- `radiusToolTipLabelFormatter` and `angleToolTipLabelFormatter` on the series build those two texts.

`name` is shown in tooltips and legends. A polar chart has no zooming or panning.

## Data, names and updates

- A new value, `chart.get('sales').values.add(7)`, is animated, see
  [automatic updates]({{ website_url }}/docs/{{ platform }}/{{ version }}/Overview.Automatic%20updates).
- `title`, `animationsSpeed`, `easingFunction` and `drawMargin` work as in the
  [Cartesian chart]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Cartesian%20chart%20control).
- `zIndex` sets which series draws on top, and `isVisible` shows or hides the series.
