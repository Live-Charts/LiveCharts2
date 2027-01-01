<!--
To get help on editing this file, see {{ source_url }}docs/readme.md
Samples are pulled from the repository with render_sample, the code shown always matches the samples.
-->

# Custom drawing

You can add your own shapes to a chart. There are two ways: visual elements add shapes, labels or layouts to the chart, and
the chart places and animates them for you; visual states change how a single point is drawn, for example its fill{{ if javascript }}, while
the page runs{{ else }}, when the
pointer is over it{{ end }}.

## Visual elements

The `visualElements` of a chart is a list of visuals. A `visual` has the place, `x` and `y`, and the `element` it draws. This
sample adds ten visuals to a chart, they are explained in the next sections.

{{ render_sample "general/visualElements" }}

## Place a visual

`x` and `y` are pixels from the top left corner of the chart. With `"locationUnit": "chartValues"` they are values of the
axes, and the visual follows the chart when it changes its size or its zoom:

::: live
```json
{
  "series": [{ "type": "line", "values": [2, 5, 4, 6, 3] }],
  "visualElements": [
    {
      "type": "visual",
      "x": 3,
      "y": 6,
      "locationUnit": "chartValues",
      "element": {
        "type": "circleGeometry",
        "width": 50,
        "height": 50,
        "translateTransform": [-25, -25],
        "stroke": "#ff0000",
        "strokeThickness": 3
      }
    }
  ]
}
```
:::

The width of the border is the `strokeThickness` of the shape. The place is the top left corner of the element,
`translateTransform` moves it; here it is half of the size, so the circle is centered.

With an `id`, the visual changes later, and it animates to the new value. `easing` and `animationSpeed` of the visual set its
own animation, and `isVisible` shows or hides it:

{{~ if javascript ~}}
```js
const mark = chart.get('mark');
mark.x = 1;
mark.element.width = 100;
```
{{~ else if python ~}}
```python
mark = chart.get("mark")
mark.x = 1
mark.element.width = 100
```
{{~ end ~}}

## Labels

A `label` draws a text at `x` and `y`, in pixels. When it has no `paint`, the theme picks it. It is the same object the `title`
of a chart uses.

::: live
```json
{
  "title": { "type": "label", "text": "Sales", "textSize": 22, "padding": 10 },
  "series": [{ "type": "column", "values": [2, 5, 4] }],
  "visualElements": [{ "type": "label", "text": "Hello", "textSize": 20, "x": 100, "y": 70, "paint": "#ff0000" }]
}
```
:::

## Geometries and SVG paths

An element can be one of these shapes, all of them have `width`, `height`, `fill` and `stroke`:
`circleGeometry`, `crossGeometry`, `diamondGeometry`, `heartGeometry`, `ovalGeometry`, `rectangleGeometry`,
`roundedRectangleGeometry` and `starGeometry`; a text, `labelGeometry`, that needs a `paint`; or any other shape with an SVG
path, in the `svgPath` of a `variableSVGPathGeometry`:

::: live
```json
{
  "series": [{ "type": "column", "values": [2, 5, 4] }],
  "visualElements": [
    {
      "type": "visual", "x": 90, "y": 40,
      "element": { "type": "starGeometry", "width": 40, "height": 40, "fill": "#ffc107" }
    },
    {
      "type": "visual", "x": 150, "y": 40,
      "element": {
        "type": "variableSVGPathGeometry",
        "width": 40,
        "height": 40,
        "fill": "#4caf50",
        "svgPath": "M9 16.2 4.8 12l-1.4 1.4L9 19 21 7l-1.4-1.4z"
      }
    }
  ]
}
```
:::

## Layouts

A layout is an element that places other elements; the tooltips and the legends are built with them:

- `absoluteLayout` places its `children` at their own `x` and `y`, relative to the layout.
- `stackLayout` places its `children` one after the other, `orientation` is `vertical` or `horizontal`.
- `tableLayout` places its `cells` in rows and columns, each cell has the `row`, the `column` and the `content`.
- `container` draws a box, its `geometry`, behind its `content` and takes the size of the content.

A text is centered on its place, inside a layout set its `horizontalAlign` and `verticalAlign` to `start`:

::: live
```json
{
  "series": [{ "type": "column", "values": [2, 5, 4] }],
  "visualElements": [
    {
      "type": "visual",
      "x": 1,
      "y": 5,
      "locationUnit": "chartValues",
      "element": {
        "type": "container",
        "geometry": { "fill": "#333333" },
        "content": {
          "type": "stackLayout",
          "orientation": "horizontal",
          "padding": 6,
          "children": [
            { "type": "starGeometry", "width": 20, "height": 20, "fill": "#ffc107" },
            {
              "type": "labelGeometry",
              "text": "The best",
              "paint": "#ffffff",
              "padding": [6, 2, 0, 0],
              "horizontalAlign": "start",
              "verticalAlign": "start"
            }
          ]
        }
      }
    }
  ]
}
```
:::

## Pointer events

The `pointerDown` of a visual runs when the pointer goes down over it, inside the rectangle of its element:

{{~ if javascript ~}}
```js
await JsonChart.load(canvas, {
  series: [{ type: 'column', values: [2, 5, 4] }],
  visualElements: [{
    type: 'visual', x: 100, y: 50, pointerDown: '@onPressed',
    element: { type: 'rectangleGeometry', width: 40, height: 40, fill: '#ff0000' }
  }]
}, {
  onPressed: ({ pointerLocation, visualElement }) => {
    visualElement.element.fill = '#00ff00';
  }
});
```
{{~ else if python ~}}
```python
def on_pressed(e):
    e.visualElement.element.fill = "#00ff00"

JsonChart(
    {
        "series": [{"type": "column", "values": [2, 5, 4]}],
        "visualElements": [{
            "type": "visual", "id": "square", "x": 100, "y": 50, "pointerDown": "@on_pressed",
            "element": {"type": "rectangleGeometry", "width": 40, "height": 40, "fill": "#ff0000"}
        }]
    },
    functions={"on_pressed": on_pressed},
)
```
{{~ end ~}}

{{ if python }}The visual needs an `id`, Python finds it by its name. {{ end }}The chart also has `visualElementsPointerDown`, with every visual under the pointer, see the
[events article]({{ website_url }}/docs/{{ platform }}/{{ version }}/Overview.Events).

## Drawing order

By default a visual is drawn on top of the series. To draw it behind the series, for example as a background, set its
`zIndex` to a negative value:

::: live
```json
{
  "series": [{ "type": "column", "values": [2, 5, 4] }],
  "visualElements": [
    {
      "type": "visual", "x": 120, "y": 20, "zIndex": -1,
      "element": { "type": "circleGeometry", "width": 180, "height": 180, "fill": "#ffecb3" }
    }
  ]
}
```
:::

Visuals on the same side of the series are drawn in `zIndex` order, so a visual with a higher `zIndex` covers one with a
lower value.

{{~ if javascript ~}}
## Per point states

A visual state is a named set of property values for the shape of a point, or for its label. The `visualStates` of the series
define them; then `point.visual.setState('Danger')` applies one to a point and `clearState` removes it, which restores the
values the shape had before. In this sample the columns and their labels turn red when the value is greater than `5`.

{{ render_sample "general/conditionalDraw" }}
{{~ else if python ~}}
## Per point states

A visual state is a named set of property values for the shape of a point, or for its label. The `visualStates` of the series
define them.
{{~ end ~}}

The library applies the `Hover` state when the pointer enters a point and clears it when the pointer leaves. The theme
defines it for every series; a `Hover` state you define replaces the one of the theme{{ if javascript }}, as the sample does to draw a shadow{{ end }}:

::: live
```json
{
  "series": [
    {
      "type": "column",
      "values": [2, 5, 4],
      "visualStates": { "Hover": { "set": { "fill": "#ff9800" } } }
    }
  ]
}
```
:::

{{~ if javascript ~}}
To change a point only once, when it is measured, see
[customize each point]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Line%20and%20step%20line%20series#customize-each-point).
{{~ end ~}}

## {{ if javascript }}Draw on the canvas{{ else }}Change a visual on click{{ end }}

This sample places a circle at the data coordinate `(5, 5)`, and animates its size when the chart is clicked.

{{ render_sample "general/drawOnCanvas" }}

{{~ if javascript ~}}
The chart draws the canvas again in each frame, so anything that you draw in it yourself is erased. To draw with your own
code, put another canvas over the one of the chart, and use `scaleDataToPixels` in the
[updateStarted event]({{ website_url }}/docs/{{ platform }}/{{ version }}/Overview.Events#update-events) to know where each
value is.
{{~ end ~}}
