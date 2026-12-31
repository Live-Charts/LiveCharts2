<!--
To get help on editing this file, see {{ source_url }}docs/readme.md
Samples are pulled from the repository with render_sample, the code shown always matches the samples.
-->

# Treemaps

A chart with `"chart": "treemap"` draws hierarchical data as nested rectangles with `treemap` series. Every node of the
hierarchy is a rectangle, its area is proportional to its value, and the children of a node are drawn inside it. The chart
has no axes: the series share the whole chart area. This article covers the chart and the treemap series together.

:::info
Every property is listed in the API explorer:
[TreemapSeries]({{ website_url }}/api/{{ version }}/LiveChartsCore.SkiaSharpView.TreemapSeries-3) and
[TreemapNode]({{ website_url }}/api/{{ version }}/LiveChartsCore.Defaults.TreemapNode). A property in the
JSON has the name it has in C#, starting with a lower case letter.
:::

## Basic treemap

The `values` of a `treemap` series are the root nodes of the hierarchy. A node has a `name`, and a `value` or its `children`,
which are nodes too. In this sample the regions are the roots and the countries are their leaves. The series sets `fill`,
`stroke` and `dataLabelsPaint`, see the sections below.

{{ render_sample "treemaps/basic" }}

## Hierarchy and values

The value of a leaf sets its area. A node with children and no `value` takes the sum of the values of its children, at any
depth; in the basic sample, Asia takes the sum of its four countries. A node with children and a value of its own uses that
value for its area, and its children share that area in proportion to their own values.

A node whose resulting value is `0` or negative is not drawn, and neither are its children.

Every node is drawn as a tile, the nodes with children too: their children are drawn on top of them, inside the tile. Only the
leaves have labels, tooltips and pointer events.

## Layout

The series uses the squarified treemap algorithm (Bruls, Huijing and van Wijk, 2000): it places the siblings in rows, from the
largest value to the smallest, and picks the rows that keep every rectangle as close to a square as possible. The layout does
not follow the order of the nodes: in the basic sample Asia, the largest region, is on the left, then Americas and Europe.

## Padding and corners

`padding` insets every tile by that many pixels on each side, `2` by default, so there is a gap between siblings and between a
node and its children. With `0`, the children cover their parent completely. `cornerRadius` rounds the corners of every tile,
in pixels, `0` by default.

::: live
![A treemap with two levels, round corners and space between the tiles]({{ assets_url }}tests/SnapshotTests/Snapshots/TreemapSeriesTests_HierarchicalTwoLevel.png)

```json
{
  "chart": "treemap",
  "series": [
    {
      "type": "treemap",
      "padding": 4,
      "cornerRadius": 4,
      "fill": "#a0608ada",
      "stroke": { "type": "solid", "color": "#ffffff", "strokeThickness": 2 },
      "values": [
        { "name": "Asia", "children": [{ "name": "China", "value": 1400 }, { "name": "India", "value": 1300 }] },
        { "name": "Americas", "children": [{ "name": "USA", "value": 330 }, { "name": "Brazil", "value": 220 }] }
      ]
    }
  ]
}
```
:::

In this example the fill is semi-transparent, so the tiles of the regions show around the countries drawn on top of them.

## Stroke and fill paints

`fill` paints every tile and `stroke` draws its border. The same paints are used at every level of the hierarchy. To give each
group its own color, use one series per group, see [several series](#several-series).

## Labels

`dataLabelsPaint` draws a label in the center of every leaf; setting `showDataLabels` to `true` instead uses a text color from
the theme. The label is the `name` of the node. `dataLabelsSize` sets the text size, `16` by default. A label that does not
fit inside its tile is hidden: in the basic sample Mexico and the European countries have no label. The tiles of nodes with
children have no label.

## Your own objects

The nodes always have the `name`, `value` and `children` names. When your data uses other names, convert it with {{ if javascript }}JavaScript{{ else }}Python{{ end }}:

{{~ if javascript ~}}
```js
const folders = [
  { path: 'docs', size: 40 },
  { path: 'src', files: [{ path: 'core', size: 90 }, { path: 'views', size: 60 }] }
];

const toNode = folder => folder.files
  ? { name: folder.path, children: folder.files.map(toNode) }
  : { name: folder.path, value: folder.size };

const chart = await JsonChart.load(canvas, {
  chart: 'treemap',
  series: [{ type: 'treemap', showDataLabels: true, values: folders.map(toNode) }]
});
```
{{~ else if python ~}}
```python
folders = [
    {"path": "docs", "size": 40},
    {"path": "src", "files": [{"path": "core", "size": 90}, {"path": "views", "size": 60}]}
]

def to_node(folder):
    if "files" in folder:
        return {"name": folder["path"], "children": [to_node(file) for file in folder["files"]]}
    return {"name": folder["path"], "value": folder["size"]}

JsonChart({
    "chart": "treemap",
    "series": [{"type": "treemap", "showDataLabels": True, "values": [to_node(folder) for folder in folders]}]
})
```
{{~ end ~}}

## Several series

A treemap chart takes only treemap series. When it has more than one, the chart first splits its area between the visible
series with the same layout, in proportion to the sum of the root values of each series, and then every series lays out its
nodes in its own part. Use it to compare data sets, or to give each group its own color. In this example the 2025 series has a
total of 153 and the 2026 series a total of 92:

::: live
![Two treemaps side by side, one in blue and one in red]({{ assets_url }}tests/SnapshotTests/Snapshots/TreemapSeriesTests_TwoSeriesWithTitleAndLegend.png)

```json
{
  "chart": "treemap",
  "legendPosition": "right",
  "defaults": {
    "treemap": {
      "padding": 4,
      "stroke": { "type": "solid", "color": "#ffffff", "strokeThickness": 2 },
      "dataLabelsPaint": "#ffffff"
    }
  },
  "series": [
    {
      "type": "treemap",
      "name": "2025",
      "fill": "#608ada",
      "values": [
        { "name": "Americas", "value": 60 },
        { "name": "EMEA", "value": 50 },
        { "name": "APAC", "value": 28 },
        { "name": "Other", "value": 15 }
      ]
    },
    {
      "type": "treemap",
      "name": "2026",
      "fill": "#e86969",
      "values": [
        { "name": "Americas", "value": 40 },
        { "name": "EMEA", "value": 28 },
        { "name": "APAC", "value": 16 },
        { "name": "Other", "value": 8 }
      ]
    }
  ]
}
```
:::

## Tooltips and legends

The tooltip opens over a leaf and shows the series `name`, when it is set, and the label and value of the leaf, as
`China: 1400`, or only the value when the leaf has no name. The tooltip has no header. With `tooltipPosition` set to `auto`,
the default, it points at the center of the tile; the other positions work as on a Cartesian chart, and `hidden` disables the
tooltips.

`toolTipLabelFormatter` builds the text instead, the `model` of the point is the leaf node:

::: live
```json
{
  "chart": "treemap",
  "series": [
    {
      "type": "treemap",
      "toolTipLabelFormatter": "{model.name}: {value:N0} million",
      "showDataLabels": true,
      "values": [
        { "name": "China", "value": 1400 },
        { "name": "India", "value": 1300 },
        { "name": "USA", "value": 330 }
      ]
    }
  ]
}
```
:::

The legend is hidden by default: set `legendPosition` to `top`, `bottom`, `left` or `right` to show it. It lists one entry per
series, with the `fill` of the series.

The [tooltips and crosshairs]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Tooltips%20and%20crosshairs)
and [legends]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Legends) articles cover their text, paints
and custom content.

## Title and animations

A treemap also takes the `title`, `drawMargin`, `animationsSpeed` and `easingFunction` of every chart. See the
[Cartesian chart]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Cartesian%20chart%20control#title)
and [animations]({{ website_url }}/docs/{{ platform }}/{{ version }}/Overview.Animations) articles.

When the data changes, every tile animates to its new rectangle: a new node grows from the center of its tile, and a removed
node shrinks to its center.

## Data, names and updates

- The chart updates when a root node is added, removed or replaced, {{ if javascript }}`chart.get('regions').values.add({ name: 'Africa', value: 150 })`{{ else }}`chart.get("regions").values.add({"name": "Africa", "value": 150})`{{ end }},
  see [automatic updates]({{ website_url }}/docs/{{ platform }}/{{ version }}/Overview.Automatic%20updates).
- `name` is shown in tooltips and legends.
