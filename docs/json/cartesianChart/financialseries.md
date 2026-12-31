<!--
To get help on editing this file, see {{ source_url }}docs/readme.md
Samples are pulled from the repository with render_sample, the code shown always matches the samples.
-->

# Financial series

Financial series plot the high, open, close and low prices of each period. A `candlesticks` series draws every point as a
candle: a box from the open to the close price, with lines up to the high and down to the low. An `ohlc` series draws the
same data as OHLC bars. Both series share every property, so this article covers them together.

:::info
Every property is listed in the API explorer:
[CandlesticksSeries]({{ website_url }}/api/{{ version }}/LiveChartsCore.SkiaSharpView.CandlesticksSeries-3) and
[OhlcSeries]({{ website_url }}/api/{{ version }}/LiveChartsCore.SkiaSharpView.OhlcSeries-3). A property in the JSON has the
name it has in C#, starting with a lower case letter.
:::

## Candlesticks

With `modelType` set to `financialPoint`, each value has a `date`, `high`, `open`, `close` and `low`. The date is the X
coordinate, so the X axis of this sample is a date time axis (see below).

{{ render_sample "financial/basicCandlesticks" }}

## OHLC bars

An `ohlc` series takes the same data and properties. Each point is drawn with lines: a vertical line from the high to the
low, a tick to the left at the open price and a tick to the right at the close price.

{{ render_sample "financial/basicOhlc" }}

## Date time X axis

Each candle is as wide as one unit of the X axis, up to `maxBarWidth` pixels. With dates on the X axis the unit must match
the distance between your points, one day in the samples above. A `dateTimeAxis` does that for you with its `interval`, one
day by default, and formats the labels with its `dateFormatter`. See
[time and logarithmic scales]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Time%20and%20logarithmic%20scales)
for more.

When the dates do not matter, set `modelType` to `financialPointI` instead: its values have no date, and the index of each
one is its X coordinate.

## Up and down paints

A point is drawn with `upFill` and `upStroke` when its close price is greater than its open price, and with `downFill` and
`downStroke` otherwise. When they are missing, the theme draws up points in green and down points in red, with a stroke of
`3` pixels.

::: live
![Candles in blue when the price goes up and in red when it goes down]({{ assets_url }}docs/_assets/financialpaints.png)

```json
{
  "series": [
    {
      "type": "candlesticks",
      "modelType": "financialPoint",
      "upFill": "#0000ff",
      "upStroke": { "type": "solid", "color": "#6495ed", "strokeThickness": 5 },
      "downFill": "#ff0000",
      "downStroke": { "type": "solid", "color": "#ffa500", "strokeThickness": 5 },
      "values": [
        { "date": "2026-01-01", "high": 523, "open": 500, "close": 450, "low": 400 },
        { "date": "2026-01-02", "high": 500, "open": 450, "close": 425, "low": 400 },
        { "date": "2026-01-03", "high": 490, "open": 425, "close": 400, "low": 380 },
        { "date": "2026-01-04", "high": 420, "open": 400, "close": 420, "low": 380 },
        { "date": "2026-01-05", "high": 520, "open": 420, "close": 490, "low": 400 },
        { "date": "2026-01-06", "high": 580, "open": 490, "close": 560, "low": 440 },
        { "date": "2026-01-07", "high": 570, "open": 560, "close": 350, "low": 340 },
        { "date": "2026-01-08", "high": 380, "open": 350, "close": 380, "low": 330 }
      ]
    }
  ],
  "xAxes": [{ "type": "dateTimeAxis", "dateFormatter": "{value:MMM dd}" }]
}
```
:::

## Width

`maxBarWidth` limits the width of each candle, in pixels. It is `25` by default, so candles stop growing on wide charts.
The point can still be hovered across the whole unit of the axis.

::: live
![Thin candles, ten pixels wide]({{ assets_url }}docs/_assets/financialw10.png)

```json
{
  "series": [
    {
      "type": "candlesticks",
      "modelType": "financialPointI",
      "maxBarWidth": 10,
      "values": [
        { "high": 523, "open": 500, "close": 450, "low": 400 },
        { "high": 500, "open": 450, "close": 425, "low": 400 },
        { "high": 490, "open": 425, "close": 400, "low": 380 },
        { "high": 420, "open": 400, "close": 420, "low": 380 },
        { "high": 520, "open": 420, "close": 490, "low": 400 },
        { "high": 580, "open": 490, "close": 560, "low": 440 }
      ]
    }
  ]
}
```
:::

## Tooltips and data labels

The tooltip shows the four prices of the point (`H`, `O`, `C` and `L`) formatted as currency. Set `yToolTipLabelFormatter`
to change that text. Data labels are off by default, `dataLabelsPaint` turns them on, and by default they show the high and
low prices of the point, also as currency. `dataLabelsFormatter` changes them. Both texts can read the prices from the
`model` of the point:

::: live
```json
{
  "series": [
    {
      "type": "candlesticks",
      "modelType": "financialPointI",
      "yToolTipLabelFormatter": "Open {model.open:N2}, Close {model.close:N2}",
      "dataLabelsPaint": "#808080",
      "dataLabelsFormatter": "{model.close:N2}",
      "values": [
        { "high": 500, "open": 450, "close": 425, "low": 400 },
        { "high": 490, "open": 425, "close": 400, "low": 380 },
        { "high": 420, "open": 400, "close": 420, "low": 380 },
        { "high": 520, "open": 420, "close": 490, "low": 400 }
      ]
    }
  ],
  "yAxes": [{ "maxLimit": 560 }]
}
```
:::

## Data, names and updates

- A new value, `chart.get('prices').values.add({ ... })`, is animated, see
  [automatic updates]({{ website_url }}/docs/{{ platform }}/{{ version }}/Overview.Automatic%20updates).
- To plot your own objects, set `high`, `open`, `close` and `low` in the `mapping`, see
  [mappers]({{ website_url }}/docs/{{ platform }}/{{ version }}/Overview.Mappers).
- `name` is shown in tooltips and legends. When it is missing, the tooltip shows the values without a series name.
- `zIndex` sets which series draws on top, and `isVisible` shows or hides the series.
