<!--
To get help on editing this file, see {{ source_url }}docs/readme.md
Samples are pulled from the repository with render_sample, the code shown always matches the samples.
-->

# Events

{{~ if javascript ~}}
A chart calls your functions when the user presses or hovers the data, and while it updates. The JSON has the name of the
function after an `@`, and the function goes in the third argument of `load`. A function receives the points of the chart,
which give access to the data, and to the drawn shape of each point.
{{~ else if python ~}}
A chart calls your functions of Python when the user presses or hovers the data. The dictionary has the name of the function
after an `@`, and the function goes in `functions`. A function receives the points of the chart, which give access to the
data.
{{~ end ~}}

{{~ if javascript ~}}
```js
await JsonChart.load(canvas, {
  series: [{ type: 'column', values: [2, 5, 4] }],
  dataPointerDown: '@onPressed'
}, {
  onPressed: points => {
    for (const point of points) console.log(`pressed ${point.value}`);
  }
});
```
{{~ else if python ~}}
```python
import ipywidgets
from livechartscore import JsonChart

details = ipywidgets.Label()

def on_pressed(points):
    details.value = ", ".join(f"pressed {point.value}" for point in points)

chart = JsonChart(
    {"dataPointerDown": "@on_pressed", "series": [{"type": "column", "values": [2, 5, 4]}]},
    functions={"on_pressed": on_pressed},
)
display(chart, details)
```
{{~ end ~}}

{{~ if python ~}}

A `print` inside of the function goes to the log of the notebook, not under the cell: use a widget, as above, to show a text.
{{~ end ~}}

## Chart events

| Event | When | Receives |
|---|---|---|
| `dataPointerDown` | the pointer went down on points of the chart, found with its `findingStrategy` | `points` |
| `hoveredPointsChanged` | the hovered points changed, these are the points the tooltip shows | `{ chart, newPoints, oldPoints }` |
| `visualElementsPointerDown` | the pointer went down on visual elements of the chart | `{ chart, pointerLocation, visualElements, closestToPointerVisualElement }` |
| `updateStarted` | the chart measured its elements and is about to draw them | `{ chart }` |
| `pointerPressed`, `pointerMove`, `pointerReleased` | the pointer went down, moved or went up on the chart | `{ chart, pointerPosition }` |

{{~ if python ~}}
What a function receives has those names: `e.chart`, `e.newPoints`, `e.pointerPosition`.

{{~ end ~}}
The hovered points do not depend on the tooltip being visible: `hoveredPointsChanged` also runs when `tooltipPosition` is
`hidden`. A series with `isHoverable` set to `false` is left out of the hovered points.

## The point

| | |
|---|---|
| `point.value` | the value, a number; a {{ if javascript }}`Date`{{ else }}`datetime`{{ end }} in a date axis |
| `point.index` | its position in the values of the series |
| `point.model` | the item of the values: a number, or your object |
| `point.series` | the series, `point.series.name` |
{{~ if javascript ~}}
| `point.visual` | the drawn shape, `point.visual.fill = '#ff0000'` |
| `point.label` | the data label, `null` when the series does not show them |

`visual` and `label` are the real ones: a change is drawn, and `null` in a paint restores the one of the series.
{{~ else ~}}

To know the series of a point, give the series an `id` or a `name`, and read it from `point.series`. The shapes are in the page, so
a function of Python does not have them: change the series, or the values.
{{~ end ~}}

## Pointer events

`pointerPressed`, `pointerMove` and `pointerReleased` run whether or not there is a point under the pointer.
`pointerPosition` is the place in the {{ if javascript }}canvas, `{ x, y }`{{ else }}chart, its `x` and its `y`{{ end }} in pixels.

{{~ if javascript ~}}
```js
await JsonChart.load(canvas, {
  series: [{ type: 'column', values: [2, 5, 4] }],
  pointerMove: '@onMove'
}, {
  onMove: ({ chart, pointerPosition }) => {
    const { x, y } = chart.scalePixelsToData(pointerPosition);
    console.log(`the pointer is at ${x}, ${y}`);
  }
});
```
{{~ else if python ~}}
```python
def on_move(e):
    place = e.chart.scalePixelsToData(e.pointerPosition)
    details.value = f"the pointer is at {place.x:.1f}, {place.y:.1f}"

chart = JsonChart(
    {"pointerMove": "@on_move", "series": [{"type": "column", "values": [2, 5, 4]}]},
    functions={"on_move": on_move},
)
display(chart, details)
```
{{~ end ~}}

{{~ if javascript ~}}
## Hovered and pressed points

This sample sets the `findingStrategy` of the chart to `exactMatch`, so a column is hovered only while the pointer is
inside the drawn column. When the hovered points change, it sets a black `stroke` on the columns in the new points
and clears it on the old ones. On a press, it asks the chart for the points at the pointer position with
`getPointsAt` and toggles a yellow `fill` on them; setting `fill` back to `null` restores the paint of the series.

{{ render_sample "events/tutorial" }}
{{~ else if python ~}}
## Hovered points

`hoveredPointsChanged` has the points that are now under the pointer, `newPoints`, and the ones that were before, `oldPoints`. With
`findingStrategy` set to `exactMatch`, a column is hovered only while the pointer is inside the drawn column:

```python
def on_hover(e):
    details.value = ", ".join(f"{point.series.name}: {point.value}" for point in e.newPoints)

chart = JsonChart(
    {
        "hoveredPointsChanged": "@on_hover",
        "findingStrategy": "exactMatch",
        "series": [
            {"type": "column", "name": "Mary", "values": [1, 5, 4, 3]},
            {"type": "column", "name": "Ana", "values": [3, 2, 6, 2]}
        ]
    },
    functions={"on_hover": on_hover},
)
display(chart, details)
```

The strategies are described in the [tooltips article]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Tooltips%20and%20crosshairs#finding-strategy).
{{~ end ~}}

{{~ if javascript ~}}
## Find the points under the pointer

`getPointsAt` returns the points at a position in pixels:

```js
const points = chart.getPointsAt(pointerPosition);
```

The second argument is the finding strategy, it does not read the one of the chart. The default, `automatic`, uses the
strategy the series prefer: for the columns of the previous sample, a column of each series in the category. To find only
the column under the pointer:

```js
const points = chart.getPointsAt(pointerPosition, 'exactMatch');
```

`dataPointerDown` already uses the `findingStrategy` of the chart. The strategies are described in the
[tooltips article]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Tooltips%20and%20crosshairs#finding-strategy).
{{~ end ~}}

## Scale pixels to data

`scalePixelsToData` converts a position in pixels to the values of the axes{{ if javascript }}, and `scaleDataToPixels` does the
opposite{{ end }}. This sample adds a point where the user clicks: it converts the pointer position to data and adds a
point with those coordinates to the values of the series.

{{ render_sample "events/addPointOnClick" }}

{{~ if javascript ~}}
Both methods use the first X and Y axes. With more than one axis, pass the indexes of the axes to use:

```js
const data = chart.scalePixelsToData(pointerPosition, 1, 0); // the second X axis, and the first Y axis
const pixels = chart.scaleDataToPixels({ x: 5, y: 5 });
```
{{~ else if python ~}}
`scalePixelsToData` uses the first X and Y axes.
{{~ end ~}}

{{~ if javascript ~}}
## Series events

A series has two events, both receive a point:

- `pointMeasured`: the series calculated the position and size of a point, on every update.
- `pointCreated`: the series created the shape of a point, the first time the point is drawn.

They are the place to change how a point looks from its data:

```js
await JsonChart.load(canvas, {
  series: [{
    type: 'column',
    values: [{ name: 'Apple', sales: 4 }, { name: 'Orange', sales: 6 }, { name: 'Potato', sales: 8 }],
    mapping: { y: 'model.sales' },
    pointMeasured: '@paint'
  }]
}, {
  paint: point => {
    point.visual.fill = point.model.sales > 5 ? '#4caf50' : null;
  }
});
```

The [line series article]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Line%20and%20step%20line%20series#customize-each-point)
uses `pointMeasured` to rotate each point to a value of its data.

To know the series of a pressed or hovered point, give the series an `id` or a `name`, and read it from `point.series` in the
events of the chart.
{{~ end ~}}

{{~ if javascript ~}}
## Update events

`updateStarted` runs in each update of the chart, once the axes and the series are measured, so the scale of the axes is
known. For example, to place an element of the page over a point:

```js
await JsonChart.load(canvas, {
  series: [{ type: 'line', values: [2, 5, 4] }],
  updateStarted: '@place'
}, {
  place: ({ chart }) => {
    const { x, y } = chart.scaleDataToPixels({ x: 1, y: 5 });
    badge.style.transform = `translate(${x}px, ${y}px)`;
  }
});
```
{{~ else if python ~}}
## In Streamlit

The functions are the same. They run before the script runs again, as the callbacks of Streamlit, so keep what the script needs in
`st.session_state`:

```python
import streamlit as st
from livechartscore.streamlit import json_chart

def on_month(points):
    st.session_state.month = points[0].index

json_chart(
    {"dataPointerDown": "@on_month", "series": [{"type": "column", "values": [2, 5, 4]}]},
    {"on_month": on_month},
    key="sales",
)

st.write("Month:", st.session_state.get("month"))
```

The script runs again after each event, so use the ones of a click, and not `pointerMove`. There is no `e.chart.get` here: change your
data, and the chart moves to it.
{{~ end ~}}

