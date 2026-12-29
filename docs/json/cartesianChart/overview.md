<!--
To get help on editing this file, see {{ source_url }}docs/readme.md
Samples are pulled from the repository with render_sample, the code shown always matches the samples.
-->

# Cartesian chart control

The cartesian chart draws data in the
[Cartesian coordinate system](https://en.wikipedia.org/wiki/Cartesian_coordinate_system): every point has an X and a
Y coordinate. It is the default kind of chart, so the `"chart"` can be missing in the JSON. This article shows the properties
of the chart itself; each part of it (series, axes, tooltips, legends, zooming) has its own article.

:::info
Every property is listed in the API explorer:
[CartesianChart]({{ website_url }}/api/{{ version }}/LiveChartsCore.Kernel.Sketches.ICartesianChartView). A property in the
JSON has the name it has in C#, starting with a lower case letter.
:::

## Add the chart

A chart needs its `series`:

::: live
![A line and a column series]({{ assets_url }}docs/_assets/cc-mvp.png)

```json
{
  "series": [
    { "type": "line", "values": [4, 6, 5, 3, -3, -1, 2] },
    { "type": "column", "values": [2, 5, 4, -2, 4, -3, 5] }
  ]
}
```
:::

The main components of the chart are the series, the
[axes]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Axes), the
[tooltip]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Tooltips%20and%20crosshairs) and the
[legend]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Legends):

![image]({{ assets_url }}docs/_assets/chart-overview.png)

The previous example does not set the axes, the tooltip, the legend or the colors of the series: LiveCharts picks them
from the theme. Set them only when you need something different.

## Series

The `type` of a series is what it draws. A chart can have many series, also of different types:

| `type` | Article |
|---|---|
| `line`, `stepLine` | [Line and step line series]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Line%20and%20step%20line%20series) |
| `column`, `row` | [Column and row series]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Column%20and%20row%20series) |
| `stackedArea`, `stackedStepArea`, `stackedColumn`, `stackedRow` | [Stacked series]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Stacked%20series) |
| `rangeLine`, `rangeColumn`, `rangeRow` | [Range series]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Range%20series) |
| `scatter` | [Scatter and bubble series]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Scatter%20and%20bubble%20series) |
| `heat` | [Heat series]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Heat%20series) |
| `candlesticks`, `ohlc` | [Financial series]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Financial%20series) |
| `box` | [Box series and error bars]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Box%20series%20and%20error%20bars) |

## Axes

The chart has the `xAxes` and `yAxes` properties, each a list of axes. When a list is missing, the chart uses one default
axis. In this example `labels` names each category of the X axis and `labeler` writes the values of the Y axis as money:

::: live
![Columns with names in the X axis and money in the Y axis]({{ assets_url }}docs/_assets/1.7.labels.png)

```json
{
  "series": [{ "type": "column", "values": [200, 558, 458, 249] }],
  "xAxes": [{ "labels": ["Anne", "Johnny", "Zac", "Rosa"] }],
  "yAxes": [{ "labeler": "${value:N2}" }]
}
```
:::

The [axes article]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Axes) covers every axis
feature: names, labels, separators, paints, limits, positions and multiple axes. Date, time and logarithmic axes are
in the [time and logarithmic scales]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Time%20and%20logarithmic%20scales)
article.

## Title

The `title` is a visual at the top of the chart, centered, and the chart leaves room for it above the plot. A `label` draws a
text; when it has no `paint`, the theme picks it.

::: live
```json
{
  "title": { "type": "label", "text": "My chart title", "textSize": 25, "padding": 15 },
  "series": [{ "type": "line", "values": [4, 6, 5, 3, 7, 2] }]
}
```
:::

## Tooltips and legends

The tooltip shows the hovered points. `tooltipPosition` places it: `auto` by default, which picks a position based on
the space available, or `top`, `bottom`, `left`, `right` and `center`. `hidden` disables tooltips.

The legend lists the series. It is hidden by default: set `legendPosition` to `top`, `bottom`, `left` or `right`
to show it.

The [tooltips and crosshairs]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Tooltips%20and%20crosshairs)
and [legends]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Legends) articles cover their
text, paints and your own templates.

## Zooming and panning

Zooming and panning are disabled by default. Set `zoomMode` to `x`, `y` or `both` to enable them on those axes, see
the [zooming and panning article]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Zooming%20and%20panning)
for every mode and option.

## Draw margin

The draw margin is the area where the series are drawn, inside the axes. `drawMargin` sets the space between the
edges of the canvas and that area: a number for all the sides, `[horizontal, vertical]`, or `[left, top, right, bottom]`. When
it is missing, the chart calculates it so the axes, the title and the legend fit; `null` in a side calculates only that one.

::: live
![A chart with a draw margin]({{ assets_url }}docs/_assets/drawmargin.png)

```json
{
  "drawMargin": [70, null, null, null],
  "series": [{ "type": "line", "values": [4, 6, 5, 3, 7, 2] }]
}
```
:::

When you set a side, the axis labels, the title or the legend on that side must fit in that space.

## Draw margin frame

`drawMarginFrame` paints the draw margin area: `fill` paints the background and `stroke` the border.

::: live
![A chart with a light blue background and a black border]({{ assets_url }}docs/_assets/drawmarginframe.png)

```json
{
  "drawMarginFrame": {
    "fill": "#f0f8ff",
    "stroke": { "type": "solid", "color": "#000000", "strokeThickness": 3 }
  },
  "series": [{ "type": "line", "values": [4, 6, 5, 3, 7, 2] }]
}
```
:::

## Sections

A section highlights a range of values in the chart. Each item of `sections` sets its limits with four properties, in the scale
of the axes:

- `xi` and `xj`: where the section starts and ends on the X axis.
- `yi` and `yj`: where the section starts and ends on the Y axis.

A limit that is missing leaves that side open: with no `xi` the section starts at the beginning of the X axis, and with no
`xj` it goes to the end. When both limits of an axis are missing, the section covers the whole axis. `fill` paints the section
and `stroke` its border. `label` draws a text in the section; it is drawn only with a `labelPaint`, and `labelSize` sets its
size, `12` by default.

This sample creates a section from 3 to 4 on the X axis, a section from 5 to 6 on the X axis and from 2 to 8 on the Y
axis, and a labeled section from 8 to the end of the X axis.

{{ render_sample "general/sections" }}

When both limits on an axis are the same, the section is a line. Here `yi` and `yj` are both `8` and the X limits are
missing, so the `stroke` draws a dashed line across the chart at Y = 8:

::: live
![A dashed red line at 8, and a blue section from 4 to 6]({{ assets_url }}docs/samples/general/sections/result2.png)

```json
{
  "series": [{ "type": "line", "values": [2, 5, 7, 9, 6, 4, 8, 5] }],
  "sections": [
    {
      "yi": 8,
      "yj": 8,
      "stroke": {
        "type": "solid",
        "color": "#ff0000",
        "strokeThickness": 3,
        "pathEffect": { "type": "dash", "array": [6, 6] }
      }
    },
    { "xi": 4, "xj": 6, "fill": "#300000ff" }
  ]
}
```
:::

With more than one axis, `scalesXAt` and `scalesYAt` set the index of the axes the section uses, `0` by default.

## Animations

The chart animates every change. `animationsSpeed` sets how long an animation takes, 800 milliseconds by default, and
`easingFunction` sets its curve, `exponentialOut` by default. `"easingFunction": null` disables animations. See the
[animations article]({{ website_url }}/docs/{{ platform }}/{{ version }}/Overview.Animations).

## Updates

The chart updates by itself when you change it, `chart.get('sales').values.add(7)`, see
[automatic updates]({{ website_url }}/docs/{{ platform }}/{{ version }}/Overview.Automatic%20updates). It waits
`updaterThrottler` after a change, 50 milliseconds by default, and draws all the changes that arrive in that time in one
update.
