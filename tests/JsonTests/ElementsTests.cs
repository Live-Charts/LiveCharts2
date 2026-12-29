using LiveChartsCore;
using LiveChartsCore.Drawing;
using LiveChartsCore.Drawing.Layouts;
using LiveChartsCore.DrawCommands;
using LiveChartsCore.DrawCommands.Drawing;
using LiveChartsCore.DrawCommands.Drawing.Geometries;
using LiveChartsCore.DrawCommands.Drawing.Layouts;
using LiveChartsCore.DrawCommands.Painting;
using LiveChartsCore.Geo;
using LiveChartsCore.Json;
using LiveChartsCore.Kernel;
using LiveChartsCore.Kernel.Events;
using LiveChartsCore.Kernel.Sketches;
using LiveChartsCore.Measure;
using LiveChartsCore.Motion;
using LiveChartsCore.Painting;
using LiveChartsCore.Themes;
using LiveChartsCore.VisualElements;
using LiveChartsGeneratedCode;

namespace JsonTests;

/// <summary>
/// The elements that are drawn in the chart, in a tooltip, in a legend or in a data label. In C# they are classes, both must
/// write the same drawing commands.
/// </summary>
[TestClass]
public class ElementsTests
{
    private const string Triangle = "M0 0H10V10Z";

    private static readonly Dictionary<string, Delegate> s_functions = new()
    {
        ["total"] = (IEnumerable<ChartPoint> points) => $"{points.Sum(x => x.Coordinate.PrimaryValue)}",
        ["star"] = (ChartPoint point) => $"*{point.Coordinate.PrimaryValue}*",
        ["tone"] = (ChartPoint point) => point.Coordinate.PrimaryValue < 3 ? Paint("#f00") : null,
        ["first"] = (IEnumerable<ChartPoint> points) => $"{points.First().Index}",
        ["none"] = (IEnumerable<ChartPoint> points) => (Paint?)null,
        ["triangle"] = (ChartPoint point) => Triangle,
        ["green"] = (ChartPoint point) => { ((DrawnGeometry)point.Context.Visual!).Fill = Paint("#0f0"); },
        ["nothing"] = (ChartPoint point) => (string?)null,
        ["fails"] = string (ChartPoint point) => throw new InvalidOperationException("this function fails"),
        ["money"] = (double value) => $"${value}",
    };

    private const string Columns =
        """
        "series": [{ "type": "column", "name": "Mary", "values": [2, 5] }, { "type": "column", "name": "Ana", "values": [3, 1] }]
        """;

    private static CartesianChart Chart() => new()
    {
        Series = [new ColumnSeries<double> { Name = "Mary", Values = [2, 5] }, new ColumnSeries<double> { Name = "Ana", Values = [3, 1] }]
    };

    private static readonly Dictionary<string, (Func<SourceGenDrawnView> Create, string Json)> s_all = new()
    {
        ["Visuals"] = (
            () =>
            {
                var chart = Chart();
                chart.VisualElements =
                [
                    new Drawn(new RectangleGeometry { Width = 40, Height = 30, Fill = Paint("#f00") }, 100, 50),
                    new Drawn(new CircleGeometry { Width = 40, Height = 40, Stroke = Paint("#00f", 3) }, 0.5, 4, inValues: true) { ZIndex = -1 },
                    new Drawn(new VariableSVGPathGeometry { X = 7, Y = 9, Width = 40, Height = 40, Fill = Paint("#0f0"), SVGPath = Triangle }),
                    new Drawn(Label("{value} @total", "#333"), 300),
                    new Drawn(new CircleGeometry { X = 1, Y = 120, Width = 9, Height = 9, Fill = Paint("#333") }, 400),
                    new Drawn(new CircleGeometry { X = 420, Y = 1, Width = 9, Height = 9, Fill = Paint("#333") }, null, 130),
                ];
                return chart;
            },
            $$"""
            {
                {{Columns}},
                "visualElements": [
                    { "type": "visual", "x": 100, "y": 50, "element": { "type": "rectangleGeometry", "width": 40, "height": 30, "fill": "#f00" } },
                    {
                        "type": "visual", "x": 0.5, "y": 4, "locationUnit": "chartValues", "zIndex": -1,
                        "element": { "type": "circleGeometry", "width": 40, "height": 40, "stroke": { "type": "solid", "color": "#00f", "strokeThickness": 3 } }
                    },
                    { "type": "visual", "element": { "type": "variableSVGPathGeometry", "x": 7, "y": 9, "width": 40, "height": 40, "fill": "#0f0", "svgPath": "{{Triangle}}" } },
                    { "type": "visual", "x": 300, "element": {{LabelJson("{value} @total", "#333")}} },
                    { "type": "visual", "x": 400, "element": { "type": "circleGeometry", "x": 1, "y": 120, "width": 9, "height": 9, "fill": "#333" } },
                    { "type": "visual", "y": 130, "element": { "type": "circleGeometry", "x": 420, "y": 1, "width": 9, "height": 9, "fill": "#333" } }
                ]
            }
            """),

        ["AxesOfAVisual"] = (
            () =>
            {
                var chart = Chart();
                chart.XAxes = [new Axis(), new Axis { MinLimit = 0, MaxLimit = 100 }];
                chart.YAxes = [new Axis(), new Axis { MinLimit = 0, MaxLimit = 1000 }];
                chart.VisualElements = [new Drawn(new RectangleGeometry { Width = 9, Height = 9, Fill = Paint("#f00") }, 50, 500, inValues: true, axis: 1)];
                return chart;
            },
            $$"""
            {
                {{Columns}},
                "xAxes": [{}, { "minLimit": 0, "maxLimit": 100 }], "yAxes": [{}, { "minLimit": 0, "maxLimit": 1000 }],
                "visualElements": [{
                    "type": "visual", "x": 50, "y": 500, "locationUnit": "chartValues", "scalesXAt": 1, "scalesYAt": 1,
                    "element": { "type": "rectangleGeometry", "width": 9, "height": 9, "fill": "#f00" }
                }]
            }
            """),

        ["Geometries"] = (
            () =>
            {
                BoundedDrawnGeometry[] all =
                [
                    new CrossGeometry(), new DiamondGeometry(), new HeartGeometry(), new OvalGeometry(), new RoundedRectangleGeometry { BorderRadius = new(4, 4) },
                    new StarGeometry()
                ];
                var layout = new StackLayout { Orientation = ContainerOrientation.Horizontal };
                foreach (var x in all)
                {
                    (x.Width, x.Height, x.Fill) = (30, 20, Paint("#123456"));
                    layout.Children.Add((IDrawnElement<CommandsDrawingContext>)x);
                }
                layout.Children.Add(new LineGeometry { X1 = 50, Y1 = 40, Stroke = Paint("#f00", 2) });
                return new PieChart { Series = [new PieSeries<double> { Values = [2] }], VisualElements = [new Drawn(layout, 20, 20)] };
            },
            """
            {
                "chart": "pie", "series": [{ "type": "pie", "values": [2] }],
                "defaults": {
                    "crossGeometry": { "width": 30, "height": 20, "fill": "#123456" }, "diamondGeometry": { "width": 30, "height": 20, "fill": "#123456" }
                },
                "visualElements": [{
                    "type": "visual", "x": 20, "y": 20,
                    "element": {
                        "type": "stackLayout", "orientation": "horizontal",
                        "children": [
                            { "type": "crossGeometry" }, { "type": "diamondGeometry" },
                            { "type": "heartGeometry", "width": 30, "height": 20, "fill": "#123456" }, { "type": "ovalGeometry", "width": 30, "height": 20, "fill": "#123456" },
                            { "type": "roundedRectangleGeometry", "borderRadius": [4, 4], "width": 30, "height": 20, "fill": "#123456" },
                            { "type": "starGeometry", "width": 30, "height": 20, "fill": "#123456" },
                            { "type": "lineGeometry", "x1": 50, "y1": 40, "stroke": { "type": "solid", "color": "#f00", "strokeThickness": 2 } }
                        ]
                    }
                }]
            }
            """),

        ["Layouts"] = (
            () =>
            {
                var chart = Chart();
                var container = new Container { Content = Label("Hello", "#000") };
                container.Geometry.Fill = Paint("#ddd");
                container.Geometry.Stroke = Paint("#000", 3);
                chart.VisualElements =
                [
                    new Drawn(container, 300, 100),
                    new Drawn(new AbsoluteLayout { Children = [new RectangleGeometry { Width = 40, Height = 40, Fill = Paint("#888") }, new CircleGeometry { X = 10, Y = 5, Width = 9, Height = 9, Fill = Paint("#fff") }] }, 200, 100),
                    new Drawn(new TableLayout
                    {
                        HorizontalAlignment = Align.Start,
                        Padding = new(5),
                        Cells = [new(0, 0, Label("A", "#000")), new(0, 1, Label("Long", "#000")), new(2, 1, Label("C", "#000"), Align.End, Align.End)]
                    }, 20, 30)
                ];
                return chart;
            },
            $$"""
            {
                {{Columns}},
                "visualElements": [
                    {
                        "type": "visual", "x": 300, "y": 100,
                        "element": {
                            "type": "container", "content": {{LabelJson("Hello", "#000")}},
                            "geometry": { "fill": "#ddd", "stroke": { "type": "solid", "color": "#000", "strokeThickness": 3 } }
                        }
                    },
                    {
                        "type": "visual", "x": 200, "y": 100,
                        "element": {
                            "type": "absoluteLayout",
                            "children": [
                                { "type": "rectangleGeometry", "width": 40, "height": 40, "fill": "#888" },
                                { "type": "circleGeometry", "x": 10, "y": 5, "width": 9, "height": 9, "fill": "#fff" }
                            ]
                        }
                    },
                    {
                        "type": "visual", "x": 20, "y": 30,
                        "element": {
                            "type": "tableLayout", "horizontalAlignment": "start", "padding": 5,
                            "cells": [
                                { "row": 0, "column": 0, "content": {{LabelJson("A", "#000")}} }, { "row": 0, "column": 1, "content": {{LabelJson("Long", "#000")}} },
                                { "row": 2, "column": 1, "horizontalAlign": "end", "verticalAlign": "end", "content": {{LabelJson("C", "#000")}} }
                            ]
                        }
                    }
                ]
            }
            """),

        ["Map"] = (
            () => new GeoMap
            {
                VisualElements = [new GeoVisualElement(new Drawn(new CircleGeometry { Width = 14, Height = 14, Fill = Paint("#f00"), TranslateTransform = new(-7, -7) })) { Longitude = -74, Latitude = 40.7 }]
            },
            """
            {
                "chart": "map",
                "visualElements": [{
                    "type": "geoVisual", "longitude": -74, "latitude": 40.7,
                    "visual": { "type": "visual", "element": { "type": "circleGeometry", "width": 14, "height": 14, "fill": "#f00", "translateTransform": [-7, -7] } }
                }]
            }
            """),

        ["TooltipOfItems"] = Tooltip(
            (points, theme) =>
            {
                var layout = new StackLayout { Orientation = ContainerOrientation.Vertical };
                foreach (var point in points)
                    layout.Children.Add(new StackLayout
                    {
                        Orientation = ContainerOrientation.Horizontal,
                        Children = [Miniature(point), Label($"{point.Context.Series.Name}: {point.Coordinate.PrimaryValue:N2}", theme.TooltipTextPaint)]
                    });
                return layout;
            },
            $$"""
            {
                "itemTemplate": {
                    "type": "stackLayout", "orientation": "horizontal",
                    "children": [{ "type": "miniature" }, {{LabelJson("{series}: {value:N2}", "$theme.tooltipTextPaint")}}]
                }
            }
            """),

        ["TooltipBox"] = Tooltip(
            (points, theme) => new StackLayout { Children = [Label($"first {points[0].Coordinate.PrimaryValue}", theme.TooltipTextPaint)] },
            $$"""
            {
                "type": "tooltip", "wedge": 5, "wedgeThickness": 2, "borderRadius": 3, "fill": "$theme.tooltipBackgroundPaint", "easing": "bounceOut", "animationsSpeed": 500,
                "stroke": { "type": "solid", "color": "#80112233", "strokeThickness": 3 },
                "content": { "type": "stackLayout", "children": [{{LabelJson("first {value}", "$theme.tooltipTextPaint")}}] }
            }
            """,
            tooltip =>
            {
                (tooltip.Wedge, tooltip.Easing, tooltip.AnimationsSpeed) = (5, EasingFunctions.BounceOut, TimeSpan.FromMilliseconds(500));
                (tooltip.Geometry.WedgeThickness, tooltip.Geometry.BorderRadius) = (2, 3);
                tooltip.Geometry.Stroke = Paint("#80112233", 3);
            }),

        ["TooltipWithoutBox"] = Tooltip(
            (points, theme) => new AbsoluteLayout { Children = [new CircleGeometry { Width = 90, Height = 90, Fill = Paint("#333") }] },
            """
            {
                "wedge": 0, "fill": null, "stroke": null,
                "content": { "type": "absoluteLayout", "children": [{ "type": "circleGeometry", "width": 90, "height": 90, "fill": "#333" }] }
            }
            """,
            tooltip => { tooltip.Wedge = 0; tooltip.Geometry.Fill = null; }),

        // the rows below the items move down, and the ones above them do not
        ["TooltipTable"] = Tooltip(
            (points, theme) =>
            {
                var table = new TableLayout();
                _ = table.AddChild(Label($"{points.Sum(x => x.Coordinate.PrimaryValue)}", "#000"), 1 + points.Length, 1);
                _ = table.AddChild(Label("Sales", "#000"), 0, 1);
                var row = 1;
                foreach (var point in points)
                {
                    var value = point.Coordinate.PrimaryValue;
                    _ = table.AddChild(Miniature(point), row, 0);
                    _ = table.AddChild(Label($"*{value}*", value < 3 ? Paint("#f00") : theme.TooltipTextPaint), row++, 1, Align.End, Align.Start);
                }
                return table;
            },
            $$"""
            {
                "content": {
                    "type": "tableLayout",
                    "cells": [
                        { "row": 2, "column": 1, "content": {{LabelJson("@total", "#000")}} },
                        { "row": 0, "column": 1, "content": {{LabelJson("Sales", "#000")}} },
                        { "row": 1, "type": "items" }
                    ]
                },
                "itemTemplate": {
                    "type": "tableRow",
                    "cells": [
                        { "column": 0, "content": { "type": "miniature" } },
                        { "column": 1, "horizontalAlign": "end", "verticalAlign": "start", "content": {{LabelJson("@star", "@tone")}} }
                    ]
                }
            }
            """),

        ["LegendOfItems"] = Legend(
            (series, theme) =>
            {
                var layout = new StackLayout { Orientation = ContainerOrientation.Vertical, Children = [Label("Sellers", theme.LegendTextPaint)] };
                var i = 0;
                foreach (var x in series)
                {
                    var miniature = (BoundedDrawnGeometry)x.GetMiniatureGeometry(null);
                    miniature.Height = 40;
                    layout.Children.Add(new StackLayout { Children = [(IDrawnElement<CommandsDrawingContext>)miniature, Label($"{i++} {x.Name}", theme.LegendTextPaint)] });
                }
                return layout;
            },
            $$"""
            {
                "content": { "type": "stackLayout", "orientation": "vertical", "children": [{{LabelJson("Sellers", "$theme.legendTextPaint")}}, { "type": "items" }] },
                "itemTemplate": { "type": "stackLayout", "children": [{ "type": "miniature", "height": 40 }, {{LabelJson("{index} {series}", "$theme.legendTextPaint")}}] }
            }
            """),

        ["DataLabels"] = (
            () =>
            {
                var series = new ColumnSeries<double, RoundedRectangleGeometry, SvgLabel> { Name = "Mary", Values = [2, 5], DataLabelsPaint = Paint("#00f"), DataLabelsSize = 9 };
                series.PointMeasured += point =>
                {
                    point.Label!.Path = Triangle;
                    point.Label.Name = $"Mary {point.Model}";
                    point.Label.TranslateTransform = new(-25, -20);
                };
                return new CartesianChart { Series = [series] };
            },
            $$"""
            {
                "series": [{
                    "type": "column", "name": "Mary", "values": [2, 5], "dataLabelsPaint": "#00f", "dataLabelsSize": 9,
                    "dataLabel": {
                        "translateTransform": [-25, -20],
                        "content": {
                            "type": "absoluteLayout",
                            "children": [
                                { "type": "variableSVGPathGeometry", "width": 50, "height": 50, "fill": "#eee", "svgPath": "{{Triangle}}" },
                                { "type": "labelGeometry", "y": -26, "text": "{series} {value}", "paint": "#333", "horizontalAlign": "start", "verticalAlign": "start" }
                            ]
                        }
                    }
                }]
            }
            """),
    };

    public static IEnumerable<object[]> Names => s_all.Keys.Select(x => new object[] { x });

    [TestMethod]
    [DynamicData(nameof(Names))]
    public void TheJsonIsTheSameAsTheClasses(string name)
    {
        try
        {
            var (create, json) = s_all[name];
            var expected = Frames.Get(create);
            var actual = Frames.Get(() => JsonChart.Load(json, s_functions).View);

            for (var i = 0; i < expected.Length; i++) CollectionAssert.AreEqual(expected[i], actual[i], $"frame {i}");

            // the test would be useless if the elements were not there
            var plain = Frames.Get(() => name == "Map" ? new GeoMap() : name == "Geometries" ? new PieChart { Series = [new PieSeries<double> { Values = [2] }] } : Chart());
            CollectionAssert.AreNotEqual(plain[^1], actual[^1]);
        }
        finally
        {
            CoreMotionCanvas.DebugElapsedMilliseconds = -1;
        }
    }

    [TestMethod]
    [DataRow("\"text\": \"{model.city} {model.none}\"", "Tokyo ")]
    [DataRow("\"text\": \"{label} {valueLabel}\"", "Monday $37")]
    [DataRow("\"text\": \"{{{value}}}\"", "{37}")]
    [DataRow("\"text\": \"@nothing\"", "")]
    [DataRow("\"text\": \"@\"", "@")]
    public void ATextHasTheValuesOfThePoint(string text, string expected)
    {
        var chart = Shown(
            $$"""
            {
                "series": [{ "type": "column", "mapping": { "y": "model.people" }, "values": [{ "city": "Tokyo", "people": 37, "none": null }] }],
                "xAxes": [{ "labels": ["Monday"] }], "yAxes": [{ "labeler": "@money" }],
                "tooltip": { "itemTemplate": { "type": "labelGeometry", "paint": "#000", {{text}} } }
            }
            """);

        Assert.AreEqual(expected, TooltipLabel(chart).Text);
    }

    [TestMethod]
    public void ATooltipUsesTheCultureOfTheChart()
    {
        var chart = Shown($$"""{ "culture": "es-ES", "series": [{ "type": "column", "values": [1234.5] }], "tooltip": { "itemTemplate": { "type": "labelGeometry", "paint": "#000", "text": "{value:N2}" } } }""");

        Assert.AreEqual("1.234,50", TooltipLabel(chart).Text);
    }

    [TestMethod]
    public void AShapeCanBeInTheDataOfThePoint()
    {
        var chart = Shown(
            """
            {
                "series": [{ "type": "column", "mapping": { "y": "model.y" }, "values": [{ "y": 1, "shape": "M0 0H10V10Z" }] }],
                "tooltip": { "itemTemplate": { "type": "variableSVGPathGeometry", "svgPath": "{model.shape}" } }
            }
            """);

        Assert.AreEqual(Triangle, ((VariableSVGPathGeometry)TooltipItem(chart)).SVGPath);
    }

    [TestMethod]
    public void AShapeCanBeAFunction()
    {
        var chart = Shown("""{ "series": [{ "type": "column", "values": [5] }], "tooltip": { "itemTemplate": { "type": "variableSVGPathGeometry", "svgPath": "@triangle", "fill": "@tone" } } }""");
        var shape = (VariableSVGPathGeometry)TooltipItem(chart);

        Assert.AreEqual(Triangle, shape.SVGPath);
        Assert.IsNull(shape.Fill, "only a text has always a paint");
    }

    /// <summary>The functions do not run when the JSON is read, there are no points yet.</summary>
    [TestMethod]
    public void AFunctionCanUseTheFirstPoint()
    {
        var chart = Shown(
            """
            {
                "series": [{ "type": "column", "values": [5] }],
                "tooltip": { "content": { "type": "stackLayout", "children": [{ "type": "labelGeometry", "paint": "#000", "text": "@first" }] } },
                "title": { "type": "label", "text": "{value} is only a text here" }
            }
            """);

        Assert.AreEqual("0", TooltipLabel(chart).Text);
        Assert.AreEqual("\"{value} is only a text here\"", chart.Apply("""{ "op": "get", "path": "title.text" }"""));
    }

    [TestMethod]
    public void AMiniatureHasTheColorOfItsPoint()
    {
        var chart = Shown("""{ "series": [{ "type": "column", "values": [5], "pointMeasured": "@green" }], "tooltip": { "itemTemplate": { "type": "miniature" } } }""");

        Assert.AreEqual(new LvcColor(0, 255, 0), ((SolidColorPaint)TooltipItem(chart).Fill!).Color);
    }

    /// <summary>The symbol of a line without shapes is a line, it has no height.</summary>
    [TestMethod]
    [DataRow("""{ "type": "line", "geometrySize": 0, "values": [5] }""")]
    [DataRow("""{ "type": "candlesticks", "modelType": "financialPointI", "values": [{ "high": 4, "open": 3, "close": 2, "low": 1 }] }""")]
    [DataRow("""{ "type": "heat", "values": [[0, 0, 5]] }""")]
    [DataRow("""{ "type": "rangeColumn", "modelType": "rangeValue", "values": [{ "low": 1, "high": 5 }] }""")]
    [DataRow("""{ "type": "box", "modelType": "boxValue", "values": [{ "max": 5, "thirdQuartile": 4, "firstQuartile": 2, "min": 1, "median": 3 }] }""")]
    public void AnySeriesHasAMiniature(string series)
    {
        var chart = Shown($$"""{ "series": [{{series}}], "tooltip": { "itemTemplate": { "type": "miniature", "height": 40, "opacity": 0.5 } } }""");

        Assert.AreEqual(0.5f, TooltipItem(chart).Opacity);
    }

    /// <summary>A text has a paint when the function has none: the one of the theme, or the one of the label.</summary>
    [TestMethod]
    public void ATextAlwaysHasAPaint()
    {
        var chart = Shown("""{ "series": [{ "type": "column", "values": [5] }], "tooltip": { "itemTemplate": { "type": "labelGeometry", "text": "a", "paint": "@tone" } } }""");
        var theme = ((IChartView)chart.View).CoreChart.GetTheme();
        Assert.AreSame(theme.TooltipTextPaint, TooltipLabel(chart).Paint);

        chart = Shown("""{ "series": [{ "type": "column", "values": [5] }], "tooltip": { "content": { "type": "stackLayout", "children": [{ "type": "labelGeometry", "text": "a", "paint": "@none" }] } } }""");
        Assert.IsNotNull(TooltipLabel(chart).Paint);

        try
        {
            string Json(string paint) => $$"""{ "series": [{ "type": "column", "values": [5], "dataLabelsPaint": "#123456", "dataLabel": { "content": { "type": "labelGeometry", {{paint}} "text": "a" } } }] }""";
            var expected = Frames.Get(() => JsonChart.Load(Json("\"paint\": \"#123456\",")).View);

            CollectionAssert.AreEqual(expected[2], Frames.Get(() => JsonChart.Load(Json(string.Empty)).View)[2]);
            CollectionAssert.AreEqual(expected[2], Frames.Get(() => JsonChart.Load(Json("\"paint\": \"@tone\","), s_functions).View)[2]);
        }
        finally
        {
            CoreMotionCanvas.DebugElapsedMilliseconds = -1;
        }
    }

    [TestMethod]
    public void AHiddenSeriesIsNotInTheLegend()
    {
        var chart = Shown(
            """
            {
                "legendPosition": "right",
                "series": [{ "type": "column", "name": "A", "values": [1], "isVisibleAtLegend": false }, { "type": "column", "name": "B", "values": [1] }],
                "legend": { "itemTemplate": { "type": "labelGeometry", "paint": "#000", "text": "{series} {index} {visible}" } }
            }
            """);

        var items = ((StackLayout)((JsonLegend)((SourceGenChart)chart.View).Legend!).Content!).Children;
        Assert.AreEqual("B 0 True", ((LabelGeometry)items.Single()).Text);
    }

    [TestMethod]
    public void TheDefaultContentIsStillThere()
    {
        try
        {
            var expected = Frames.Get(() => { var x = Chart(); x.LegendPosition = LegendPosition.Right; x.Tooltip = new DefaultTooltip { Wedge = 20 }; return x; });
            var actual = Frames.Get(() => JsonChart.Load($$"""{ {{Columns}}, "legendPosition": "right", "tooltip": { "wedge": 20 }, "legend": {} }""").View);

            CollectionAssert.AreEqual(expected[^1], actual[^1]);
        }
        finally
        {
            CoreMotionCanvas.DebugElapsedMilliseconds = -1;
        }
    }

    [TestMethod]
    public void APointerPressesAVisual()
    {
        var pressed = 0;
        var chart = JsonChart.Load(
            """
            {
                "series": [{ "type": "column", "values": [1] }],
                "visualElements": [{ "type": "visual", "x": 100, "y": 50, "pointerDown": "@press", "element": { "type": "rectangleGeometry", "width": 40, "height": 40, "fill": "#f00" } }]
            }
            """,
            new Dictionary<string, Delegate> { ["press"] = (IInteractable visual, VisualElementEventArgs args) => { pressed++; } });

        _ = Frames.Get(() => chart.View);
        ((SourceGenChart)chart.View).PointerDown(120, 70);
        ((SourceGenChart)chart.View).PointerDown(300, 70);

        Assert.AreEqual(1, pressed);
    }

    [TestMethod]
    public void AVisualCanChange()
    {
        try
        {
            CartesianChart csharp = null!;
            var visual = new Drawn(new StackLayout { Children = [Label("a", "#000"), new RectangleGeometry { Width = 9, Height = 9, Fill = Paint("#f00") }] }, 10, 10);
            var expected = Frames.Get(
                () => { csharp = Chart(); csharp.VisualElements = [visual]; return csharp; },
                () =>
                {
                    var layout = (StackLayout)visual.Element;
                    visual.X = 200;
                    ((LabelGeometry)layout.Children[0]).Text = "b";
                    ((RectangleGeometry)layout.Children[1]).Fill = Paint("#0f0");
                });

            JsonChart chart = null!;
            var actual = Frames.Get(
                () => (chart = JsonChart.Load(
                    $$"""
                    {
                        {{Columns}},
                        "visualElements": [{
                            "type": "visual", "id": "v", "x": 10, "y": 10,
                            "element": { "type": "stackLayout", "children": [{{LabelJson("a", "#000")}}, { "type": "rectangleGeometry", "width": 9, "height": 9, "fill": "#f00" }] }
                        }]
                    }
                    """)).View,
                () => chart.Apply(
                    """
                    [
                        { "op": "set", "target": "v", "path": "x", "value": 200 },
                        { "op": "set", "target": "v", "path": "element.children[0].text", "value": "b" },
                        { "op": "set", "target": "v", "path": "element.children[1].fill", "value": "#0f0" }
                    ]
                    """));

            for (var i = 0; i < expected.Length; i++) CollectionAssert.AreEqual(expected[i], actual[i], $"frame {i}");
            Assert.AreEqual("\"b\"", chart.Apply("""{ "op": "get", "target": "v", "path": "element.children[0].text" }"""));
        }
        finally
        {
            CoreMotionCanvas.DebugElapsedMilliseconds = -1;
        }
    }

    /// <summary>The cells of a table, and the parts of a container and of a place of a map.</summary>
    [TestMethod]
    public void ThePartsOfAnElementCanChange()
    {
        var chart = JsonChart.Load(
            """
            {
                "chart": "map",
                "visualElements": [{
                    "type": "geoVisual",
                    "visual": { "type": "visual", "id": "v", "element": { "type": "container", "geometry": { "fill": "#f00" }, "content": { "type": "tableLayout", "cells": [{ "row": 0, "column": 0, "content": { "type": "circleGeometry" } }] } } }
                }]
            }
            """);

        _ = chart.Apply("""{ "op": "set", "path": "visualElements[0].visual.element.geometry.fill", "value": "#0f0" }""");
        Assert.AreEqual("\"#00ff00\"", chart.Apply("""{ "op": "get", "target": "v", "path": "element.geometry.fill.color" }"""));

        _ = chart.Apply("""{ "op": "set", "target": "v", "path": "element.content.cells", "value": [{ "row": 1, "column": 1, "content": { "type": "starGeometry" } }] }""");
        var table = (TableLayout)((Container)chart.Get<JsonVisual>("v").GetElement()).Content!;
        Assert.IsInstanceOfType<StarGeometry>(table.Cells.Single().Drawable);

        // the id of a visual that is not in the chart can be used again
        _ = chart.Apply("""{ "op": "removeAt", "path": "visualElements", "index": 0 }""");
        _ = Assert.ThrowsExactly<JsonChartException>(() => chart.Get<JsonVisual>("v"));
        _ = chart.Apply("""{ "op": "add", "path": "visualElements", "value": { "type": "geoVisual", "visual": { "type": "visual", "id": "v", "element": { "type": "starGeometry" } } } }""");
        Assert.IsNotNull(chart.Get<JsonVisual>("v"));
    }

    [TestMethod]
    public void ATooltipCanBeReplaced()
    {
        var chart = Shown("""{ "series": [{ "type": "column", "values": [5] }], "tooltip": { "id": "t", "itemTemplate": { "type": "labelGeometry", "paint": "#000", "text": "a" } } }""");
        Assert.AreEqual("a", TooltipLabel(chart).Text);

        _ = chart.Apply("""[{ "op": "set", "target": "t", "path": "wedge", "value": 3 }, { "op": "get", "target": "t", "path": "wedge" }]""");
        Assert.AreEqual(3, chart.Get<DefaultTooltip>("t").Wedge);

        _ = chart.Apply("""{ "op": "set", "path": "tooltip", "value": { "id": "t", "itemTemplate": { "type": "labelGeometry", "paint": "#000", "text": "b" } } }""");
        Assert.IsNull(chart.Get<DefaultTooltip>("t").Content);
    }

    private const string Item = "\"itemTemplate\": { \"type\": \"circleGeometry\" }";

    [TestMethod]
    [DataRow("""{ "visualElements": [{ "type": "visual" }] }""", "visualElements[0]", "it needs \"element\"")]
    [DataRow("""{ "visualElements": [{ "type": "circleGeometry" }] }""", "visualElements[0]", "a \"circleGeometry\" can not be here")]
    [DataRow("""{ "visualElements": [{ "type": "visual", "element": { "type": "axis" } }] }""", "visualElements[0].element", "a \"axis\" can not be here")]
    [DataRow("""{ "visualElements": [{ "type": "visual", "element": { "width": 1 } }] }""", "visualElements[0].element", "it needs a \"type\"")]
    [DataRow("""{ "visualElements": [{ "type": "visual", "element": { "type": "circleGeometry", "size": 1 } }] }""", "visualElements[0].element.size", "there is no property with this name in \"circleGeometry\"")]
    [DataRow("""{ "visualElements": [{ "type": "visual", "element": { "type": "circleGeometry", "id": "a" } }] }""", "visualElements[0].element.id", "there is no property with this name")]
    [DataRow("""{ "visualElements": [{ "type": "visual", "element": { "type": "variableSVGPathGeometry", "svgPath": "what" } }] }""", "visualElements[0].element.svgPath", "\"what\" is not a SVG path")]
    [DataRow("""{ "visualElements": [{ "type": "visual", "element": { "type": "labelGeometry", "text": "a" } }] }""", "visualElements[0].element", "a text needs a \"paint\"")]
    [DataRow("""{ "tooltip": { "itemTemplate": { "type": "labelGeometry", "text": "a" } } }""", "tooltip.itemTemplate", "a text needs a \"paint\"")]
    [DataRow("""{ "visualElements": [{ "type": "visual", "element": { "type": "container" } }] }""", "visualElements[0].element", "it needs \"content\"")]
    [DataRow("""{ "visualElements": [{ "type": "visual", "element": { "type": "miniature" } }] }""", "visualElements[0].element", "a \"miniature\" is the symbol of a series")]
    [DataRow("""{ "visualElements": [{ "type": "visual", "element": { "type": "stackLayout", "children": [{ "type": "items" }] } }] }""", "visualElements[0].element.children[0]", "\"items\" is only for the \"content\"")]
    [DataRow("""{ "visualElements": [{ "type": "visual", "element": { "type": "stackLayout", "children": {} } }] }""", "visualElements[0].element.children", "{} is not a list")]
    [DataRow("""{ "visualElements": [{ "type": "visual", "element": { "type": "tableLayout", "cells": [{ "row": -1, "column": 0, "content": { "type": "circleGeometry" } }] } }] }""", "visualElements[0].element.cells[0].row", "-1 is not a position")]
    [DataRow("""{ "visualElements": [{ "type": "visual", "element": { "type": "tableLayout", "cells": [{ "row": 0, "content": { "type": "circleGeometry" } }] } }] }""", "visualElements[0].element.cells[0]", "it needs \"column\"")]
    [DataRow("""{ "visualElements": [{ "type": "visual", "element": { "type": "tableLayout", "cells": [{ "row": 0, "col": 0 }] } }] }""", "visualElements[0].element.cells[0]", "\"col\" is not one of its names: row, column, content")]
    [DataRow("""{ "visualElements": [{ "type": "geoVisual", "visual": { "type": "visual", "element": { "type": "circleGeometry" } } }] }""", "visualElements[0]", "a \"geoVisual\" needs \"chart\": \"map\"")]
    [DataRow("""{ "chart": "map", "visualElements": [{ "type": "geoVisual", "visual": { "type": "visual", "pointerDown": "@tone", "element": { "type": "circleGeometry" } } }] }""", "visualElements[0].visual.pointerDown", "it must be a Action<IInteractable, VisualElementEventArgs>")]
    [DataRow("""{ "chart": "pie", "visualElements": [{ "type": "visual", "locationUnit": "chartValues", "element": { "type": "circleGeometry" } }] }""", "visualElements[0].locationUnit", "only in a cartesian chart")]
    [DataRow("""{ "tooltip": { "color": "#f00" } }""", "tooltip", "\"color\" is not one of its names: id, content, itemTemplate, ")]
    [DataRow("""{ "tooltip": { "fill": "@tone" } }""", "tooltip.fill", "\"@tone\" can not be here")]
    [DataRow("""{ "tooltip": { "fill": "$theme.text" } }""", "tooltip.fill", "\"$theme.text\" is not a paint of the theme: tooltipTextPaint, ")]
    [DataRow("""{ "tooltip": { "content": { "type": "circleGeometry" } } }""", "tooltip.content", "it is a layout: stackLayout, ")]
    [DataRow("""{ "tooltip": { "content": { "type": "stackLayout" }, """ + Item + " } }", "tooltip", "the \"itemTemplate\" is not used")]
    [DataRow("""{ "tooltip": { "content": { "type": "stackLayout", "children": [{ "type": "items" }] } } }""", "tooltip.content.children[0]", "that has an \"itemTemplate\"")]
    [DataRow("""{ "tooltip": { "content": { "type": "items" }, """ + Item + " } }", "tooltip.content", "\"items\" is one of the \"children\"")]
    [DataRow("""{ "tooltip": { "content": { "type": "stackLayout", "children": [{ "type": "items", "row": 1 }] }, """ + Item + " } }", "tooltip.content.children[0]", "\"row\" is not one of its names")]
    [DataRow("""{ "tooltip": { "content": { "type": "tableLayout", "cells": [{ "row": 0, "type": "items" }] }, """ + Item + " } }", "tooltip.itemTemplate", "the items of a table are rows")]
    [DataRow("""{ "tooltip": { "itemTemplate": { "type": "tableRow", "cells": [] } } }""", "tooltip.itemTemplate", "a \"tableRow\" is the \"itemTemplate\" when")]
    [DataRow("""{ "tooltip": { "itemTemplate": { "type": "stackLayout", "children": [{ "type": "items" }] } } }""", "tooltip.itemTemplate.children[0]", "\"items\" is only for the \"content\"")]
    [DataRow("""{ "tooltip": { "itemTemplate": { "type": "labelGeometry", "text": "{valu}" } } }""", "tooltip.itemTemplate.text", "\"{valu}\" is not one of its values: value, ")]
    [DataRow("""{ "tooltip": { "itemTemplate": { "type": "labelGeometry", "text": "@totl" } } }""", "tooltip.itemTemplate.text", "there is no \"totl\" in the functions")]
    [DataRow("""{ "tooltip": { "itemTemplate": { "type": "labelGeometry", "text": "@total" } } }""", "tooltip.itemTemplate.text", "it must be a Func<ChartPoint, string>")]
    [DataRow("""{ "tooltip": { "itemTemplate": { "type": "labelGeometry", "paint": "@star" } } }""", "tooltip.itemTemplate.paint", "it must be a Func<ChartPoint, Paint>")]
    [DataRow("""{ "tooltip": { "content": { "type": "stackLayout", "children": [{ "type": "labelGeometry", "text": "@star" }] } } }""", "tooltip.content.children[0].text", "it must be a Func<IEnumerable<ChartPoint>, string>")]
    [DataRow("""{ "tooltip": { "content": { "type": "stackLayout", "children": [{ "type": "miniature" }] } } }""", "tooltip.content.children[0]", "a \"miniature\" is the symbol of a series")]
    [DataRow("""{ "tooltip": { "itemTemplate": { "type": "miniature", "size": 1 } } }""", "tooltip.itemTemplate.size", "there is no property with this name in \"miniature\"")]
    [DataRow("""{ "tooltip": { "itemTemplate": { "type": "labelGeometry", "textSize": "{value}" } } }""", "tooltip.itemTemplate.textSize", "\"{value}\" is not a number")]
    [DataRow("""{ "tooltip": { "type": "legend" } }""", "tooltip", "a \"legend\" can not be here")]
    [DataRow("""{ "legend": { "wedge": 1 } }""", "legend", "\"wedge\" is not one of its names")]
    [DataRow("""{ "legend": { "itemTemplate": { "type": "labelGeometry", "text": "{value}" } } }""", "legend.itemTemplate.text", "\"{value}\" is not one of its values: series, visible, index")]
    [DataRow("""{ "legend": { "itemTemplate": { "type": "labelGeometry", "text": "@star" } } }""", "legend.itemTemplate.text", "the functions are for the points")]
    [DataRow("""{ "legend": { "content": { "type": "stackLayout", "children": [{ "type": "labelGeometry", "text": "{series}" }] } } }""", "legend.content.children[0].text", "there are no values here")]
    [DataRow("""{ "chart": "map", "legend": {} }""", "legend", "the legend of a map is a \"heatLegend\"")]
    [DataRow("""{ "series": [{ "type": "line", "dataLabel": { "content": { "type": "labelGeometry", "text": "{valu}" } } }] }""", "series[0].dataLabel.content.text", "\"{valu}\" is not one of its values")]
    [DataRow("""{ "series": [{ "type": "line", "dataLabel": { "size": 1 } }] }""", "series[0].dataLabel.size", "there is no property with this name")]
    [DataRow("""{ "chart": "treemap", "series": [{ "type": "treemap", "dataLabel": {} }] }""", "series[0].dataLabel", "this series has no \"dataLabel\"")]
    [DataRow("""{ "chart": "sankey", "series": [{ "type": "sankey", "dataLabel": {} }] }""", "series[0].dataLabel", "this series has no \"dataLabel\"")]
    public void AMistakeIsAnError(string json, string path, string message)
    {
        var error = Assert.ThrowsExactly<JsonChartException>(() => JsonChart.Load(json, s_functions));

        Assert.AreEqual(path, error.Path);
        Assert.Contains(message, error.Message);
    }

    [TestMethod]
    public void APlaceOfAMapHasNoPointerDown()
    {
        var error = Assert.ThrowsExactly<JsonChartException>(() => JsonChart.Load(
            """{ "chart": "map", "visualElements": [{ "type": "geoVisual", "visual": { "type": "visual", "pointerDown": "@press", "element": { "type": "circleGeometry" } } }] }""",
            new Dictionary<string, Delegate> { ["press"] = (IInteractable visual, VisualElementEventArgs args) => { } }));

        Assert.Contains("LiveCharts has no \"pointerDown\" in the places of a map", error.Message);
    }

    /// <summary>The error of a function says which text it was writing.</summary>
    [TestMethod]
    public void AFunctionThatFailsSaysWhere()
    {
        var error = Assert.ThrowsExactly<JsonChartException>(() => Shown(
            """{ "series": [{ "type": "column", "values": [5] }], "tooltip": { "itemTemplate": { "type": "stackLayout", "children": [{ "type": "labelGeometry", "paint": "#000", "text": "@fails" }] } } }"""));

        Assert.AreEqual("tooltip.itemTemplate.children[0].text", error.Path);
        Assert.Contains("this function fails", error.Message);
    }

    [TestMethod]
    [DataRow("tooltip.content")]
    [DataRow("tooltip.fill")]
    [DataRow("legend.itemTemplate")]
    [DataRow("series[0].dataLabel")]
    [DataRow("visualElements[0].element")]
    public void WhatCanNotChangeSaysWhatToDo(string path)
    {
        var chart = JsonChart.Load(
            """{ "series": [{ "type": "line" }], "tooltip": {}, "legend": {}, "visualElements": [{ "type": "visual", "element": { "type": "circleGeometry" } }] }""");

        var error = Assert.ThrowsExactly<JsonChartException>(() => chart.Apply($$"""{ "op": "set", "path": "{{path}}", "value": {} }"""));
        Assert.Contains("can not change, set a new object", error.Message);
    }

    #region the same in C#

    private static SolidColorPaint Paint(string color, float thickness = 1) => new(LvcColor.Parse(color)) { StrokeThickness = thickness };

    private static LabelGeometry Label(string text, string color) => Label(text, Paint(color));

    private static LabelGeometry Label(string text, Paint? paint) =>
        new() { Text = text, Paint = paint, TextSize = 15, Padding = new(8, 4), HorizontalAlign = Align.Start, VerticalAlign = Align.Start };

    private static string LabelJson(string text, string paint) =>
        $$"""{ "type": "labelGeometry", "text": "{{text}}", "paint": "{{paint}}", "textSize": 15, "padding": [8, 4], "horizontalAlign": "start", "verticalAlign": "start" }""";

    private static IDrawnElement<CommandsDrawingContext> Miniature(ChartPoint point) =>
        (IDrawnElement<CommandsDrawingContext>)point.Context.Series.GetMiniatureGeometry(point);

    private static (Func<SourceGenDrawnView>, string) Tooltip(
        Func<ChartPoint[], Theme, Layout<CommandsDrawingContext>> layout, string json, Action<DefaultTooltip>? initialize = null) =>
        (() => { var chart = Chart(); chart.Tooltip = new CustomTooltip(layout, initialize); return chart; }, $$"""{ {{Columns}}, "tooltip": {{json}} }""");

    private static (Func<SourceGenDrawnView>, string) Legend(Func<IEnumerable<ISeries>, Theme, Layout<CommandsDrawingContext>> layout, string json) =>
        (() => { var chart = Chart(); chart.LegendPosition = LegendPosition.Right; chart.Legend = new CustomLegend(layout); return chart; },
            $$"""{ {{Columns}}, "legendPosition": "right", "legend": {{json}} }""");

    private static JsonChart Shown(string json)
    {
        try
        {
            var chart = JsonChart.Load(json, s_functions);
            _ = Frames.Get(() => chart.View);
            return chart;
        }
        finally
        {
            CoreMotionCanvas.DebugElapsedMilliseconds = -1;
        }
    }

    private static IDrawnElement TooltipItem(JsonChart chart) =>
        ((StackLayout)((DefaultTooltip)((SourceGenChart)chart.View).Tooltip!).Content!).Children.Single();

    private static LabelGeometry TooltipLabel(JsonChart chart) => (LabelGeometry)TooltipItem(chart);

    private sealed class Drawn(IDrawnElement element, double? x = null, double? y = null, bool inValues = false, int axis = 0) : Visual
    {
        public IDrawnElement Element => element;

        public double? X { get; set; } = x;

        protected internal override IDrawnElement? DrawnElement => element;

        protected override void Measure(Chart chart)
        {
            var place = new LvcPointD(X ?? element.X, y ?? element.Y);
            if (inValues) place = ((ICartesianChartView)chart.View).ScaleDataToPixels(place, axis, axis);
            if (X is not null) element.X = (float)place.X;
            if (y is not null) element.Y = (float)place.Y;
        }
    }

    private sealed class CustomTooltip(Func<ChartPoint[], Theme, Layout<CommandsDrawingContext>> layout, Action<DefaultTooltip>? initialize) : DefaultTooltip
    {
        private bool _isReady;

        public override void Show(IEnumerable<ChartPoint> foundPoints, Chart chart)
        {
            // the base class uses the speed and the easing in Initialize
            if (!_isReady && initialize is not null) initialize(this);
            _isReady = true;
            base.Show(foundPoints, chart);
        }

        protected override void Initialize(Chart chart)
        {
            base.Initialize(chart);
            initialize?.Invoke(this);
        }

        protected override Layout<CommandsDrawingContext> GetLayout(IEnumerable<ChartPoint> foundPoints, Chart chart) =>
            layout([.. foundPoints], chart.GetTheme());
    }

    private sealed class CustomLegend(Func<IEnumerable<ISeries>, Theme, Layout<CommandsDrawingContext>> layout) : DefaultLegend
    {
        protected override Layout<CommandsDrawingContext> GetLayout(Chart chart) => layout(chart.Series, chart.GetTheme());
    }

    private sealed class SvgLabel : LabelGeometry
    {
        public string Path { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public override void Draw(CommandsDrawingContext context)
        {
            var layout = new AbsoluteLayout
            {
                X = X,
                Y = Y,
                Children =
                [
                    new VariableSVGPathGeometry { Width = 50, Height = 50, Fill = ElementsTests.Paint("#eee"), SVGPath = Path },
                    new LabelGeometry { Y = -26, Text = Name, Paint = ElementsTests.Paint("#333"), HorizontalAlign = Align.Start, VerticalAlign = Align.Start }
                ]
            };

            layout.Draw(context);
        }
    }

    #endregion
}
