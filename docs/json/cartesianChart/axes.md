<!--
To get help on editing this file, see {{ source_url }}docs/readme.md
Samples are pulled from the repository with render_sample, the code shown always matches the samples.
-->

# Axes

A cartesian chart has two lists of axes, `xAxes` and `yAxes`. When a list is missing, or is empty, the chart uses one default
axis for it. An axis sets the range of the data that is visible, and draws the name, the labels, the separators and the
ticks:

![image]({{ assets_url }}docs/_assets/1.7.diagram.png)

:::info
Every property is listed in the API explorer:
[Axis]({{ website_url }}/api/{{ version }}/LiveChartsCore.SkiaSharpView.Axis). A property in the JSON has the name it has in
C#, starting with a lower case letter.
:::

## Style

Every part of the axis has its own paint:

- `namePaint` draws the `name`, with `nameTextSize` (`20` by default) and `namePadding`.
- `labelsPaint` draws the labels, with `textSize` (`16` by default).
- `separatorsPaint` draws a line across the chart at each label, and `subseparatorsPaint` draws
  `subseparatorsCount` (`3` by default) thinner lines between them.
- `ticksPaint` draws a short tick next to each label, and `subticksPaint` the ticks between them. When
  `drawTicksPath` is `true`, `ticksPaint` also draws the axis line.
- `zeroPaint` draws a line at the value `0`.

A paint that is `null` is not drawn. The theme sets `namePaint` and `labelsPaint` on every axis, and `separatorsPaint` only on
the Y axes, so a default chart has horizontal separators and no vertical ones. `"showSeparatorLines": false` hides the
separators and subseparators without removing their paints.

{{ render_sample "axes/style" }}

A smaller example, with a dashed line in the Y separators:

::: live
![Axes with their own paints]({{ assets_url }}docs/_assets/axes-paints.png)

```json
{
  "series": [{ "type": "column", "values": [2, 5, 4] }],
  "xAxes": [
    {
      "name": "X Axis",
      "namePaint": "#000000",
      "labelsPaint": "#0000ff",
      "textSize": 10,
      "separatorsPaint": { "type": "solid", "color": "#778899", "strokeThickness": 2 }
    }
  ],
  "yAxes": [
    {
      "name": "Y Axis",
      "namePaint": "#ff0000",
      "labelsPaint": "#008000",
      "textSize": 20,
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

## Position

`position` places the axis at the `start` or at the `end` of the chart. `start`, the default, is the bottom for an
X axis and the left for a Y axis; `end` is the top for an X axis and the right for a Y axis.

::: live
![A Y axis at the right of the chart]({{ assets_url }}docs/_assets/1.7.position.png)

```json
{
  "series": [{ "type": "column", "values": [2, 3, 8] }],
  "yAxes": [{ "position": "end" }]
}
```
:::

## Labels and labelers

There are two ways to set the text of the labels:

- `labels` is a list of texts. The label at a value is the item at that index, so it fits series where each point
  is a category: the first point is at `0`, the second at `1` and so on. Values outside the list get an empty label.
  While `labels` is set, the axis steps by whole names, as few as the names need: every name that fits is drawn, and
  when they do not fit, every 2nd, 3rd or 5th one.
- `labeler` is the text of each value, with the `{value}` in braces{{ if javascript }}, or a function that returns it{{ end }}.

When `labels` is set, `labeler` is ignored. This sample names the categories of the X axis with `labels`, formats the
Y axis as currency with a `labeler`, and changes the font of the Y labels in its `labelsPaint`.

{{ render_sample "axes/labelsFormat" }}

After the `:` there is a [format of .NET](https://learn.microsoft.com/en-us/dotnet/standard/base-types/standard-numeric-format-strings):

| `labeler` | The label of 1234.5 |
|---|---|
| `"{value:N2}"` | 1,234.50 |
| `"${value:N0}"` | $1,235 |
| `"{value:#,##0.0} kg"` | 1,234.5 kg |

The commas and the points are the ones of the `culture` of the chart, by default the one of the browser. `C2` is an error, it
does not say which currency: write the symbol, as above.

{{~ if javascript ~}}
When a text is not enough, use a function:

```js
await JsonChart.load(canvas, {
  series: [{ type: 'column', values: [1500000, 2300000] }],
  yAxes: [{ labeler: '@millions' }]
}, {
  millions: value => `${value / 1000000} M`
});
```
{{~ else if python ~}}
When a format is not enough, change the values, or write the texts of a category axis yourself:

```python
sales = [1500000, 2300000]

JsonChart({
    "series": [{"type": "column", "values": [value / 1000000 for value in sales]}],
    "yAxes": [{"labeler": "{value:N1} M"}]
})
```
{{~ end ~}}

## Non-Latin labels

When the font of a paint has no glyph for a character, the browser finds a font that has it, so labels in Chinese, Arabic or
other scripts are drawn without extra setup. To pick the font yourself, set the `fontFamily` of the paint.

{{ render_sample "axes/labelsFormat2" }}

## Labels rotation

`labelsRotation` rotates the labels, in degrees. This chart rotates the Y labels 45 degrees:

::: live
![Y labels rotated 45 degrees]({{ assets_url }}docs/_assets/1.7.rotation.png)

```json
{
  "series": [{ "type": "column", "values": [200, 558, 458, 249] }],
  "yAxes": [{ "labelsRotation": 45, "labeler": "{value:N0} units" }]
}
```
:::

## Labels density

The axis calculates how many labels fit, based on the data, the size of the chart and the size of the labels.
`labelsDensity` changes the space it leaves between them: `0` is the most dense, larger values separate the labels
more, and values below `0` let them overlap. The default is `0.85`. It is not used while the labels are rotated
between 20 and 70 degrees.

![image]({{ assets_url }}docs/_assets/labelsdensity.gif)

## Step

The step is the distance between two labels, in data units. The axis calculates it and rounds it to 1, 2 or 5 times a
power of ten. Two properties control it:

- `minStep` is the smallest step allowed, `0` by default. Set it to `1` to never show decimal labels.
- `forceStepToMin` uses `minStep` as the step, always. Be careful with a small step on a large range: the axis draws
  every separator.

Columns, rows, boxes and candles stand one per `unitWidth`, and so do heat cells a whole unit apart; nothing is
between two of them. The axis they stand on never steps by less than one unit, so it does not label `0.5` between two
bars.

::: live
```json
{
  "series": [{ "type": "line", "values": [1, 2, 1, 3, 2] }],
  "yAxes": [{ "minStep": 1, "forceStepToMin": true }]
}
```
:::

## Custom separators

`customSeparators` sets the exact values where the separators and labels go, instead of placing them every step. This
sample places them at 0, 10, 25, 50 and 100, and sets the limits of the axis to 0 and 100.

{{ render_sample "axes/customSeparatorsInterval" }}

## Limits

`minLimit` and `maxLimit` set the visible range of the axis, points outside it are not visible. When they are missing, or
`null`, the axis takes the limit from the data. For example, to show only the first points of a series:

::: live
```json
{
  "series": [{ "type": "line", "values": [4, 6, 5, 3, 7, 2, 8, 4, 9, 6, 5, 7, 3, 8, 6] }],
  "xAxes": [{ "minLimit": 0, "maxLimit": 5 }],
  "yAxes": [{ "minLimit": 0 }]
}
```
:::

They can change later, with the `id` of the axis:

{{~ if javascript ~}}
```js
const x = chart.get('x');
x.minLimit = 5;
x.maxLimit = 10;
```
{{~ else if python ~}}
```python
x = chart.get("x")
x.minLimit = 5
x.maxLimit = 10
```
{{~ end ~}}

Zooming and panning change both properties, see
[zooming and panning]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Zooming%20and%20panning),
which also shows how to {{ if javascript }}read them and how to {{ end }}clear the zoom.

## Inverted axes

An X axis grows to the right and a Y axis grows up. Set `isInverted` to `true` to reverse the direction of an axis.

::: live
```json
{
  "series": [{ "type": "column", "values": [2, 5, 4, 7] }],
  "yAxes": [{ "isInverted": true }]
}
```
:::

## Hidden axes

When `isVisible` is `false` the axis is not drawn and takes no space in the chart. The series keep using it to scale.

## Unit width

`unitWidth` is the width of one data point in data units, `1` by default. Bar series (columns and rows) and financial
series use it to size each point. Change it when the distance between two points is not `1`:

::: live
```json
{
  "series": [{ "type": "column", "values": [[0, 2], [10, 5], [20, 4], [30, 7]] }],
  "xAxes": [{ "unitWidth": 10 }]
}
```
:::

With dates, the `interval` of the axis sets it, see
[time and logarithmic scales]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Time%20and%20logarithmic%20scales).

## Multiple axes

Add more than one axis to `xAxes` or `yAxes`, and choose the axis of each series with `scalesXAt` and `scalesYAt`,
the index of the axis in the list (`0` by default). Axes on the same side are placed side by side; the first
one in the list is the farthest from the series. In this sample the two "tens" series scale at the first Y axis,
and the other two at their own axes on the right, which hide their separators with `showSeparatorLines`.

{{ render_sample "axes/multiple" }}

## Shared axes

Shared axes keep two or more charts aligned: the range of each axis includes the data of the others, and zooming,
panning and crosshairs in one chart are applied to the others. Give an `id` to one axis of each chart and share them with
`SharedAxes.set`. The labels can have different widths in each chart, so set the same left `drawMargin` in both to align them.

{{~ if javascript ~}}
```js
import { JsonChart, SharedAxes } from 'livechartscore.js';

SharedAxes.set(first.get('x1'), second.get('x2'));
```
{{~ else if python ~}}
```python
from livechartscore import JsonChart, SharedAxes

SharedAxes.set(first.get("x"), second.get("x"))
```

It works in notebooks. In Streamlit each chart is in a page of its own, so they can not share an axis.
{{~ end ~}}

{{ render_sample "axes/shared" }}

## Match the axes scale

By default each axis fits its own range, so one unit on the X axis and one unit on the Y axis can take a different
number of pixels. Set `matchAxesScreenDataRatio` to `true` on the chart and both take the same number of pixels per
unit, at any size, zoom or pan. This sample also forces the same step on both axes, so the separators draw squares.
It only works with one X axis and one Y axis.

{{ render_sample "axes/matchScale" }}

## Related features

- Zooming and panning, and how to clear them, are covered in
  [zooming and panning]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Zooming%20and%20panning).
- Date time, time span and logarithmic axes are covered in
  [time and logarithmic scales]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Time%20and%20logarithmic%20scales).
- Crosshairs are set on the axes, see
  [tooltips and crosshairs]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Tooltips%20and%20crosshairs).
