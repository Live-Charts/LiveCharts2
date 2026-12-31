<!--
To get help on editing this file, see {{ source_url }}docs/readme.md
Samples are pulled from the repository with render_sample, the code shown always matches the samples.
-->

# Legends

A legend lists the series of a chart, each one with a small shape drawn with the series paints (the miniature) and
the series name. Charts do not show a legend until you set `legendPosition`. The default legend can be styled with a
few chart properties, and it can be replaced by your own.

## Legend position

`legendPosition` places the legend at the `top`, `bottom`, `left` or `right` of the chart. The default is `hidden`,
which draws no legend. The chart makes room for the legend, so the plot area gets smaller by the size of the legend.

::: live
```json
{
  "legendPosition": "bottom",
  "series": [
    { "type": "column", "name": "Mary", "values": [2, 5, 4] },
    { "type": "column", "name": "Ana", "values": [3, 1, 6] }
  ]
}
```
:::

At `top` and `bottom` the default legend places the series in a row, centered, and starts a new row when the row
is wider than the chart. At `left` and `right` it places them in a column, centered vertically, and starts a new
column when the column is taller than the chart.

## Legend text and background

`legendTextPaint`, `legendTextSize` and `legendBackgroundPaint` style the default legend. When they are missing, the theme
draws the names at size `16`, in dark gray (light gray in the dark theme), with no background. A name wider than 170 pixels
wraps to the next line.

::: live
![A legend with its own colors and font]({{ assets_url }}docs/_assets/legend-custom-style.png)

```json
{
  "legendPosition": "left",
  "legendTextSize": 18,
  "legendTextPaint": { "type": "solid", "color": "#323232", "fontFamily": "Courier New" },
  "legendBackgroundPaint": "#f0f0f0",
  "series": [
    { "type": "column", "name": "Mary", "values": [2, 5, 4] },
    { "type": "column", "name": "Ana", "values": [3, 1, 6] }
  ]
}
```
:::

Tooltips have their own `tooltipTextPaint`, `tooltipTextSize` and `tooltipBackgroundPaint` properties, see the
[tooltips article]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Tooltips%20and%20crosshairs).

## Which series appear

The legend shows the `name` of each series, so set it on every series that appears in the legend. Set `isVisibleAtLegend` to
`false` to leave a series out of the legend, it is `true` by default:

::: live
```json
{
  "legendPosition": "right",
  "series": [
    { "type": "column", "name": "Mary", "values": [2, 5, 4] },
    { "type": "column", "name": "Ana", "values": [3, 1, 6] },
    { "type": "line", "name": "Goal", "values": [4, 4, 4], "fill": null, "isVisibleAtLegend": false }
  ]
}
```
:::

`isVisibleAtLegend` does not depend on `isVisible`: a series hidden with `"isVisible": false` is still listed in the
default legend. The default legend does not react to the pointer, so clicking an item does not hide its series. To
let users hide series, change `isVisible` from {{ if javascript }}your own page{{ else }}a widget{{ end }}:

{{~ if javascript ~}}
```js
checkbox.onchange = () => {
  chart.get('mary').isVisible = checkbox.checked;
};
```
{{~ else if python ~}}
```python
def on_change(change):
    chart.get("mary").isVisible = change["new"]

checkbox = ipywidgets.Checkbox(value=True, description="Mary")
checkbox.observe(on_change, "value")
display(checkbox, chart)
```
{{~ end ~}}

## Series miniature

The shape next to each name is the miniature of the series, drawn with the series paints. A column or row series
draws a small bar. A line series draws its point geometry, or a short line when the points are hidden. Tooltips draw the same
miniature.

`miniatureShapeSize` sets the size of the miniature, `12` by default, and `miniatureStrokeThickness` the thickness of
its stroke, `2` by default:

::: live
```json
{
  "legendPosition": "right",
  "series": [
    { "type": "line", "name": "Mary", "values": [4, 2, 5, 3, 9], "miniatureShapeSize": 30, "miniatureStrokeThickness": 6 }
  ]
}
```
:::

## Custom legends

The `legend` property of the chart has the elements of your own legend. `itemTemplate` is created for each series, and
`content` is the layout around them, where `{ "type": "items" }` is the place of the items. The texts of the `itemTemplate`
can use `{series}`, the name of the series, and `{index}`.

They use the shapes, texts and layouts of
[custom drawing]({{ website_url }}/docs/{{ platform }}/{{ version }}/Overview.Custom%20drawing), and a `miniature`, the symbol
of the series. In this sample the legend stacks the items vertically, and each one has a taller miniature and a larger text.

{{ render_sample "general/templatedLegends" }}

{{~ if javascript ~}}
## Legends in HTML

A legend can also be a normal part of your page, with links, buttons or anything else: leave `legendPosition` hidden, and
write the names yourself. Set the paints of the series in the JSON, so the page knows their colors.
{{~ end ~}}

## Heat legend

A heat series has no miniature to show, so for a heat map use a `heatLegend`: it draws the colors of the `heatMap` as a
gradient, with the lowest and highest weights at its ends. It follows the same `legendPosition`, `legendTextSize` and
`legendBackgroundPaint` properties. See the
[basic heat map]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Heat%20series#basic-heat-map)
sample.
