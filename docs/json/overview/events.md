<!--
To get help on editing this file, see {{ source_url }}docs/readme.md
Samples are pulled from the repository with render_sample, the code shown always matches the samples.
-->

# Events

A chart calls your functions when the user presses or hovers the data, and while it updates. The JSON has the name of the
function after an `@`, and the function goes in the third argument of `load`. A function receives the points of the chart,
which give access to the data, and to the drawn shape of each point.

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

## Chart events

| Event | When | Receives |
|---|---|---|
| `dataPointerDown` | the pointer went down on points of the chart, found with its `findingStrategy` | `points` |
| `hoveredPointsChanged` | the hovered points changed, these are the points the tooltip shows | `{ chart, newPoints, oldPoints }` |
| `visualElementsPointerDown` | the pointer went down on visual elements of the chart | `{ chart, pointerLocation, visualElements, closestToPointerVisualElement }` |
| `updateStarted` | the chart measured its elements and is about to draw them | `{ chart }` |
| `pointerPressed`, `pointerMove`, `pointerReleased` | the pointer went down, moved or went up on the chart | `{ chart, pointerPosition }` |

The hovered points do not depend on the tooltip being visible: `hoveredPointsChanged` also runs when `tooltipPosition` is
`hidden`. A series with `isHoverable` set to `false` is left out of the hovered points.

## The point

| | |
|---|---|
| `point.value` | the value, a number; a `Date` in a date axis |
| `point.index` | its position in the values of the series |
| `point.model` | the item of the values: a number, or your object |
| `point.series` | the series, `point.series.name` |
| `point.visual` | the drawn shape, `point.visual.fill = '#ff0000'` |
| `point.label` | the data label, `null` when the series does not show them |

`visual` and `label` are the real ones: a change is drawn, and `null` in a paint restores the one of the series.

## Pointer events

`pointerPressed`, `pointerMove` and `pointerReleased` run whether or not there is a point under the pointer.
`pointerPosition` is the place in the canvas, `{ x, y }` in pixels.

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

## Hovered and pressed points

This sample sets the `findingStrategy` of the chart to `exactMatch`, so a column is hovered only while the pointer is
inside the drawn column. When the hovered points change, it sets a black `stroke` on the columns in the new points
and clears it on the old ones. On a press, it asks the chart for the points at the pointer position with
`getPointsAt` and toggles a yellow `fill` on them; setting `fill` back to `null` restores the paint of the series.

{{ render_sample "events/tutorial" }}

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

## Scale pixels to data

`scalePixelsToData` converts a position in pixels to the values of the axes, and `scaleDataToPixels` does the
opposite. This sample adds a point where the user clicks: it converts the pointer position to data and adds a
point with those coordinates to the values of the series.

{{ render_sample "events/addPointOnClick" }}

Both methods use the first X and Y axes. With more than one axis, pass the indexes of the axes to use:

```js
const data = chart.scalePixelsToData(pointerPosition, 1, 0); // the second X axis, and the first Y axis
const pixels = chart.scaleDataToPixels({ x: 5, y: 5 });
```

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
