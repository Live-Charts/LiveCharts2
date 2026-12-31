<!--
To get help on editing this file, see {{ source_url }}docs/readme.md
Samples are pulled from the repository with render_sample, the code shown always matches the samples.
-->

# Geo maps

A chart with `"chart": "map"` draws a map from a [GeoJSON](https://en.wikipedia.org/wiki/GeoJSON) file: every feature of the
file is a land (a country, a state, a region) drawn as a vector shape. A world map is built in. A `heatLand` series gives a
value to some of the lands and paints each one with a color taken from a gradient, the result is a
[choropleth map](https://en.wikipedia.org/wiki/Choropleth_map).

:::info
Every property is listed in the API explorer:
[GeoMapChart]({{ website_url }}/api/{{ version }}/LiveChartsCore.GeoMapChart) and
[HeatLandSeries]({{ website_url }}/api/{{ version }}/LiveChartsCore.SkiaSharpView.HeatLandSeries). A property in the
JSON has the name it has in C#, starting with a lower case letter.
:::

## Basic map

Add a `heatLand` series to the `series` of the map and fill its `lands`. The `name` of each item is the short name of a land
in the map, and its `value` sets the color of that land. In the built-in world map the short names are the
[ISO 3166-1 alpha-3](https://en.wikipedia.org/wiki/ISO_3166-1_alpha-3) codes in lowercase, `bra` for Brazil or `usa` for the
United States; the full list is in [word-map-index.json]({{ source_url }}docs/_assets/word-map-index.json).

Write the names in lowercase: the map stores every short name in lowercase and finds lands with a case-sensitive match, so
`BRA` paints nothing.

Lands with no value keep the `fill` of the map. The map is updated when a `value` changes or when `lands` is replaced: this
sample sets random values every half second.

{{ render_sample "maps/world" }}

This sample uses the Mercator projection, see [map projections](#map-projections).

:::info
A map draws the borders of the GeoJSON file it is given. Some borders are disputed (Crimea, Taiwan, Western Sahara, Kashmir and
others) and no single file satisfies every audience. If the borders of the built-in map do not match what you need, use another
file, see [custom maps](#custom-maps).
:::

## Heat map colors

`heatMap` is a list of colors, it needs at least two. The first color is used for the lowest value (the "coldest") and the
last one for the highest (the "hottest"), any value in between gets a color between them. When it is missing, the gradient
goes from light blue to dark blue.

::: live
![A world map with some countries in pink]({{ assets_url }}docs/_assets/geo-heatmap.png)

```json
{
  "chart": "map",
  "series": [
    {
      "type": "heatLand",
      "heatMap": ["#ffb6c1", "#ffc0cb", "#ff1493"],
      "lands": [
        { "name": "bra", "value": 13 },
        { "name": "mex", "value": 10 },
        { "name": "usa", "value": 15 },
        { "name": "deu", "value": 13 },
        { "name": "fra", "value": 8 },
        { "name": "kor", "value": 10 },
        { "name": "zaf", "value": 12 },
        { "name": "are", "value": 13 }
      ]
    }
  ]
}
```
:::

By default the gradient goes from the lowest to the highest value in `lands`. Set `minValue` and `maxValue` to fix that range,
for example to keep the same colors while the data changes; values outside the range take the first or the last color. The
heat legend shows the same range.

`colorStops` sets where each color of the `heatMap` is placed in the gradient, from `0` to `1`, with one item for each color.
It works as in the heat series, see
[color stops]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Heat%20series#color-stops).

## Stroke and fill

`stroke` and `fill` are properties of the map, not of the series. `stroke` draws the border of every land, white by default.
`fill` paints the lands that have no value in any series, light gray by default; the lands with a value keep their heat
color.

::: live
```json
{
  "chart": "map",
  "stroke": { "type": "solid", "color": "#5f9ea0", "strokeThickness": 1 },
  "fill": "#e0f2f1",
  "series": [
    { "type": "heatLand", "lands": [{ "name": "bra", "value": 13 }, { "name": "usa", "value": 15 }] }
  ]
}
```
:::

On the orthographic projection, `fill` also paints the disc of the globe.

## Map projections

`mapProjection` sets how longitudes and latitudes are placed on the screen. The map keeps the aspect ratio of the projection
and is centered in the canvas.

| Value          | Result                                                                                       |
| -------------- | -------------------------------------------------------------------------------------------- |
| `default`      | The default. Longitude and latitude are used as X and Y directly (an equirectangular map).   |
| `mercator`     | The projection of most web maps; it keeps the shapes and stretches the areas near the poles. |
| `orthographic` | A globe: only the hemisphere that faces the viewer is drawn, lands are cut at the horizon.   |

The [basic map](#basic-map) uses `mercator`. The globe faces longitude 0 and latitude 0 until you rotate it, see
[rotate the globe](#rotate-the-globe):

::: live
![A globe that faces Africa and Europe]({{ assets_url }}tests/SnapshotTests/Snapshots/MapsTests_OrthographicDefault.png)

```json
{
  "chart": "map",
  "mapProjection": "orthographic",
  "series": [
    {
      "type": "heatLand",
      "lands": [
        { "name": "bra", "value": 13 },
        { "name": "fra", "value": 8 },
        { "name": "deu", "value": 13 },
        { "name": "egy", "value": 7 },
        { "name": "zaf", "value": 12 }
      ]
    }
  ]
}
```
:::

## Map bounds

`minLatitude`, `maxLatitude`, `minLongitude` and `maxLongitude` crop the map to a region, in degrees. When they are missing the
map uses the default of the projection: `mercator` goes from latitude -65 to 85, which leaves out the empty band around
Antarctica and keeps Greenland, and `default` shows the whole earth. Set `minLatitude` to `-85` to show Antarctica on a
Mercator map.

Set the four bounds to focus on a region. These bounds frame Europe:

::: live
![A map of Europe]({{ assets_url }}tests/SnapshotTests/Snapshots/MapsTests_MercatorEuropeView.png)

```json
{
  "chart": "map",
  "mapProjection": "mercator",
  "minLatitude": 34,
  "maxLatitude": 72,
  "minLongitude": -25,
  "maxLongitude": 45,
  "series": [
    {
      "type": "heatLand",
      "lands": [
        { "name": "fra", "value": 8 },
        { "name": "deu", "value": 13 },
        { "name": "esp", "value": 7 },
        { "name": "ita", "value": 10 }
      ]
    }
  ]
}
```
:::

The orthographic projection ignores the bounds, rotate the globe instead.

## Rotate the globe

On the orthographic projection, `rotateTo(longitude, latitude, durationMs)` turns the globe to a point. The rotation is
animated, in 800 ms by default, and takes the shortest way around the globe. The other projections do not use it.

{{~ if javascript ~}}
```js
map.rotateTo(139.69, 35.69); // Tokyo
```
{{~ else if python ~}}
```python
chart.rotateTo(139.69, 35.69)  # Tokyo
```

It works in notebooks. Streamlit gives no chart to call it on.
{{~ end ~}}

This sample calls it every 5 seconds, from North America (`-95, 35`) to Asia (`100, 35`) and back:

{{ render_sample "maps/rotatingOrthographic" }}

## Custom maps

`activeMap` is the map the chart draws, the built-in world map when it is missing. To draw your own GeoJSON, load the file and
set it as the `data`:

{{~ if javascript ~}}
```js
const response = await fetch('states.geojson');

const chart = await JsonChart.load(canvas, {
  chart: 'map',
  activeMap: { type: 'geoJson', data: await response.json() },
  series: [{ type: 'heatLand', lands: [{ name: 'jal', value: 84 }] }]
});
```
{{~ else if python ~}}
```python
import json

with open("states.geojson") as file:
    states = json.load(file)

JsonChart({
    "chart": "map",
    "activeMap": {"type": "geoJson", "data": states},
    "series": [{"type": "heatLand", "lands": [{"name": "jal", "value": 84}]}]
})
```
{{~ end ~}}

The map reads the `Polygon` and `MultiPolygon` features of the file, other geometry types are skipped. Each feature needs a
`name` property, shown in the tooltip, and should have a `shortName` property, the name the series use; when `shortName` is
missing, the `name` is used instead. Both are read in lowercase.

This sample loads the states of Mexico, gives a value to each state, and crops the map with the [map bounds](#map-bounds):

{{ render_sample "maps/customMap" }}

## Markers on the map

The map draws its `visualElements` on top of the lands, as the other charts do. A `geoVisual` pins a `visual` to a `longitude`
and a `latitude`: the map moves it to that place on every update, so it follows the zoom, the pan and the rotation of the
globe. When the place is on the hidden side of the globe, the visual is not drawn.

In this sample the marker is a circle, stored once in the `resources` of the chart, and a `geoVisual` places it at each city.
The `translateTransform` centers the circle on that point.

{{ render_sample "maps/markersOnMap" }}

## Zooming and panning

`interactionMode` enables the zoom and the pan, it is `none` by default:

| Value  | Wheel zoom | Drag to pan |
| ------ | ---------- | ----------- |
| `none` | no         | no          |
| `pan`  | no         | yes         |
| `zoom` | yes        | no          |
| `both` | yes        | yes         |

The wheel zooms around the pointer. `zoomingSpeed` sets how much each step of the wheel zooms, from `0.1` to `0.95`, `0.2` by
default. The zoom level goes from `minZoomLevel` (`1` by default) to `maxZoomLevel` (`100`). When the user releases the
pointer, the map springs back to cover the chart: it undoes a zoom below `minZoomLevel` and a pan that leaves an empty band
at an edge. Dragging an orthographic map moves the globe, it does not rotate it.

With `none` the wheel and a finger that goes up or down scroll the page. With `pan` the wheel still scrolls the page, but the
map takes the fingers. With `zoom` or `both` the map takes the wheel and the fingers.

::: live
```json
{
  "chart": "map",
  "mapProjection": "mercator",
  "interactionMode": "both",
  "maxZoomLevel": 20,
  "series": [
    { "type": "heatLand", "lands": [{ "name": "bra", "value": 13 }, { "name": "usa", "value": 15 }] }
  ]
}
```
:::

## Title and legend

`title` draws a visual above the map, and the map leaves room for it. When its paint is missing, the theme picks it. For a
heat map, set `legend` to a `heatLegend` and `legendPosition` to a side, it is `hidden` by default. The legend draws the
`heatMap` of the first series as a gradient, with the lowest and highest values at its ends; set `isVisibleAtLegend` to
`false` on a series to skip it.

::: live
![A world map with a title and a legend of colors]({{ assets_url }}tests/SnapshotTests/Snapshots/MapsTests_BasicWithTitleAndLegend.png)

```json
{
  "chart": "map",
  "title": { "type": "label", "text": "World population by country", "textSize": 20, "padding": 12 },
  "legendPosition": "right",
  "legend": { "type": "heatLegend" },
  "series": [
    {
      "type": "heatLand",
      "lands": [
        { "name": "bra", "value": 13 },
        { "name": "usa", "value": 15 },
        { "name": "ind", "value": 12 },
        { "name": "fra", "value": 8 }
      ]
    }
  ]
}
```
:::

`legendTextSize` and `legendBackgroundPaint` style the legend, see the
[legends article]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Legends#heat-legend).

## Tooltips

The tooltip opens when the pointer is over a land. It shows the name of the land and one line per series that has a value for
it, in the order of the `series`; each line is the name of the series and the value with two decimals, or only the value when
the series has no `name`.

`tooltipPosition` places it relative to the center of the land:

| Value    | Placement                                                             |
| -------- | --------------------------------------------------------------------- |
| `auto`   | The default. Above the land, or below it when there is no room above. |
| `top`    | Always above the land.                                                |
| `bottom` | Always below the land.                                                |
| `hidden` | No tooltip.                                                           |

`tooltipTextSize` (`14` by default), `tooltipTextPaint` and `tooltipBackgroundPaint` style the tooltip, as in the
[tooltips article]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Tooltips%20and%20crosshairs#tooltip-style).

`tooltipFormatter` replaces the text of each value line:

::: live
```json
{
  "chart": "map",
  "tooltipFormatter": "{series}: {value:N0} million",
  "series": [
    {
      "type": "heatLand",
      "name": "Population",
      "lands": [{ "name": "bra", "value": 212 }, { "name": "usa", "value": 340 }]
    }
  ]
}
```
:::

## Pointer events

Write the name of a function in the event, and give the function next to the JSON:

- `dataPointerDown`: the user clicks a land. The function receives a list with one point. Dragging the map is not a click.
- `hoveredPointsChanged`: the pointer enters or leaves a land. The function receives the `newPoints` and the `oldPoints`.
- `visualElementsPointerDown`: a visual that is not inside a `geoVisual`, such as the title, is pressed.

The `model` of a point has the `name` and the `shortName` of the land:

{{~ if javascript ~}}
```js
const map = await JsonChart.load(canvas, {
  chart: 'map',
  dataPointerDown: '@click',
  hoveredPointsChanged: '@hover',
  series: [{ type: 'heatLand', lands: [{ name: 'bra', value: 13 }, { name: 'usa', value: 15 }] }]
}, {
  click: ([land]) => console.log('clicked', land.model.name),
  hover: ({ newPoints }) => console.log('over', newPoints[0]?.model.shortName)
});
```
{{~ else if python ~}}
```python
details = ipywidgets.Label()

def on_click(lands):
    details.value = f"clicked {lands[0].model['name']}"

def on_hover(e):
    details.value = f"over {e.newPoints[0].model['shortName']}" if e.newPoints else ""

chart = JsonChart(
    {
        "chart": "map",
        "dataPointerDown": "@on_click",
        "hoveredPointsChanged": "@on_hover",
        "series": [{"type": "heatLand", "lands": [{"name": "bra", "value": 13}, {"name": "usa", "value": 15}]}]
    },
    functions={"on_click": on_click, "on_hover": on_hover},
)
display(chart, details)
```
{{~ end ~}}

{{~ if javascript ~}}
To find the land at any other pixel of the canvas, use `getPointsAt`. The list is empty when there is no land:

```js
const [land] = map.getPointsAt({ x: 200, y: 150 });
if (land) console.log(land.model.name);
```
{{~ end ~}}

## Series, names and updates

- A change in a `value`, in the items of `lands`, or a new list of `lands`, updates the map, see
  [automatic updates]({{ website_url }}/docs/{{ platform }}/{{ version }}/Overview.Automatic%20updates):

{{~ if javascript ~}}
```js
map.get('population').lands = [{ name: 'bra', value: 212 }, { name: 'usa', value: 340 }];
```
{{~ else if python ~}}
```python
chart.get("population").lands = [{"name": "bra", "value": 212}, {"name": "usa", "value": 340}]
```
{{~ end ~}}

- `name` is shown in the tooltip.
- A map can have several series. When two series give a value to the same land, the land takes the color of the last one, and
  the tooltip shows both values.
