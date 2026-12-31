<!--
To get help on editing this file, see {{ source_url }}docs/readme.md
Samples are pulled from the repository with render_sample, the code shown always matches the samples.
-->

# Range series

A range series draws each point from a low value to a high value, instead of from zero to a single value. A
`rangeLine` draws two curves, one through the high values and one through the low values, and fills the band
between them. A `rangeColumn` draws a vertical bar from the low value to the high value, and a `rangeRow`
draws a horizontal one. All three take the same data, so this article covers them together.

## Range values

The `rangeValue` model has the two ends of each point, `low` and `high`. The X coordinate of a point is its index in `values`,
like a plain number in a line or column series.

::: live
```json
{
  "series": [
    {
      "type": "rangeLine",
      "modelType": "rangeValue",
      "values": [{ "low": 8, "high": 16 }, { "low": 9, "high": 17 }, { "low": 11, "high": 20 }]
    }
  ]
}
```
:::

A change in `low` or `high` updates the point. When either of them is `null`, the point is empty: a range line breaks there,
and a range bar is not drawn. When the axis limits are missing, the value axis grows to fit both the low and the high values.

{{~ if javascript ~}}
```js
chart.get('temperature').values[1].high = 25;
```
{{~ else if python ~}}
```python
chart.get("temperature").values[1].high = 25
```
{{~ end ~}}

## Range line

`stroke` draws both curves and `fill` paints the band between them. `geometryFill`, `geometryStroke` and
`geometrySize` style the point drawn at both ends of every value. Set `fill` to `null` to draw only the two curves,
or set `stroke` to `null` to draw only the band. When the paints are missing, the theme styles the series like a
line series.

This sample plots the monthly low and high temperatures. The X axis uses `labels` for the months, and the Y axis a
`labeler` that adds the unit.

{{ render_sample "lines/range" }}

The hover area of each value covers the whole band at that X, from the low point to the high point, so the tooltip
opens anywhere inside the band, not only over the points.

## Range columns

A `rangeColumn` draws each bar from `low` to `high` on the Y axis. `low` does not need to be the smaller
value, the bar always covers the space between both.

A waterfall chart uses that: each bar goes from the previous total (`low`) to the new total (`high`), so a step that
lowers the total has a `low` greater than its `high`. The first and last bars start at zero to show the totals.
The X axis names each step with `labels`, {{ if javascript }}and a function writes the change of each step in the tooltip{{ else }}with the change of each one{{ end }}:

{{ render_sample "bars/waterfall" }}

## Range rows

A `rangeRow` draws each bar from `low` to `high` on the X axis. A Gantt chart uses it with dates: `low` and `high` are the
start and the end of each task, a `dateTimeAxis` on the X axis writes the dates, and the Y axis names the tasks with `labels`.

{{ render_sample "bars/gantt" }}

## Tooltips

By default, the tooltip shows each point as `low → high`, both formatted by the value axis: its `labels` when it has
them, otherwise its `labeler`. The value axis is the Y axis for range lines and columns, and the X axis for range
rows.

`yToolTipLabelFormatter` replaces that text, with `{model.low}` and `{model.high}`:

::: live
```json
{
  "series": [
    {
      "type": "rangeColumn",
      "modelType": "rangeValue",
      "values": [{ "low": 8, "high": 16 }, { "low": 9, "high": 17 }, { "low": 11, "high": 20 }],
      "yToolTipLabelFormatter": "from {model.low:N1} to {model.high:N1}"
    }
  ]
}
```
:::

On a range row, `yToolTipLabelFormatter` still sets this text, even though the values are on the X axis. The title of
the tooltip is the label of the Y axis for that row, and `xToolTipLabelFormatter` replaces it.

## Shared with line and column series

Range series take most properties of the series they are based on, so these articles apply to them too:

- The range line has the paints, `lineSmoothness`, `geometrySize`, `enableNullSplitting` and data labels of the
  [line series]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Line%20and%20step%20line%20series).
  `lineSmoothness` applies to both curves.
- Range columns and rows have the paints, `rx`, `ry`, `maxBarWidth`, `padding` and `ignoresBarPosition` of the
  [column and row series]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Column%20and%20row%20series).

Range series cannot be stacked. When a point is added, it grows from the middle of its range to both ends.

## Data, names and updates

- A new value is animated, see
  [automatic updates]({{ website_url }}/docs/{{ platform }}/{{ version }}/Overview.Automatic%20updates).
- `name` is shown in tooltips and legends. When it is missing, the tooltip shows the values without a series name.
- `zIndex` sets which series draws on top, and `isVisible` shows or hides the series.
