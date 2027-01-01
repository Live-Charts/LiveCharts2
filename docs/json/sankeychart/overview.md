<!--
To get help on editing this file, see {{ source_url }}docs/readme.md
Samples are pulled from the repository with render_sample, the code shown always matches the samples.
-->

# Sankey diagrams

A chart with `"chart": "sankey"` draws [sankey diagrams](https://en.wikipedia.org/wiki/Sankey_diagram): flows between nodes,
where the thickness of each flow is proportional to its value. The diagram is drawn by a `sankey` series: its `values` are the
nodes, drawn as rectangles, and its `links` are the flows between them, drawn as ribbons. The chart has no axes, the series
uses the whole chart area. This article covers the chart and the series together.

:::info
Every property is listed in the API explorer:
[SankeySeries]({{ website_url }}/api/{{ version }}/LiveChartsCore.SkiaSharpView.SankeySeries-3),
[SankeyNode]({{ website_url }}/api/{{ version }}/LiveChartsCore.Defaults.SankeyNode) and
[SankeyLink]({{ website_url }}/api/{{ version }}/LiveChartsCore.Defaults.SankeyLink-1). A property in the
JSON has the name it has in C#, starting with a lower case letter.
:::

## Basic sankey

Write a node with its `name` for every item in `values`, then a link for every flow, with its `source` node, its `target` node
and its `weight`. `fill` paints the nodes and `dataLabelsPaint` shows the name of each node next to it.

{{ render_sample "sankeys/basic" }}

## Nodes and links

A node has a `name`, used as its label and in the tooltip. The `source` and `target` of a link are the names of its nodes; when
two nodes have the same name, give each one an `id` and use it in the links instead. The value of a node is calculated from its
links: it is the sum of the weights of the links that arrive at the node, or of the links that leave it, whichever is greater.
In the sample, `Fixed Expenses` receives 320 + 420 + 180 + 950 = 1870.

`weight` sets the thickness of the ribbon. The layout ignores a link when its `source` and `target` are the same node, or when
its `weight` is `0` or negative. The links must not form a cycle: it is an error when a node can be reached again by following
the links from it.

When your data uses other names, convert it with {{ if javascript }}JavaScript{{ else }}Python{{ end }}:

{{~ if javascript ~}}
```js
const transfers = [
  { from: 'Salary', to: 'Rent', amount: 950 },
  { from: 'Salary', to: 'Savings', amount: 300 }
];

const names = [...new Set(transfers.flatMap(t => [t.from, t.to]))];

const chart = await JsonChart.load(canvas, {
  chart: 'sankey',
  series: [
    {
      type: 'sankey',
      values: names.map(name => ({ name })),
      links: transfers.map(t => ({ source: t.from, target: t.to, weight: t.amount })),
      showDataLabels: true
    }
  ]
});
```
{{~ else if python ~}}
```python
transfers = [("Salary", "Rent", 950), ("Salary", "Savings", 300)]
names = dict.fromkeys(name for source, target, _ in transfers for name in (source, target))

JsonChart({
    "chart": "sankey",
    "series": [
        {
            "type": "sankey",
            "values": [{"name": name} for name in names],
            "links": [{"source": source, "target": target, "weight": weight} for source, target, weight in transfers],
            "showDataLabels": True
        }
    ]
})
```
{{~ end ~}}

## Layout

The nodes are placed in columns:

- Nodes with no incoming links are in the first column. Any other node is one column after the furthest node that flows into it,
  so a node that only receives links is not always in the last column.
- The columns are spaced evenly: the first one is at the left edge of the chart and the last one at the right edge, after the
  room taken by the [labels](#labels).
- The height of a node is proportional to its value, and the thickness of a ribbon to its weight, with the same scale for the
  whole chart. The scale is chosen so the column with the largest total value fills the height of the chart.

`nodeWidth` is the width of each node, `12` pixels by default, and `nodePadding` is the minimum vertical space between two nodes
of the same column, `8` pixels by default. `nodeCornerRadius` rounds the corners of the nodes, in pixels, `0` by default.

The nodes of a column start stacked in the order of `values`. Then the layout moves every node closer to the nodes it is linked
to, to reduce the ribbons that cross each other; `layoutIterations` sets how many times it does it, `32` by default. More
iterations give a cleaner diagram but take longer.

::: live
```json
{
  "chart": "sankey",
  "series": [
    {
      "type": "sankey",
      "nodeWidth": 18,
      "nodePadding": 14,
      "nodeCornerRadius": 3,
      "layoutIterations": 64,
      "showDataLabels": true,
      "values": [{ "name": "Salary" }, { "name": "Bonus" }, { "name": "Budget" }, { "name": "Rent" }, { "name": "Savings" }],
      "links": [
        { "source": "Salary", "target": "Budget", "weight": 1000 },
        { "source": "Bonus", "target": "Budget", "weight": 300 },
        { "source": "Budget", "target": "Rent", "weight": 900 },
        { "source": "Budget", "target": "Savings", "weight": 400 }
      ]
    }
  ]
}
```
:::

## Arc layout

`layout` sets how the nodes are arranged. `vertical`, the default, is the column layout above. `bipartiteArc` places the source
nodes on an arc on the left of a circle, the target nodes on an arc on the right, and draws the ribbons through the center of
the circle:

::: live
![A sankey diagram inside a circle]({{ assets_url }}tests/SnapshotTests/Snapshots/SankeySeriesTests_BipartiteArcWithLabels.png)

```json
{
  "chart": "sankey",
  "series": [
    {
      "type": "sankey",
      "layout": "bipartiteArc",
      "arcSpanDegrees": 150,
      "showDataLabels": true,
      "values": [{ "name": "North" }, { "name": "South" }, { "name": "Online" }, { "name": "Stores" }],
      "links": [
        { "source": "North", "target": "Online", "weight": 30 },
        { "source": "North", "target": "Stores", "weight": 20 },
        { "source": "South", "target": "Online", "weight": 15 },
        { "source": "South", "target": "Stores", "weight": 35 }
      ]
    }
  ]
}
```
:::

- Every node must be a source only or a target only: it is an error when a node has incoming and outgoing links.
- `arcSpanDegrees` is the angle each arc covers, `150` degrees by default, which leaves a gap at the top and at the bottom of
  the circle.
- `nodeWidth` is the thickness of the arc, and `nodePadding` the gap between two nodes, measured along the inner edge of the arc.
- The nodes of each arc follow the order of `values` from top to bottom; `layoutIterations` is not used.
- The labels are placed outside the circle, rotated to follow the radius; `nodeLabelPosition` is not used. The radius of the
  circle leaves room for the longest label.

## Paints

`fill` paints the nodes, `stroke` draws their border and `linkFill` paints the ribbons. The ribbons are drawn below the nodes,
and the labels above both.

When `fill` and `linkFill` are missing, LiveCharts picks them from the theme: the nodes get the color of the series, and the
ribbons the same color, translucent. The theme draws no `stroke`. When you set `fill`, set `linkFill` too, usually to a
translucent version of the same color; set `linkFill` to `null` to paint the ribbons with `fill`.

::: live
```json
{
  "chart": "sankey",
  "series": [
    {
      "type": "sankey",
      "fill": "#608ada",
      "linkFill": "#5a608ada",
      "stroke": { "type": "solid", "color": "#2f4f8f", "strokeThickness": 1 },
      "showDataLabels": true,
      "values": [{ "name": "Salary" }, { "name": "Rent" }, { "name": "Savings" }],
      "links": [
        { "source": "Salary", "target": "Rent", "weight": 950 },
        { "source": "Salary", "target": "Savings", "weight": 300 }
      ]
    }
  ]
}
```
:::

## Node and link colors

By default each node takes the next color of the theme's palette, in the order of `values`, and the ribbons take the color of
their source node at half its opacity. When the series has a `fill` of its own, every node takes that color instead.
`nodeColors` sets the list the nodes take their colors from; when there are more nodes than colors, the list starts again:

::: live
```json
{
  "chart": "sankey",
  "series": [
    {
      "type": "sankey",
      "nodeColors": ["#608ada", "#e86969", "#40af6e"],
      "showDataLabels": true,
      "values": [{ "name": "Salary" }, { "name": "Rent" }, { "name": "Savings" }],
      "links": [
        { "source": "Salary", "target": "Rent", "weight": 950 },
        { "source": "Salary", "target": "Savings", "weight": 300 }
      ]
    }
  ]
}
```
:::

{{~ if javascript ~}}
To choose each color with your own code, use a function. `nodeColorMapper` receives a node, with its `name`, and
`linkColorMapper` receives a link, with its `source` node, its `target` node and its `weight`. Both return a color:

```js
const chart = await JsonChart.load(canvas, {
  chart: 'sankey',
  series: [
    {
      type: 'sankey',
      nodeColorMapper: '@nodeColor',
      linkColorMapper: '@linkColor',
      showDataLabels: true,
      values: [{ name: 'Salary' }, { name: 'Rent' }, { name: 'Savings' }],
      links: [
        { source: 'Salary', target: 'Rent', weight: 950 },
        { source: 'Salary', target: 'Savings', weight: 300 }
      ]
    }
  ]
}, {
  nodeColor: node => node.name === 'Savings' ? '#40af6e' : '#608ada',
  linkColor: ({ target }) => target.name === 'Savings' ? '#8040af6e' : '#40608ada'
});
```

`nodeColorMapper` is used before `nodeColors`. Without a `linkColorMapper`, each ribbon takes the color of its source node, at
half its opacity.
{{~ else if python ~}}
To choose the color of each node with your own code, build the list, it has the order of `values`:

```python
"nodeColors": ["#40af6e" if name == "Savings" else "#608ada" for name in names]
```
{{~ end ~}}

## Labels

The node labels are hidden by default. Set `dataLabelsPaint` to show them, or set `showDataLabels` to `true` to use the label
paint of the theme. `dataLabelsSize` sets the text size, `16` by default. The text is the `name` of the node;
`dataLabelsFormatter` is not used. {{ if javascript }}To write another text, set a function in `labelMapper`, it receives the node:{{ else }}To write another text, change the name.{{ end }}

{{~ if javascript ~}}
```js
const chart = await JsonChart.load(canvas, {
  chart: 'sankey',
  series: [
    {
      type: 'sankey',
      labelMapper: '@label',
      showDataLabels: true,
      values: [{ name: 'Salary' }, { name: 'Rent' }],
      links: [{ source: 'Salary', target: 'Rent', weight: 950 }]
    }
  ]
}, { label: node => node.name.toUpperCase() });
```
{{~ end ~}}

`nodeLabelPosition` places the labels in the column layout:

- `auto`, the default: a node with no incoming links has its label on its left, a node with no outgoing links has it on its
  right, and any other node has it centered on the node.
- `outside`: every label is outside its node, on the left for the nodes in the left half of the chart and on the right for the
  others.
- `inside`: every label is centered on its node.

The chart leaves room on the left and on the right for the labels placed outside the nodes, so they are not cut by the edges.

## Tooltips and legends

The tooltip shows the name and the value of the hovered node; the ribbons do not show a tooltip. `toolTipLabelFormatter` builds
that text, the `model` of the point is the node:

::: live
```json
{
  "chart": "sankey",
  "series": [
    {
      "type": "sankey",
      "toolTipLabelFormatter": "{model.name}: ${value:N0}",
      "showDataLabels": true,
      "values": [{ "name": "Salary" }, { "name": "Rent" }, { "name": "Savings" }],
      "links": [
        { "source": "Salary", "target": "Rent", "weight": 950 },
        { "source": "Salary", "target": "Savings", "weight": 300 }
      ]
    }
  ]
}
```
:::

`tooltipPosition` places the tooltip as in a Cartesian chart, `auto` by default; `hidden` disables tooltips. The legend is
hidden by default: set `legendPosition` to `top`, `bottom`, `left` or `right` to show it. It lists one entry per series.

The [tooltips and crosshairs]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Tooltips%20and%20crosshairs)
and [legends]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Legends) articles cover their text, paints
and custom content.

## Title and animations

A sankey also takes the `title`, `drawMargin`, `animationsSpeed` and `easingFunction` of every chart, see the
[Cartesian chart]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Cartesian%20chart%20control#title)
and [animations]({{ website_url }}/docs/{{ platform }}/{{ version }}/Overview.Animations) articles.

## Data and updates

- Add one series to the chart. Every series is laid out in the whole chart area, so two series draw on top of each other.
- The nodes and the links of a series are read together, so to change them, set a new series:

{{~ if javascript ~}}
```js
chart.view.series = [
  {
    type: 'sankey',
    values: [{ name: 'Salary' }, { name: 'Rent' }],
    links: [{ source: 'Salary', target: 'Rent', weight: 1000 }]
  }
];
```
{{~ else if python ~}}
```python
chart.view.series = [
    {
        "type": "sankey",
        "values": [{"name": "Salary"}, {"name": "Rent"}],
        "links": [{"source": "Salary", "target": "Rent", "weight": 1000}]
    }
]
```
{{~ end ~}}

- `name` is the name of the series in the legend.
