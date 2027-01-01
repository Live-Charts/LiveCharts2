<!--
To get help on editing this file, see {{ source_url }}docs/readme.md
Samples are pulled from the repository with render_sample, the code shown always matches the samples.
-->

# Pie charts

A chart with `"chart": "pie"` draws pie and doughnut charts with `pie` series. Each series is a slice: the slices share the
circle in proportion to their values. This article covers the chart and the series together. The same chart also draws
gauges, see the [gauges article]({{ website_url }}/docs/{{ platform }}/{{ version }}/PieChart.Gauges).

:::info
Every property is listed in the API explorer:
[PieSeries]({{ website_url }}/api/{{ version }}/LiveChartsCore.SkiaSharpView.PieSeries-3). A property in the JSON has the
name it has in C#, starting with a lower case letter.
:::

## Basic pie

Add one `pie` series with one value for every slice. The angle of a slice is its value divided by the sum of the values of
all the series. By default the first slice starts at 3 o'clock and the next ones follow clockwise.

{{ render_sample "pies/basic" }}

A series with more than one value draws one ring per value, see [nested pies](#nested-pies).

{{~ if javascript ~}}
When the values are in a list, let JavaScript build the series:

```js
const values = [2, 4, 1, 4, 3];

const chart = await JsonChart.load(canvas, {
  chart: 'pie',
  series: values.map(value => ({ type: 'pie', name: `Slice ${value}`, values: [value] }))
});
```
{{~ else if python ~}}
When the values are in a dictionary or a table, let Python build the series:

```python
sales = {"Mary": 10, "Ana": 6, "John": 4}

JsonChart({
    "chart": "pie",
    "series": [{"type": "pie", "name": name, "values": [value]} for name, value in sales.items()]
})
```
{{~ end ~}}

## Doughnut

`maxRadialColumnWidth` limits the width of the slices, from the inner to the outer edge, in pixels. When the slices would be
wider, they keep their outer edge and the center of the pie is left empty, which draws a doughnut that keeps the same ring
width at any chart size. There is no limit by default.

{{ render_sample "pies/doughnut" }}

`radialAlign` sets which edge the slice keeps when it is limited: `outer` (the default), `center` or `inner`.

`innerRadius` sets the radius of the hole instead, in pixels. The hole keeps its size and the ring gets thinner when the
chart gets smaller. `cornerRadius` rounds the corners of every slice, in pixels, and `invertedCornerRadius` inverts the
direction of the curve.

::: live
![A doughnut with a hole of 50 pixels of radius]({{ assets_url }}docs/_assets/pieInnerRadius.png)

```json
{
  "chart": "pie",
  "defaults": { "pie": { "innerRadius": 50, "cornerRadius": 8 } },
  "series": [
    { "type": "pie", "values": [4] },
    { "type": "pie", "values": [2] },
    { "type": "pie", "values": [3] }
  ]
}
```
:::

## Pushout

`pushout` is the distance in pixels between the center of the chart and the slice. `hoverPushout` is the push-out while the
pointer is over the slice, `20` by default; set it to `0` to keep the slices in place on hover. The chart leaves room for the
largest `pushout` or `hoverPushout` of its series, so a slice that moves out stays inside the chart.

{{ render_sample "pies/pushout" }}

## Rotation and direction

Three properties of the chart set where and how the slices are drawn:

- `initialRotation` is the angle, in degrees, where the first slice starts, `0` by default, which is 3 o'clock. Angles grow
  clockwise, so `-90` starts the pie at 12 o'clock.
- `maxAngle` is the angle the whole pie covers, in degrees, `360` by default. `270` draws three quarters of a circle.
- `isClockwise` is `true` by default. When it is `false` the slices follow counterclockwise, and the first slice starts at
  `initialRotation` plus `maxAngle` (the same point when `maxAngle` is `360`).

::: live
![A pie that covers part of a circle]({{ assets_url }}docs/_assets/pie-rotation.png)

```json
{
  "chart": "pie",
  "initialRotation": -225,
  "maxAngle": 270,
  "series": [
    { "type": "pie", "values": [4] },
    { "type": "pie", "values": [2] },
    { "type": "pie", "values": [3] }
  ]
}
```
:::

A change in `initialRotation` or `maxAngle` is animated, as any other change in the chart: `chart.view.maxAngle = 180`.

## Max value

By default the slices fill the whole `maxAngle`, because the total of the pie is the sum of the values. The `maxValue` of
the chart sets that total instead: with a `maxValue` of `100`, a slice with a value of `25` takes a quarter of the
`maxAngle`, and when the values add up to less than `100` part of the circle stays empty. Values above `maxValue` are cut at
`maxValue`.

::: live
```json
{
  "chart": "pie",
  "initialRotation": -90,
  "maxValue": 100,
  "series": [
    { "type": "pie", "values": [25] },
    { "type": "pie", "values": [40] }
  ]
}
```
:::

`minValue` and the series property `isRelativeToMinValue` are meant for gauges, see the
[gauges article]({{ website_url }}/docs/{{ platform }}/{{ version }}/PieChart.Gauges).

## Stroke and fill paints

When `fill` is missing, LiveCharts picks it from the theme, based on the position of the series in the chart. The theme
draws pie series with no `stroke`.

:::: variations

::: live
![A pie with a red border in one slice]({{ assets_url }}docs/_assets/piestroke.png)

`stroke` draws the border of the slice.

```json
{
  "chart": "pie",
  "series": [
    {
      "type": "pie",
      "values": [4],
      "pushout": 8,
      "stroke": { "type": "solid", "color": "#ff0000", "strokeThickness": 3 }
    },
    { "type": "pie", "values": [2] },
    { "type": "pie", "values": [1] },
    { "type": "pie", "values": [4] },
    { "type": "pie", "values": [3] }
  ]
}
```
:::

::: live
![A pie with one yellow slice]({{ assets_url }}docs/_assets/piefill.png)

`fill` paints the inside of the slice.

```json
{
  "chart": "pie",
  "series": [
    { "type": "pie", "values": [4], "pushout": 8, "fill": "#ffff00" },
    { "type": "pie", "values": [2] },
    { "type": "pie", "values": [1] },
    { "type": "pie", "values": [4] },
    { "type": "pie", "values": [3] }
  ]
}
```
:::

::::

## Data labels

Set `showDataLabels` to `true` to draw a label on every slice; setting `dataLabelsPaint` also shows them. When
`dataLabelsPaint` is missing, the theme picks it: a color that reads on the slice, or the text color of the theme for outer
labels. `dataLabelsSize` sets the text size, `16` by default, and `dataLabelsFormatter` the text, the value by default.

`dataLabelsPosition` places the label:

- `middle`, the default, inside the slice, at the middle of its angle.
- `outer`, outside the slice, see [outer labels](#outer-labels).
- `start` and `end`, at the edge where the slice starts or ends, rotated along that edge.
- `chartCenter`, at the center of the chart, used by gauges.

::: live
![A pie with the text of each slice inside it]({{ assets_url }}docs/_assets/pielabels.png)

```json
{
  "chart": "pie",
  "defaults": {
    "pie": {
      "dataLabelsPaint": "#000000",
      "dataLabelsSize": 16,
      "dataLabelsPosition": "middle",
      "dataLabelsFormatter": "{value:N2} elements"
    }
  },
  "series": [
    { "type": "pie", "values": [8] },
    { "type": "pie", "values": [6] },
    { "type": "pie", "values": [4] }
  ]
}
```
:::

In the texts of a pie series, `{stacked.total}` is the sum of the slices and `{stacked.share}` is the part of the point in
that total, from `0` to `1`. This sample uses them in the labels and the tooltips, and gives every series a different
`outerRadiusOffset` (see [nightingale rose](#nightingale-rose)):

{{ render_sample "pies/custom" }}

`dataLabelsRotation` rotates the labels, in degrees. Two names rotate each label to follow its slice: `cotangent` aligns the
text with the radius of the slice, and `tangent` draws it across the radius.

:::: variations

::: live
![Labels along the radius of each slice]({{ assets_url }}docs/_assets/pielabelscotan.png)

With `cotangent`.

```json
{
  "chart": "pie",
  "defaults": {
    "pie": { "showDataLabels": true, "dataLabelsRotation": "cotangent", "dataLabelsFormatter": "{value} elements" }
  },
  "series": [
    { "type": "pie", "values": [8] },
    { "type": "pie", "values": [6] },
    { "type": "pie", "values": [4] }
  ]
}
```
:::

::: live
![Labels across the radius of each slice]({{ assets_url }}docs/_assets/pielabelstan.png)

And with `tangent`.

```json
{
  "chart": "pie",
  "defaults": {
    "pie": { "showDataLabels": true, "dataLabelsRotation": "tangent", "dataLabelsFormatter": "{value} elements" }
  },
  "series": [
    { "type": "pie", "values": [8] },
    { "type": "pie", "values": [6] },
    { "type": "pie", "values": [4] }
  ]
}
```
:::

::::

## Outer labels

With `dataLabelsPosition` set to `outer`, the label is drawn outside the slice, at the middle of its angle. The chart makes
the pie smaller to leave room for the largest outer label. This sample also sets `isClockwise` to `false` and
`initialRotation` to `-90`, so the slices start at 12 o'clock and go counterclockwise.

{{ render_sample "pies/outlabels" }}

## Custom labels

`dataLabel` draws something else instead of a text. This sample draws an SVG icon and the name of the series: the
`content` is a layout with the shapes of the label, see
[custom drawing]({{ website_url }}/docs/{{ platform }}/{{ version }}/Overview.Custom%20drawing).

{{ render_sample "pies/icons" }}

## Nightingale rose

`outerRadiusOffset` makes the slices of a series shorter: it is subtracted, in pixels, from the space the pie can take.
Giving each series a different offset draws a nightingale rose, where both the angle and the length of the slices change.
This sample also sets an `innerRadius`.

{{ render_sample "pies/nightingaleRose" }}

## Nested pies

When the series have more than one value, every value draws a ring: the first value of every series shares the inner ring,
the second value the next ring, and so on. The rings have the same width, and each ring is a pie of its own: the angle of a
slice is its value divided by the sum of the values of that ring. A `null` value draws no slice but keeps its ring, so give
every series the same number of values.

This sample draws countries on the outer ring, their zones in the middle and the sales people inside. Each series has a
value in only one ring, the others are `null`. The series set `hoverPushout` to `0` so the rings stay aligned, show data
labels only on the countries, and hide the other series from the legend with `isVisibleAtLegend`.

{{ render_sample "pies/nested" }}

`relativeInnerRadius` adds space at the inner side of every ring and `relativeOuterRadius` removes space from its outer side,
both in pixels; use them to leave a gap between the rings. When a slice is limited by `maxRadialColumnWidth`, `radialAlign`
sets these values instead.

## Tooltips and legends

The tooltip shows the hovered slice with the series `name` and the value. `toolTipLabelFormatter` builds the value text; a
pie tooltip has no header. The tooltip is placed next to the outer edge of the slice, above it, or below it when there is no
room. `tooltipPosition` is ignored, except `hidden`, which disables the tooltips.

The legend is hidden by default: set `legendPosition` to `top`, `bottom`, `left` or `right` to show it. It lists one entry
per series.

The [tooltips and crosshairs]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Tooltips%20and%20crosshairs)
and [legends]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Legends) articles cover their text, paints
and custom content.

## Title and animations

A pie chart also takes the `title`, `drawMargin`, `animationsSpeed` and `easingFunction` of every chart; the basic sample
sets a `title`. See the
[Cartesian chart]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Cartesian%20chart%20control#title)
and [animations]({{ website_url }}/docs/{{ platform }}/{{ version }}/Overview.Animations) articles.

## Data, names and updates

- A new value, `chart.get('sales').values[0] = 7`, is animated, see
  [automatic updates]({{ website_url }}/docs/{{ platform }}/{{ version }}/Overview.Automatic%20updates).
- To plot your own objects, see [mappers]({{ website_url }}/docs/{{ platform }}/{{ version }}/Overview.Mappers).
- `name` is shown in tooltips and legends. When it is missing, the tooltip shows the value without a series name.
- `isVisible` shows or hides the series, and the other slices take its space. `zIndex` sets which series draws on top.
