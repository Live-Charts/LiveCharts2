<!--
To get help on editing this file, see {{ source_url }}docs/readme.md
Samples are pulled from the repository with render_sample, the code shown always matches the samples.
-->

# Tooltips and crosshairs

A tooltip is a popup that shows the points under the pointer. The chart decides which points to show with its
`findingStrategy`, places the popup with `tooltipPosition`, and builds its text with the tooltip formatters of each
series. A crosshair is a line that follows the pointer across the plot area, with a label on the axis; it is set on
the axes. Legends have their own
[article]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Legends).

## Behaviour

With a mouse, the tooltip opens when the pointer moves over a point and closes when the pointer leaves the chart.
On a touch screen, slide your finger sideways over the chart to open it; it closes when the finger goes up. A finger that
goes up or down [scrolls the page]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Zooming%20and%20panning#scrolling-the-page).
The tooltip also closes when the user starts panning the chart.

Every series takes part in the tooltip. Set `isHoverable` to `false` on a series to leave it out, it is `true` by
default.

The tooltip is drawn in the canvas of the chart, so it can not go outside of it.

## Tooltip position

`tooltipPosition` places the tooltip. The default is `auto`: the tooltip goes above the hovered points, or below
them when all of them are under the pivot of their series, such as negative columns. `top`, `bottom`, `left`,
`right` and `center` place it at that side of the hovered points, or at their center. When the tooltip does not fit
in the chart at the requested side, it moves to another one. `hidden` disables tooltips.

A pie chart always places the tooltip on the hovered slice, it only takes `hidden` from this property.

## Finding strategy

Every point drawn by the library has a hover area, the zone of the chart that selects that point. `findingStrategy` sets how
the chart compares the pointer position with those areas, to pick the points shown in the tooltip and the points passed to
the events, such as `dataPointerDown`.

**compareAll**: selects the points whose hover area contains the pointer.

![tooltips]({{ assets_url }}docs/_assets/tsm_cac.gif)

**compareOnlyX**: selects the points whose hover area contains the pointer on the X axis, the Y position is ignored.

![tooltips]({{ assets_url }}docs/_assets/tsm_cxc.gif)

**compareOnlyY**: selects the points whose hover area contains the pointer on the Y axis, the X position is ignored.

![tooltips]({{ assets_url }}docs/_assets/tsm_cyc.gif)

**exactMatch**: selects the points whose drawn shape contains the pointer.

![tooltips]({{ assets_url }}docs/_assets/tsm_cec.gif)

**compareAllTakeClosest**, **compareOnlyXTakeClosest**, **compareOnlyYTakeClosest** and **exactMatchTakeClosest**
compare the same way, but when several points of a series match, they keep only the closest to the pointer, one
point per series.

**automatic** is the default. Each series prefers a strategy: line, step line, column, financial and box series
prefer `compareOnlyXTakeClosest`, row series prefer `compareOnlyYTakeClosest`, and the others, such as scatter and
heat series, prefer none. When all the visible series prefer the same strategy the chart uses it, otherwise it uses
`compareAllTakeClosest`.

To show only the column under the pointer, and not all the ones of the category:

::: live
![Only the column under the pointer is in the tooltip]({{ assets_url }}docs/_assets/custom-ha.gif)

```json
{
  "findingStrategy": "exactMatch",
  "series": [
    { "type": "column", "name": "Mary", "values": [2, 5, 4, 6] },
    { "type": "column", "name": "Ana", "values": [3, 1, 6, 4] }
  ]
}
```
:::

## Tooltip text

The default tooltip shows a header, then one row per point with the symbol of the series, its `name` and the value. A series
with no name shows no name in the tooltip. Two properties of the series change those texts:

- `yToolTipLabelFormatter` is the value of each row.
- `xToolTipLabelFormatter` is the header, from the first point in the tooltip.

When they are missing, a line or column series formats the value with the `labels` or the `labeler` of its Y axis.
The header uses the `labels` or the `labeler` of its X axis, and is left out while the X axis has neither. A row
series is horizontal, so it takes the value from the X axis and the header from the Y axis. Some series have their own text:
a scatter series shows the X and the Y, a financial series the high, open, close and low values, and a range series both
ends of the range.

Both are a text with values in braces{{ if javascript }}, or a function{{ end }}:

::: live
![A tooltip with a header and money values]({{ assets_url }}docs/_assets/tooltip-format3.png)

```json
{
  "series": [
    {
      "type": "line",
      "values": [2, 1, 3, 5, 3, 4, 6],
      "fill": null,
      "geometrySize": 20,
      "xToolTipLabelFormatter": "X = {index}",
      "yToolTipLabelFormatter": "${value:N2}"
    },
    {
      "type": "line",
      "geometry": "star",
      "values": [4, 2, 5, 2, 4, 5, 3],
      "fill": null,
      "geometrySize": 20,
      "yToolTipLabelFormatter": "${value:N2}"
    }
  ]
}
```
:::

These are the values that a text can use:

| | |
|---|---|
| `{value}` | the value of the point, a date when its axis has dates |
| `{index}` | the position of the point |
| `{series}` | the name of the series |
| `{model.name}` | a property of your own object |
| `{label}`, `{valueLabel}` | the header and the value, as the default tooltip writes them |

With your own objects, a tooltip can show everything that the object has:

::: live
```json
{
  "series": [
    {
      "type": "column",
      "values": [
        { "city": "Tokyo", "people": 37, "country": "Japan" },
        { "city": "Delhi", "people": 33, "country": "India" },
        { "city": "Shanghai", "people": 29, "country": "China" }
      ],
      "mapping": { "y": "model.people" },
      "xToolTipLabelFormatter": "{model.city}, {model.country}",
      "yToolTipLabelFormatter": "{value:N0} million people"
    }
  ],
  "xAxes": [{ "labels": ["Tokyo", "Delhi", "Shanghai"] }]
}
```
:::

{{~ if javascript ~}}
A function receives the point and returns the text:

```js
await JsonChart.load(canvas, {
  series: [{ type: 'column', values: [2, 5, 4], yToolTipLabelFormatter: '@describe' }]
}, {
  describe: point => point.value > 4 ? `${point.value}, the best!` : `${point.value}`
});
```
{{~ else if python ~}}
When a format is not enough, write the text of each point in your data, and use it as `{model.text}`:

```python
sales = [2, 5, 4]

JsonChart({
    "series": [{
        "type": "column",
        "values": [{"value": value, "text": f"{value}, the best!" if value == max(sales) else str(value)} for value in sales],
        "mapping": {"y": "model.value"},
        "yToolTipLabelFormatter": "{model.text}"
    }]
})
```
{{~ end ~}}

Pie series have no X and Y, they use `toolTipLabelFormatter` for the value and show no header.

## Stacked values

The points of the series that stack (stacked area, stacked step area, stacked column, stacked row and pie series) know their
place in the stack: `{stacked.start}`, `{stacked.end}`, `{stacked.total}`, and `{stacked.share}`, the part of the point in that
total. See the
[stacked series article]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Stacked%20series).

::: live
![A tooltip with the share of each point]({{ assets_url }}docs/_assets/tooltip-format4.png)

```json
{
  "series": [
    {
      "type": "stackedColumn",
      "values": [2, 1, 3, 5, 3, 4, 6],
      "yToolTipLabelFormatter": "{value} / {stacked.total} ({stacked.share:P2})"
    },
    {
      "type": "stackedColumn",
      "values": [4, 2, 5, 2, 4, 5, 3],
      "yToolTipLabelFormatter": "{value} / {stacked.total} ({stacked.share:P2})"
    }
  ]
}
```
:::

## Tooltip style

`tooltipTextPaint`, `tooltipTextSize` and `tooltipBackgroundPaint` style the default tooltip. When they are missing, the theme
draws the text at size `16`, dark gray on a light gray background with a shadow (light gray on a dark gray background in the
dark theme). A text wider than 170 pixels wraps to the next line.

::: live
![A tooltip with its own colors and font]({{ assets_url }}docs/samples/general/templatedTooltips/styling-tooltips.png)

```json
{
  "tooltipTextSize": 18,
  "tooltipTextPaint": { "type": "solid", "color": "#f2f4c3", "fontFamily": "Courier New", "fontWeight": "bold" },
  "tooltipBackgroundPaint": "#480032",
  "series": [
    { "type": "column", "name": "Mary", "values": [2, 5, 4] },
    { "type": "column", "name": "Ana", "values": [3, 1, 6] }
  ]
}
```
:::

## Custom tooltips

The `tooltip` property of the chart has the elements of your own tooltip:

- `itemTemplate` is created for each point of the tooltip.
- `content` is the layout around them, and `{ "type": "items" }` is the place of the items in it. Without a `content`, the
  items are one below the other.

They use the shapes, texts and layouts of
[custom drawing]({{ website_url }}/docs/{{ platform }}/{{ version }}/Overview.Custom%20drawing), and a `miniature`, the symbol
of the series. The texts have the values of the point, and `$theme.tooltipTextPaint` is the color of the theme:

::: live
```json
{
  "series": [
    { "type": "column", "name": "Mary", "values": [2, 5, 4] },
    { "type": "column", "name": "Ana", "values": [3, 1, 6] }
  ],
  "xAxes": [{ "labels": ["January", "February", "March"] }],
  "tooltip": {
    "content": {
      "type": "stackLayout",
      "orientation": "vertical",
      "padding": 8,
      "children": [
        { "type": "labelGeometry", "text": "Sales of {label}", "textSize": 18, "paint": "$theme.tooltipTextPaint", "padding": 4 },
        { "type": "items" }
      ]
    },
    "itemTemplate": {
      "type": "stackLayout",
      "orientation": "horizontal",
      "children": [
        { "type": "miniature" },
        { "type": "labelGeometry", "text": "{series}: {value:N2}", "paint": "$theme.tooltipTextPaint", "padding": 4 }
      ]
    }
  }
}
```
:::

In this sample, each data point has an SVG path, and the tooltip draws that path next to the value. The tooltip also has its
box: `fill`, `stroke`, `wedge` (the triangle that points to the hovered point), and `easing` and `animationsSpeed`, how it
moves.

{{ render_sample "general/templatedTooltips" }}

{{~ if javascript ~}}
A text or a paint of the tooltip can be a function. In the `itemTemplate` it receives the point, and in the `content` all the
points, for example to write a total:

```js
await JsonChart.load(canvas, {
  series: [{ type: 'column', name: 'Mary', values: [2, 5, 4] }, { type: 'column', name: 'Ana', values: [3, 1, 6] }],
  tooltip: {
    content: {
      type: 'stackLayout',
      orientation: 'vertical',
      padding: 8,
      children: [
        { type: 'items' },
        { type: 'labelGeometry', text: '@total', paint: '$theme.tooltipTextPaint', padding: 4 }
      ]
    },
    itemTemplate: { type: 'labelGeometry', text: '{series}: {value}', paint: '@tone', padding: 4 }
  }
}, {
  total: points => `Total: ${points.reduce((sum, point) => sum + point.value, 0)}`,
  tone: point => point.value > 4 ? '#008000' : '#ff0000'
});
```
{{~ end ~}}

{{~ if javascript ~}}
## Tooltips in HTML

To show the points in an element of your page instead of the canvas, hide the tooltip and use the `hoveredPointsChanged`
event, see the [events article]({{ website_url }}/docs/{{ platform }}/{{ version }}/Overview.Events):

```js
await JsonChart.load(canvas, {
  tooltipPosition: 'hidden',
  hoveredPointsChanged: '@onHover',
  series: [{ type: 'column', values: [2, 5, 4] }]
}, {
  onHover: ({ newPoints }) => {
    details.textContent = newPoints.map(point => point.value).join(', ');
  }
});
```
{{~ else if python ~}}
## Tooltips in a widget

To show the points in a widget of the notebook, hide the tooltip and use the `hoveredPointsChanged` event, see the
[events article]({{ website_url }}/docs/{{ platform }}/{{ version }}/Overview.Events#hovered-points).
{{~ end ~}}

## Crosshairs

Crosshairs are set on each axis. `crosshairPaint` draws a line that follows the pointer while it is over the plot
area: a vertical line for an X axis, a horizontal one for a Y axis. An axis with no `crosshairPaint` draws no
crosshair. The line is removed when the tooltip closes.

- `crosshairLabelsPaint` draws a label on the axis with the value under the pointer, formatted with the `labels` or
  `labeler` of the axis and at the axis `textSize`.
- `crosshairLabelsBackground` is the background color of that label, and `crosshairPadding` its padding; when the
  padding is missing, the axis `padding` is used.
- `crosshairSnapEnabled` moves the line to the point closest to the pointer, among the visible series that use that
  axis, and the label shows the value of that point. It is `false` by default.

In this sample both axes draw a crosshair, and only the Y crosshair snaps to the points:

{{ render_sample "axes/crosshairs" }}

{{~ if javascript ~}}
When axes are shared between charts with `SharedAxes.set`, the crosshair moves in all of them, see the
[shared axes]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Axes#shared-axes).
{{~ end ~}}
