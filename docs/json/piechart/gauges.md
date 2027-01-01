<!--
To get help on editing this file, see {{ source_url }}docs/readme.md
Samples are pulled from the repository with render_sample, the code shown always matches the samples.
-->

# Gauges

A gauge is a pie chart that shows one or more values against a fixed range, set by the `minValue` and `maxValue` of the
chart. A solid gauge fills an arc up to each value. An angular gauge draws colored sections, ticks and a needle that points
at the value. Gauge series are pie series, so they take every property described in the
[pie charts article]({{ website_url }}/docs/{{ platform }}/{{ version }}/PieChart.Pie%20charts); this article covers only
what is specific to gauges.

:::info
Every property is listed in the API explorer:
[PieSeries]({{ website_url }}/api/{{ version }}/LiveChartsCore.SkiaSharpView.PieSeries-3),
[NeedleVisual]({{ website_url }}/api/{{ version }}/LiveChartsCore.SkiaSharpView.VisualElements.NeedleVisual) and
[AngularTicksVisual]({{ website_url }}/api/{{ version }}/LiveChartsCore.SkiaSharpView.VisualElements.AngularTicksVisual). A property in the
JSON has the name it has in C#, starting with a lower case letter.
:::

## Basic gauge

Set the `minValue` and `maxValue` of the chart to the range of the gauge, then add a `gauge` series with its `gaugeValue`.
When `maxValue` is missing, the chart uses the sum of the values, as a regular pie chart does, and the gauge is always full.

The theme places the value at the center of the chart (`dataLabelsPosition` is `chartCenter`) and rounds the ends of the arc
with a `cornerRadius` of `8`. `initialRotation` is the angle where the arc starts, in degrees: `0` is the right side of the
chart and the angles grow clockwise, so `-90` starts at the top. `maxRadialColumnWidth` limits the width of the arc in
pixels; the arc stays at the outer edge of the chart.

{{ render_sample "pies/gauge1" }}

## Angles

`maxAngle` is the angle the whole range covers, `360` by default. This sample draws a 270 degree gauge: it starts at `-225`,
the bottom left, and ends at the bottom right, leaving the gap at the bottom. Set `isClockwise` to `false` to fill the arc
in the other direction.

{{ render_sample "pies/gauge2" }}

## Background

A `gaugeBackground` series draws the whole arc, from `minValue` to `maxValue`, behind the values. It is not shown in the
legend, and the theme fills it with a light gray (a light transparent white in the dark theme). Give it the same radius
properties as the values, `innerRadius` in the sample above, so both arcs match.

## Multiple values

Add one `gauge` series for each value. Each one gets its own ring: the first one is the inner ring. `innerRadius` leaves a
hole in the center, and `relativeInnerRadius` and `relativeOuterRadius` leave space between the rings. The background draws
behind every ring.

Here the labels go at the `start` of each arc, and the `dataLabelsFormatter` adds the series name to the value. The
properties that every gauge shares are in the `defaults` of the chart.

{{ render_sample "pies/gauge3" }}

## Slim gauges

A small `maxRadialColumnWidth` draws each value as a thin line. This sample sets it to `5`, places the labels at the `end` of
each arc, and hides the background by setting its `fill` to `null`.

{{ render_sample "pies/gauge4" }}

## Updating the value

Give the series an `id`, then set its `gaugeValue`, and the gauge animates to the new value.

{{~ if javascript ~}}
```js
chart.get('speed').gaugeValue = 65;
```
{{~ else if python ~}}
```python
chart.get("speed").gaugeValue = 65
```
{{~ end ~}}

{{ render_sample "pies/gauge5" }}

See [automatic updates]({{ website_url }}/docs/{{ platform }}/{{ version }}/Overview.Automatic%20updates) for more.

## Angular gauge

An angular gauge has three parts:

- **Sections**: one `angularGauge` series for each section. All the sections share one ring and are placed one after
  another, in order, starting at `minValue`: each `gaugeValue` is the length of its section, not its end. In this sample the
  sections `60`, `30` and `10` cover 0 to 60, 60 to 90 and 90 to 100. Sections have no data labels, do not react to the
  pointer and do not animate. `outerRadiusOffset` makes the ring smaller to leave room for the ticks.
- **Ticks**: `angularTicks` draws an arc with ticks and labels along the range. The step between ticks is about a tenth of
  the range, rounded up to 1, 2 or 5 times a power of ten, with four smaller ticks between two labels. `outerOffset` moves
  the arc and the ticks in from the edge of the chart, `labelsOuterOffset` does the same for the labels, `ticksLength` is
  the length of the ticks, `labelsSize` the size of the labels (`12` by default) and `labeler` formats them.
- **Needle**: `needle` points at its `value`. `width` is `20` in the theme, and `fill` paints it. Change `value` to move it.

The ticks and the needle are visual elements, so they go in the `visualElements` of the chart. Both use the `minValue`,
`maxValue`, `initialRotation` and `maxAngle` of the chart, so set them, and both only work in a pie chart.

{{ render_sample "pies/angularGauge" }}

The theme rounds gauge slices with a `cornerRadius` of `8`; this sample sets it to `0` so the sections join with square ends.

To move the needle, set its value:

{{~ if javascript ~}}
```js
chart.get('needle').value = 80;
```
{{~ else if python ~}}
```python
chart.get("needle").value = 80
```
{{~ end ~}}

This gauge changes the color of each part, and formats the labels:

::: live
```json
{
  "chart": "pie",
  "initialRotation": -225,
  "maxAngle": 270,
  "minValue": 0,
  "maxValue": 100,
  "defaults": {
    "angularGauge": { "maxRadialColumnWidth": 10, "cornerRadius": 0, "outerRadiusOffset": 60 }
  },
  "series": [
    { "type": "angularGauge", "gaugeValue": 70, "fill": "#4caf50" },
    { "type": "angularGauge", "gaugeValue": 30, "fill": "#f44336" }
  ],
  "visualElements": [
    { "type": "angularTicks", "labeler": "{value}%", "outerOffset": 60, "labelsOuterOffset": 15, "ticksLength": 10 },
    { "type": "needle", "value": 45, "width": 12, "fill": "#ff9800" }
  ]
}
```
:::
