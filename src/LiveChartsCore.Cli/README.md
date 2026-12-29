# The command line tool

It draws the chart of a [JSON](../LiveChartsCore.Json/README.md) in a PNG image, for any language that can run a program.

> Work in progress, the tool is not published.

```bash
livecharts render chart.json                                  # chart.png, in the same folder
livecharts render chart.json -o sales.png --size 800x600 --scale 2
cat chart.json | livecharts render - -o - > sales.png         # without files
livecharts render charts/*.json -o images                     # many charts
```

`livecharts --help` has all the options. The exit code is 0 when all the images were written, 1 when a chart has an error, the
other charts are still drawn, and 2 when an option is wrong. The errors go to the standard error:

```
chart.json: series[0]: there is no "bar" type
```

## How it works

```
JSON -> LiveChartsCore.Json -> LiveChartsCore.DrawCommands -> drawing commands -> SkiaPainter -> PNG
```

- [ChartImage.cs](ChartImage.cs) draws the chart as it is when its animations end.
- [SkiaPainter.cs](SkiaPainter.cs) draws the commands, and [SkiaTexts.cs](SkiaTexts.cs) the texts. They are also an example of what a
  platform needs, and the tests of the commands use them.
- [ToolTexts.cs](ToolTexts.cs) has the fonts. The default one is Open Sans, it is inside the tool, so an image does not depend on the
  fonts of the machine.
- [FontLibrary.cs](FontLibrary.cs) finds a font for the characters that Open Sans does not have, Arabic or Chinese for example: first
  in the ones of `--font`, then in the ones of the machine. When there is none, the tool writes a warning.

## What it does not do

- Functions, `"@money"`: a chart with one is an error, a program can not get the code of other language. Most of the labels only need a
  text, `"${value:N2}"`.
- Tooltips, nobody points to an image.

## Build

```bash
dotnet publish -c Release -r linux-x64     # or win-x64, osx-arm64...
```

It is a native program, it does not need .NET. Each platform is built in its own system. A Linux server needs ICU, `libicu`, that is
where .NET gets the names of the cultures.
