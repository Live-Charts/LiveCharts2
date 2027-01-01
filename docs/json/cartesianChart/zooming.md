<!--
To get help on editing this file, see {{ source_url }}docs/readme.md
Samples are pulled from the repository with render_sample, the code shown always matches the samples.
-->

# Zooming and panning

Zooming and panning change the visible range of the axes: the user zooms with the mouse wheel or a pinch, and pans
by dragging the chart. Both features only move the `minLimit` and `maxLimit` of the axes, so the same range can also
be set from code, to show the data page by page or to drive the chart from a scroll bar. For axis limits in general,
see the [axes article]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Axes).

## Enable zooming

Zooming and panning are disabled by default. Set the `zoomMode` property of the chart to enable them. With `x`, the
user zooms and pans only the X axis, and the Y axis fits the points that are visible in the current X range.

{{ render_sample "lines/zoom" }}

## Zoom modes

`zoomMode` has one or more of these names, joined with a `|`:

- `none`: zooming and panning are disabled, the default.
- `panX` and `panY`: the user can pan the X or the Y axis.
- `zoomX` and `zoomY`: the user can zoom the X or the Y axis, with the wheel, a pinch or a
  [section](#zoom-by-section).
- `x`: zoom and pan on the X axis, the same as `panX|zoomX`.
- `y`: zoom and pan on the Y axis, the same as `panY|zoomY`.
- `both`: zoom and pan on both axes, the same as `x|y`.
- `noFit`: lets the user move past the data, see [fit to data](#fit-to-data).
- `noZoomBySection`: disables the [zoom by section](#zoom-by-section).
- `invertPanningPointerTrigger`: swaps the triggers of panning and zoom by section, see
  [mouse and touch](#mouse-and-touch).

The last three only change the behaviour of the zoom and pan names they are joined with. Panning closes the tooltip while
the pointer drags, so a zoom-only mode, such as `zoomX`, keeps tooltips working when the user drags a finger over the chart.

::: live
![zoom on both axes]({{ assets_url }}docs/_assets/zoom-both.gif)

```json
{
  "zoomMode": "both|noFit",
  "series": [{ "type": "scatter", "values": [[1, 5], [3, 8], [4, 2], [6, 7], [8, 4], [9, 9], [11, 3], [12, 6]] }]
}
```
:::

With `y` the user moves only the Y axis, and the X axis fits the points visible in the current Y range. With `both`
the user moves both axes; it is easy to get lost in the data, so consider a button that
[clears the zoom](#clearing-the-zoom).

## Mouse and touch

| Action          | Mouse                           | Touch                                                    |
| --------------- | ------------------------------- | -------------------------------------------------------- |
| Zoom            | Mouse wheel                     | Pinch                                                    |
| Pan             | Press the left button and drag  | Press and drag                                           |
| Zoom by section | Press the right button and drag | Double tap, keep the finger down on the second tap, drag |

The wheel zooms around the pointer: the value under the pointer stays in place.

With `invertPanningPointerTrigger` the triggers swap: the right button (or a double tap) pans,
and the left button (or a single tap) starts a zoom by section.

## Scrolling the page

A chart uses the wheel and the fingers only when it needs them, so a page with charts scrolls as usual:

| Action                         | Zoom and pan off   | Only the pan on    | Zoom on            |
| ------------------------------ | ------------------ | ------------------ | ------------------ |
| Mouse wheel                    | Scrolls the page   | Scrolls the page   | Zooms the chart    |
| A finger that goes up or down  | Scrolls the page   | Used by the chart  | Used by the chart  |
| A finger that goes sideways    | Moves the tooltip  | Used by the chart  | Used by the chart  |

When the zoom or the pan is on, a finger that starts on the chart does not scroll the page, so leave some space around a
chart that fills the screen of a phone.
{{~ if javascript ~}}

To change what the fingers do in a chart without zoom and pan, set
[touch-action](https://developer.mozilla.org/docs/Web/CSS/touch-action) in the `style` of the canvas before the chart is
loaded.
{{~ end ~}}

## Zoom by section

The user can draw a rectangle over the chart and zoom to it. The feature is enabled with zooming, add
`noZoomBySection` to disable it. The section must start inside the plot area, and a drag shorter than 15 pixels
is ignored. When only one axis zooms, the rectangle covers the full height (or width) of the plot area, and only that
axis changes.

![zoom by section]({{ assets_url }}docs/samples/lines/zoom/selection-zoom.gif)

## Zooming speed

`zoomingSpeed` sets how much each step of the mouse wheel zooms, from `0` (slowest) to `1` (fastest). It is not the
speed of the animations. Each step in makes the visible range `1 - zoomingSpeed` times its length, each step out
divides the length by the same amount. The default is `0.2`, so each step in shows 80% of the previous range. Values
under `0.1` work as `0.1` and values over `0.95` work as `0.95`. The pinch gesture does not use this property.

## Fit to data

By default the chart keeps the data in view:

- Zooming out stops at the bounds of the data.
- Panning can go past the first or last point by the axis `bouncingDistance`, a fraction of the plot area width (X
  axes) or height (Y axes). The default is `0.25`, a quarter of the plot area. When the pointer is released, the axis
  goes back to the data. Set `bouncingDistance` to `0` to stop panning at the data.

Add `noFit` to let the user zoom and pan freely, past the data:

![zoom on both axes with NoFit]({{ assets_url }}docs/samples/lines/zoom/zoom-both-nofit.gif)

## Minimum zoom

The axis `minZoomDelta` property limits how deep the user can zoom: it is the smallest visible range the zoom can
reach, in data units (`maxLimit - minLimit`). Zooming in stops there, with the wheel, a pinch or a section. When it is
missing, the chart uses three times the smallest distance between two consecutive points of the data.

::: live
```json
{
  "zoomMode": "x",
  "series": [{ "type": "line", "values": [4, 6, 5, 3, 7, 2, 8, 4, 9, 6, 5, 7, 3, 8, 6] }],
  "xAxes": [{ "minZoomDelta": 5 }]
}
```
:::

## Clearing the zoom

Set `minLimit` and `maxLimit` back to `null` to clear the zoom and fit the data to the chart again. The axes need an `id` in
the JSON:

{{~ if javascript ~}}
```js
for (const id of ['x', 'y']) {
  const axis = chart.get(id);
  axis.minLimit = null;
  axis.maxLimit = null;
}
```
{{~ else if python ~}}
```python
for id in ("x", "y"):
    axis = chart.get(id)
    axis.minLimit = None
    axis.maxLimit = None
```
{{~ end ~}}

{{~ if javascript ~}}
## Reading the visible range

While the user zooms or pans, the chart sets the `minLimit` and `maxLimit` of the axes. `updateStarted` runs in each update,
so it knows when the range changes, by the user or by code. The limits are `null` while the axis shows all the data:

```js
await JsonChart.load(canvas, {
  zoomMode: 'x',
  updateStarted: '@onUpdate',
  series: [{ type: 'line', values: [4, 6, 5, 3, 7, 2] }],
  xAxes: [{ id: 'x' }]
}, {
  onUpdate: ({ chart }) => {
    const { minLimit, maxLimit } = chart.get('x');
    console.log(`visible range: ${minLimit} - ${maxLimit}`);
  }
});
```
{{~ end ~}}

## Paging

To show the data a page at a time, set `minLimit` and `maxLimit` from code. In this sample, the buttons move the X
axis by pages of eleven columns, and "Clear" shows all the data again. Each column is centered on its index, so
`-0.5` to `10.5` shows the columns `0` to `10` completely. `zoomMode` is `x`, so the user can still zoom and pan from
any page.

{{ render_sample "axes/paging" }}

{{~ if javascript ~}}
## Scrollable chart

A second, smaller chart can work as a scroll bar. In this sample the main chart has `zoomMode` set to `x`. Below it, a second
chart plots the same data with hidden axes and no tooltips, and a section marks the range visible in the main chart. Both
charts set the same left and right `drawMargin`, so their plot areas line up.

The sync goes both ways:

- When the main chart updates (after a zoom or a pan), its `updateStarted` event copies the X axis limits to the
  `xi` and `xj` of the section.
- While the pointer is pressed on the small chart, each move converts the pointer position to data coordinates with
  `scalePixelsToData`, centers the section there keeping its width, and sets the same range as the `minLimit` and
  `maxLimit` of the main chart's X axis.

{{ render_sample "general/scrollable" }}
{{~ else if python ~}}
## Scrollable chart

A second, smaller chart can work as a scroll bar. Below the main chart, a second chart plots the same data with hidden axes and no
tooltips, and a section marks the range visible in the main chart. Both charts set the same left and right `drawMargin`, so
their plot areas line up.

While the pointer is pressed on the small chart, each move converts the pointer position to data coordinates with
`scalePixelsToData`, centers the section there keeping its width, and sets the same range as the `minLimit` and `maxLimit` of
the main chart's X axis.

{{ render_sample "general/scrollable" }}

The limits that the user changes with the zoom stay in the page, Python does not read them. So here the main chart moves only with the
small one.
{{~ end ~}}

{{~ if javascript ~}}
## Zoom and pan from code

Buttons that zoom or pan only set the limits of the axis, the change is animated:

```js
const x = chart.get('x');

function zoom(factor) {
  const middle = (x.minLimit + x.maxLimit) / 2;
  const half = (x.maxLimit - x.minLimit) / 2 * factor;
  x.minLimit = middle - half;
  x.maxLimit = middle + half;
}

zoomIn.onclick = () => zoom(0.8);
zoomOut.onclick = () => zoom(1.25);
```
{{~ end ~}}

