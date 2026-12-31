<!--
To get help on editing this file, see {{ source_url }}docs/readme.md
Samples are pulled from the repository with render_sample, the code shown always matches the samples.
-->

# Time and logarithmic scales

An axis is a list of numbers. To plot dates, durations or a logarithmic scale there is a type of axis for each one:
`dateTimeAxis`, `timeSpanAxis` and `logarithmicAxis`. This article covers only what these axes change; for the rest of the
axis properties see the [axes article]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Axes).

## Date time axis

A date is written as `"2026-01-31"` or `"2026-01-31T18:30:00"`, in JavaScript it can also be a `Date`. The `dateTimePoint`
model has a `dateTime` and a `value`; a `null` value leaves a gap. The `dateTimeAxis` writes the dates in the labels and in the
tooltips.

{{ render_sample "axes/dateTimeScaled" }}

`dateFormatter` is the text of each label, with a
[date format of .NET](https://learn.microsoft.com/en-us/dotnet/standard/base-types/custom-date-and-time-format-strings) such as
`{value:MMM dd}` or `{value:yyyy-MM-dd HH:mm}`, or a function that receives a `Date`. The names of the months are in the
`culture` of the chart.

A chart has no time zones: it shows the same date and hour that is written in the JSON, and of a `Date`, the ones the user
sees.

## The unit

The `interval` of the axis is the distance between two consecutive points, one day by default. It is a time, `"1.00:00:00"`
(days.hours:minutes:seconds), or a number of milliseconds. The axis uses it twice:

- For the width of the bars: series such as columns, candlesticks and boxes take the width of each bar from it.
- For the step: the axis never draws two labels closer than one unit. The step is calculated in units too: 1, 2, 5, 10, 20
  days and so on in the sample. Set `forceStepToMin` to `true` to draw a label on every unit.

Pick the unit that matches your data: `"1:00:00"` for hourly points, or an average such as `"30.10:30:00"` for months, since
months do not have a fixed length.

::: live
```json
{
  "series": [
    {
      "type": "column",
      "modelType": "dateTimePoint",
      "values": [
        { "dateTime": "2026-01-31T08:00:00", "value": 3 },
        { "dateTime": "2026-01-31T09:00:00", "value": 6 },
        { "dateTime": "2026-01-31T10:00:00", "value": 5 },
        { "dateTime": "2026-01-31T11:00:00", "value": 8 }
      ]
    }
  ],
  "xAxes": [{ "type": "dateTimeAxis", "interval": "1:00:00", "dateFormatter": "{value:HH:mm}" }]
}
```
:::

The limits of the axis, its `customSeparators` and the sections are dates too:

::: live
```json
{
  "series": [
    {
      "type": "line",
      "modelType": "dateTimePoint",
      "values": [
        { "dateTime": "2026-01-01", "value": 3 },
        { "dateTime": "2026-01-02", "value": 6 },
        { "dateTime": "2026-01-03", "value": 5 },
        { "dateTime": "2026-01-04", "value": 8 },
        { "dateTime": "2026-01-05", "value": 4 }
      ]
    }
  ],
  "xAxes": [
    { "type": "dateTimeAxis", "dateFormatter": "{value:MMM dd}", "minLimit": "2026-01-02", "maxLimit": "2026-01-05" }
  ],
  "sections": [{ "xi": "2026-01-03", "xj": "2026-01-04", "fill": "#30ff0000" }]
}
```
:::

The [financial series]({{ website_url }}/docs/{{ platform }}/{{ version }}/CartesianChart.Financial%20series#date-time-x-axis)
article shows the same axis with candlesticks.

## Dates in your own types

`dateTimePoint` is optional. A pair `["2026-01-01", 3]` also works, and so do your own objects with a `mapping`:

::: live
```json
{
  "series": [
    {
      "type": "line",
      "values": [
        { "date": "2026-01-01", "total": 40 },
        { "date": "2026-01-02", "total": 65 },
        { "date": "2026-01-05", "total": 30 }
      ],
      "mapping": { "x": "model.date", "y": "model.total" }
    }
  ],
  "xAxes": [{ "type": "dateTimeAxis", "dateFormatter": "{value:MMM dd}" }]
}
```
:::

See [mappers]({{ website_url }}/docs/{{ platform }}/{{ version }}/Overview.Mappers) for more about mapping your own
types.

## Time span axis

`timeSpanPoint` and `timeSpanAxis` do the same for durations: a duration is a number of milliseconds, or a text such as
`"0:01:30"`, and `timeFormatter` is the text of each label. The `interval` of this sample is one millisecond.

{{ render_sample "axes/timeSpanScaled" }}

The `fff` format shows only the milliseconds part of the duration; for longer spans use a
[format](https://learn.microsoft.com/en-us/dotnet/standard/base-types/custom-timespan-format-strings) that includes the
minutes and the seconds, such as `{value:mm\\:ss}`. The function of a `timeFormatter` receives milliseconds.

## Logarithmic axis

A `logarithmicAxis` does not transform the data. The data must be mapped to its logarithm, and the axis turns each
exponent back into a value for the labels and the tooltips: with base `10`, the value `3` on the axis is labeled
`1,000.00`. The `logBase` of the axis and the base of the mapping must be the same.

This sample maps each value to its base 10 logarithm with a function, and uses a `logarithmicAxis` with base 10 on the Y axis:

{{ render_sample "axes/logarithmic" }}

`Math.log10` returns `-Infinity` for `0` and `NaN` for a negative value. Return `null` when your data can have them, then the
point is a gap:

```js
const functions = {
  logPoint: (value, index) => value > 0 ? { x: index, y: Math.log10(value) } : null
};
```

## Log labels and subseparators

The separators fall on whole exponents, the powers of the base, and the labels have two decimals. To change the format, set
your own `labeler` with a function, it receives the exponent:

```js
await JsonChart.load(canvas, {
  series: [{ type: 'line', values: [1, 10, 100, 1000], mapping: '@logPoint' }],
  yAxes: [{ type: 'logarithmicAxis', logBase: 10, labeler: '@power' }]
}, {
  logPoint: (value, index) => ({ x: index, y: Math.log10(value) }),
  power: exponent => String(10 ** exponent)
});
```

Subseparators are spaced on a logarithmic scale too, closer together as they approach the next power of the base.
Set `subseparatorsCount` to the base minus one, `9` for base 10 as in the sample, so they fall on 2, 3, 4... 9 times
each power. Subseparators are only drawn when `subseparatorsPaint` is set.
