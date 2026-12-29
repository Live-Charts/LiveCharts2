using LiveChartsCore;
using LiveChartsCore.Defaults;
using LiveChartsCore.Drawing;
using LiveChartsCore.DrawCommands;
using LiveChartsCore.DrawCommands.Drawing.Geometries;
using LiveChartsCore.DrawCommands.Extensions;
using LiveChartsCore.DrawCommands.Painting;
using LiveChartsCore.DrawCommands.Painting.Effects;
using LiveChartsCore.DrawCommands.Painting.ImageFilters;
using LiveChartsCore.DrawCommands.VisualElements;
using LiveChartsCore.Geo;
using LiveChartsCore.Measure;
using LiveChartsGeneratedCode;

namespace JsonTests;

/// <summary>The same charts in C# and in JSON.</summary>
public static class Charts
{
    private static readonly DateTime s_day = new(2026, 1, 1);

    private static SolidColorPaint Paint(string color, float thickness = 1) => new(LvcColor.Parse(color), thickness);

    private static CartesianChart Cartesian(params ISeries[] series) => new() { Series = series };

    public static Dictionary<string, (Func<SourceGenDrawnView> Create, string Json)> All { get; } = new()
    {
        ["Column"] = (
            () => Cartesian(
                new ColumnSeries<double> { Name = "Mary", Values = [2, 5, 4] },
                new ColumnSeries<double> { Name = "Ana", Values = [3, 1, 6], Fill = Paint("#80f44336"), Rx = 10, Ry = 10, MaxBarWidth = 30 }),
            """
            {
                "series": [
                    { "type": "column", "name": "Mary", "values": [2, 5, 4] },
                    { "type": "column", "name": "Ana", "values": [3, 1, 6], "fill": "#80f44336", "rx": 10, "ry": 10, "maxBarWidth": 30 }
                ]
            }
            """),

        ["Row"] = (
            () => Cartesian(new RowSeries<double> { Values = [2, 5, 4], Stroke = Paint("#000", 3), Fill = null }),
            """{ "series": [{ "type": "row", "values": [2, 5, 4], "fill": null, "stroke": { "type": "solid", "color": "#000", "strokeThickness": 3 } }] }"""),

        ["Line"] = (
            () => Cartesian(new LineSeries<double?>
            {
                Values = [2, 5, null, 4, 6],
                LineSmoothness = 0,
                GeometrySize = 20,
                GeometryFill = Paint("#fff"),
                AnimationsSpeed = TimeSpan.FromMilliseconds(500),
                DataLabelsPaint = Paint("#333"),
                DataLabelsSize = 12,
                DataLabelsPosition = DataLabelsPosition.Top
            }),
            """
            {
                "series": [{
                    "type": "line", "values": [2, 5, null, 4, 6], "lineSmoothness": 0, "geometrySize": 20, "geometryFill": "#fff",
                    "animationsSpeed": "0:0:0.5", "dataLabelsPaint": "#333", "dataLabelsSize": 12, "dataLabelsPosition": "top"
                }]
            }
            """),

        ["Shapes"] = (
            () => Cartesian(
                new LineSeries<double, StarGeometry> { Values = [2, 5, 4] },
                new ScatterSeries<ObservablePoint, HeartGeometry> { Values = [new(0, 1), new(1, 2)], GeometrySize = 40 },
                new ColumnSeries<double, DiamondGeometry> { Values = [1, 2, 3] },
                new ColumnSeries<double, VariableSVGPathGeometry> { Values = [3, 2, 1], GeometrySvg = "M0 0H10V10Z" }),
            """
            {
                "series": [
                    { "type": "line", "values": [2, 5, 4], "geometry": "star" },
                    { "type": "scatter", "values": [[0, 1], [1, 2]], "geometry": "heart", "geometrySize": 40 },
                    { "type": "column", "values": [1, 2, 3], "geometry": "diamond" },
                    { "type": "column", "values": [3, 2, 1], "geometrySvg": "M0 0H10V10Z" }
                ]
            }
            """),

        ["MoreShapes"] = (
            () => Cartesian(
                new ScatterSeries<double, CircleGeometry> { Values = [1] },
                new ScatterSeries<double, CrossGeometry> { Values = [2] },
                new ScatterSeries<double, OvalGeometry> { Values = [3] },
                new ScatterSeries<double, RectangleGeometry> { Values = [4] },
                new ScatterSeries<double, RoundedRectangleGeometry> { Values = [5] }),
            """
            {
                "series": [
                    { "type": "scatter", "values": [1], "geometry": "circle" }, { "type": "scatter", "values": [2], "geometry": "cross" },
                    { "type": "scatter", "values": [3], "geometry": "oval" }, { "type": "scatter", "values": [4], "geometry": "rectangle" },
                    { "type": "scatter", "values": [5], "geometry": "roundedRectangle" }
                ]
            }
            """),

        ["Areas"] = (
            () => Cartesian(
                new StackedAreaSeries<double> { Values = [2, 5, 4] },
                new StackedAreaSeries<double> { Values = [1, 2, 3] },
                new StepLineSeries<double> { Values = [9, 7, 8] }),
            """
            {
                "series": [
                    { "type": "stackedArea", "values": [2, 5, 4] },
                    { "type": "stackedArea", "values": [1, 2, 3] },
                    { "type": "stepLine", "values": [9, 7, 8] }
                ]
            }
            """),

        ["StepAreas"] = (
            () => Cartesian(
                new StackedStepAreaSeries<double> { Values = [2, 5, 4] },
                new StackedStepAreaSeries<double> { Values = [1, 2, 3] }),
            """{ "series": [{ "type": "stackedStepArea", "values": [2, 5, 4] }, { "type": "stackedStepArea", "values": [1, 2, 3] }] }"""),

        ["StackedColumns"] = (
            () => Cartesian(
                new StackedColumnSeries<double> { Values = [2, 5, 4], StackGroup = 0 },
                new StackedColumnSeries<double> { Values = [1, 2, 3], StackGroup = 0 },
                new StackedColumnSeries<double> { Values = [4, 4, 4], StackGroup = 1 }),
            """
            {
                "series": [
                    { "type": "stackedColumn", "values": [2, 5, 4], "stackGroup": 0 },
                    { "type": "stackedColumn", "values": [1, 2, 3], "stackGroup": 0 },
                    { "type": "stackedColumn", "values": [4, 4, 4], "stackGroup": 1 }
                ]
            }
            """),

        ["StackedRows"] = (
            () => Cartesian(new StackedRowSeries<double> { Values = [2, 5, 4] }, new StackedRowSeries<double> { Values = [1, 2, 3] }),
            """{ "series": [{ "type": "stackedRow", "values": [2, 5, 4] }, { "type": "stackedRow", "values": [1, 2, 3] }] }"""),

        ["Ranges"] = (
            () => Cartesian(
                new RangeColumnSeries<RangeValue> { Values = [new(1, 4), new(2, 6)] },
                new RangeLineSeries<RangeValue> { Values = [new(2, 3), new(4, 5)] }),
            """
            {
                "series": [
                    { "type": "rangeColumn", "modelType": "rangeValue", "values": [{ "low": 1, "high": 4 }, { "low": 2, "high": 6 }] },
                    { "type": "rangeLine", "modelType": "rangeValue", "values": [{ "low": 2, "high": 3 }, { "low": 4, "high": 5 }] }
                ]
            }
            """),

        ["RangeRows"] = (
            () => Cartesian(new RangeRowSeries<RangeValue> { Values = [new(1, 4), new(2, 6)] }),
            """{ "series": [{ "type": "rangeRow", "modelType": "rangeValue", "values": [{ "low": 1, "high": 4 }, { "low": 2, "high": 6 }] }] }"""),

        ["Bubbles"] = (
            () => Cartesian(new ScatterSeries<WeightedPoint> { Values = [new(1, 2, 10), new(2, 5, 90)], GeometrySize = 100, MinGeometrySize = 20 }),
            """{ "series": [{ "type": "scatter", "values": [[1, 2, 10], [2, 5, 90]], "geometrySize": 100, "minGeometrySize": 20 }] }"""),

        ["Heat"] = (
            () => new CartesianChart
            {
                Series = [new HeatSeries<WeightedPoint>
                {
                    Values = [new(0, 0, 1), new(0, 1, 4), new(1, 0, 8), new(1, 1, 2)],
                    HeatMap = [LvcColor.Parse("#fff176"), LvcColor.Parse("#455a64")],
                    ColorStops = [0, 1],
                    PointPadding = new(4)
                }],
                Legend = new HeatLegend { BadgePadding = new(30, 20, 8, 20) },
                LegendPosition = LegendPosition.Right
            },
            """
            {
                "series": [{
                    "type": "heat", "values": [[0, 0, 1], [0, 1, 4], [1, 0, 8], [1, 1, 2]],
                    "heatMap": ["#fff176", "#455a64"], "colorStops": [0, 1], "pointPadding": 4
                }],
                "legend": { "type": "heatLegend", "badgePadding": [30, 20, 8, 20] },
                "legendPosition": "right"
            }
            """),

        ["Candlesticks"] = (
            () => new CartesianChart
            {
                Series = [new CandlesticksSeries<FinancialPoint> { Values = [new(s_day, 523, 500, 450, 400), new(s_day.AddDays(1), 500, 450, 480, 440)] }],
                XAxes = [new DateTimeAxis(TimeSpan.FromDays(1), x => x.ToString("d", System.Globalization.CultureInfo.InvariantCulture)) { LabelsRotation = 15 }]
            },
            """
            {
                "series": [{
                    "type": "candlesticks", "modelType": "financialPoint",
                    "values": [
                        { "date": "2026-01-01", "high": 523, "open": 500, "close": 450, "low": 400 },
                        { "date": "2026-01-02", "high": 500, "open": 450, "close": 480, "low": 440 }
                    ]
                }],
                "xAxes": [{ "type": "dateTimeAxis", "interval": "1", "labelsRotation": 15 }]
            }
            """),

        ["Ohlc"] = (
            () => Cartesian(new OhlcSeries<FinancialPointI> { Values = [new(523, 500, 450, 400), new(500, 450, 480, 440)] }),
            """
            {
                "series": [{
                    "type": "ohlc", "modelType": "financialPointI",
                    "values": [{ "high": 523, "open": 500, "close": 450, "low": 400 }, { "high": 500, "open": 450, "close": 480, "low": 440 }]
                }]
            }
            """),

        ["Box"] = (
            () => Cartesian(new BoxSeries<BoxValue> { Values = [new(100, 80, 60, 20, 70), new(90, 70, 50, 30, 60)] }),
            """
            {
                "series": [{
                    "type": "box", "modelType": "boxValue",
                    "values": [
                        { "max": 100, "thirdQuartile": 80, "firstQuartile": 60, "min": 20, "median": 70 },
                        { "max": 90, "thirdQuartile": 70, "firstQuartile": 50, "min": 30, "median": 60 }
                    ]
                }]
            }
            """),

        ["Errors"] = (
            () => Cartesian(
                new ColumnSeries<ErrorValue> { Values = [new(5, 1), new(6, 1, 2)], ShowError = true },
                new ScatterSeries<ErrorPoint> { Values = [new(0, 3, 0.2, 1), new(1, 4, 0.1, 0.2, 1, 2)], ShowError = true },
                new LineSeries<ErrorDateTimePoint> { Values = [new(new(1), 3, 0.2, 1), new(new(2), 4, 0, 0, 1, 2)], ShowError = true }),
            """
            {
                "series": [
                    { "type": "column", "showError": true, "modelType": "errorValue", "values": [{ "y": 5, "yError": 1 }, { "y": 6, "yErrorI": 1, "yErrorJ": 2 }] },
                    {
                        "type": "scatter", "showError": true, "modelType": "errorPoint",
                        "values": [{ "x": 0, "y": 3, "xError": 0.2, "yError": 1 }, { "x": 1, "y": 4, "xErrorI": 0.1, "xErrorJ": 0.2, "yErrorI": 1, "yErrorJ": 2 }]
                    },
                    {
                        "type": "line", "showError": true, "modelType": "errorDateTimePoint",
                        "values": [
                            { "dateTime": "0001-01-01T00:00:00.0000001", "y": 3, "xError": 0.2, "yError": 1 },
                            { "dateTime": "0001-01-01T00:00:00.0000002", "y": 4, "xError": 0, "yErrorI": 1, "yErrorJ": 2 }
                        ]
                    }
                ]
            }
            """),

        ["Dates"] = (
            () => new CartesianChart
            {
                Series = [new LineSeries<DateTimePoint> { Values = [new(s_day, 5), new(s_day.AddDays(1), null), new(s_day.AddDays(2).AddHours(12), 6)] }],
                XAxes = [new DateTimeAxis(TimeSpan.FromDays(1), x => x.ToString("d", System.Globalization.CultureInfo.InvariantCulture))
                {
                    MinLimit = new DateTime(2025, 12, 31).Ticks
                }]
            },
            """
            {
                "series": [{
                    "type": "line", "modelType": "dateTimePoint",
                    "values": [{ "dateTime": "2026-01-01", "value": 5 }, { "dateTime": "2026-01-02", "value": null }, { "dateTime": "2026-01-03T12:00", "value": 6 }]
                }],
                "xAxes": [{ "type": "dateTimeAxis", "minLimit": "2025-12-31" }]
            }
            """),

        ["Times"] = (
            () => new CartesianChart
            {
                Series = [new ColumnSeries<TimeSpanPoint> { Values = [new(TimeSpan.FromMilliseconds(1), 5), new(TimeSpan.FromMilliseconds(2), 6)] }],
                XAxes = [new TimeSpanAxis(TimeSpan.FromMilliseconds(1), x => x.ToString("fff") + "ms")]
            },
            """
            {
                "series": [{ "type": "column", "modelType": "timeSpanPoint", "values": [{ "timeSpan": 1, "value": 5 }, { "timeSpan": "0:0:0.002", "value": 6 }] }],
                "xAxes": [{ "type": "timeSpanAxis" }]
            }
            """),

        ["Logarithmic"] = (
            () => new CartesianChart
            {
                Series = [new LineSeries<double> { Values = [1, 2, 3] }],
                YAxes = [new LogarithmicAxis(2) { SubseparatorsPaint = Paint("#ccc"), SubseparatorsCount = 9 }]
            },
            """
            {
                "series": [{ "type": "line", "values": [1, 2, 3] }],
                "yAxes": [{ "type": "logarithmicAxis", "logBase": 2, "subseparatorsPaint": "#ccc", "subseparatorsCount": 9 }]
            }
            """),

        ["ObservableValues"] = (
            () => Cartesian(new ColumnSeries<ObservableValue> { Values = [new(2), new(5), new(null)] }),
            """{ "series": [{ "type": "column", "modelType": "observableValue", "values": [2, { "value": 5 }, { "value": null }] }] }"""),

        ["NumbersWithMapping"] = (
            () => Cartesian(new ColumnSeries<double> { Values = [1, 2, 3], Mapping = (x, index) => new(x, index) }),
            """{ "series": [{ "type": "column", "values": [1, 2, 3], "mapping": { "x": "model", "y": "index" } }] }"""),

        // without "x", it is the position of the object
        ["ObjectsWithoutX"] = (
            () => Cartesian(new LineSeries<double?> { Values = [3, null, 1, 2] }),
            """{ "series": [{ "type": "line", "mapping": { "y": "model.a" }, "values": [{ "a": 3 }, { "a": null }, { "a": 1 }, { "a": 2 }] }] }"""),

        ["ObjectsWithMapping"] = (
            () => Cartesian(
                new ScatterSeries<WeightedPoint> { Values = [new(1, 37, 5), new(2, 29, 9)], GeometrySize = 50 },
                new CandlesticksSeries<FinancialPoint> { Values = [new(new(3), 50, 40, 30, 20)] }),
            """
            {
                "series": [
                    {
                        "type": "scatter", "geometrySize": 50, "mapping": { "x": "model.place.x", "y": "model.people", "weight": "model.size" },
                        "values": [{ "city": "Tokyo", "people": 37, "size": 5, "place": { "x": 1 } }, { "city": "Delhi", "people": 29, "size": 9, "place": { "x": 2 } }]
                    },
                    {
                        "type": "candlesticks", "values": [{ "day": "0001-01-01T00:00:00.0000003", "h": 50, "o": 40, "c": 30, "l": 20 }],
                        "mapping": { "x": "model.day", "high": "model.h", "open": "model.o", "close": "model.c", "low": "model.l" }
                    }
                ]
            }
            """),

        ["AxesAndMore"] = (
            () => new CartesianChart
            {
                Series =
                [
                    new ColumnSeries<double> { Name = "One", Values = [2, 5, 4], ZIndex = 5 },
                    new LineSeries<double> { Name = "Two", Values = [200, 500, 400], ScalesYAt = 1, DataPadding = new(1, 2) }
                ],
                XAxes = [new Axis { Name = "Month", Labels = ["Jan", "Feb", "Mar"], LabelsPaint = new SolidColorPaint(new(51, 51, 51)) { FontWeight = 700, FontSlant = 1, FontFamily = "Arial" } }],
                YAxes =
                [
                    new Axis { Name = "Sales", NamePadding = new(3, 15), CustomSeparators = [0, 2, 5], CrosshairPaint = Paint("#f00"), CrosshairLabelsBackground = LvcColor.Parse("#0f0") },
                    new Axis { Position = AxisPosition.End, ShowSeparatorLines = false, MinLimit = 0, MaxLimit = 600 }
                ],
                Sections = [new RectangularSection { Yi = 2, Yj = 3, Fill = Paint("#4000ff00"), Label = "ok", LabelPaint = Paint("#333") }],
                DrawMarginFrame = new DrawMarginFrame { Stroke = Paint("#ccc") },
                DrawMargin = new(100, Margin.Auto, 50, Margin.Auto),
                Title = new DrawnLabelVisual(new LabelGeometry { Text = "Sales", TextSize = 25, Padding = new(15), Paint = Paint("#303030") }),
                LegendPosition = LegendPosition.Bottom,
                TooltipPosition = TooltipPosition.Top,
                TooltipTextSize = 20,
                TooltipBackgroundPaint = Paint("#eee"),
                ZoomMode = ZoomAndPanMode.X | ZoomAndPanMode.NoFit
            },
            """
            {
                // the order of the names does not matter
                "title": { "type": "label", "text": "Sales", "textSize": 25, "padding": 15, "paint": "#303030" },
                "series": [
                    { "type": "column", "name": "One", "values": [2, 5, 4], "zIndex": 5 },
                    { "type": "line", "name": "Two", "values": [200, 500, 400], "scalesYAt": 1, "dataPadding": [1, 2] },
                ],
                "xAxes": [{
                    "name": "Month", "labels": ["Jan", "Feb", "Mar"],
                    "labelsPaint": { "type": "solid", "color": "#333", "fontWeight": "bold", "fontSlant": "italic", "fontFamily": "Arial" }
                }],
                "yAxes": [
                    { "name": "Sales", "namePadding": [3, 15], "customSeparators": [0, 2, 5], "crosshairPaint": "#f00", "crosshairLabelsBackground": "#0f0" },
                    { "position": "end", "showSeparatorLines": false, "minLimit": 0, "maxLimit": 600 }
                ],
                "sections": [{ "yi": 2, "yj": 3, "fill": "#4000ff00", "label": "ok", "labelPaint": "#333" }],
                "drawMarginFrame": { "stroke": "#ccc" },
                "drawMargin": [100, null, 50, null],
                "legendPosition": "bottom",
                "tooltipPosition": "top",
                "tooltipTextSize": 20,
                "tooltipBackgroundPaint": "#eee",
                "zoomMode": "x|noFit"
            }
            """),

        ["Paints"] = (
            () => Cartesian(
                new ColumnSeries<double>
                {
                    Values = [2, 5],
                    Fill = new LinearGradientPaint([LvcColor.Parse("#f00"), LvcColor.Parse("#00f")], new(0.5f, 0), new(0.5f, 1), [0.2f, 1], GradientTileMode.Mirror),
                    Stroke = new SolidColorPaint(new(0, 0, 0), 4) { PathEffect = new DashEffect([10, 5], 2), StrokeCap = StrokeCap.Round }
                },
                new ColumnSeries<double>
                {
                    Values = [3, 4],
                    Fill = new RadialGradientPaint([LvcColor.Parse("#ff0"), LvcColor.Parse("#0ff")], new(0.3f, 0.3f), 0.8f),
                    Stroke = new SolidColorPaint(new(0, 0, 0)) { ImageFilter = new DropShadow(2, 3, 4, 5, LvcColor.Parse("#888")) }
                },
                new LineSeries<double> { Values = [1, 2], Stroke = new SolidColorPaint(new(0, 0, 0)) { ImageFilter = new Blur(3, 4) } }),
            """
            {
                "series": [
                    {
                        "type": "column", "values": [2, 5],
                        "fill": {
                            "type": "linearGradient", "gradientStops": ["#f00", "#00f"], "startPoint": [0.5, 0], "endPoint": [0.5, 1],
                            "colorPos": [0.2, 1], "tileMode": "mirror"
                        },
                        "stroke": {
                            "type": "solid", "color": "#000", "strokeThickness": 4, "strokeCap": "round",
                            "pathEffect": { "type": "dash", "array": [10, 5], "phase": 2 }
                        }
                    },
                    {
                        "type": "column", "values": [3, 4],
                        "fill": { "type": "radialGradient", "gradientStops": ["#ff0", "#0ff"], "center": [0.3, 0.3], "radius": 0.8 },
                        "stroke": {
                            "type": "solid", "color": "#000",
                            "imageFilter": { "type": "dropShadow", "dx": 2, "dy": 3, "sigmaX": 4, "sigmaY": 5, "color": "#888" }
                        }
                    },
                    {
                        "type": "line", "values": [1, 2],
                        "stroke": { "type": "solid", "color": "#000", "imageFilter": { "type": "blur", "sigmaX": 3, "sigmaY": 4 } }
                    }
                ]
            }
            """),

        ["ResourcesAndDefaults"] = (
            () => new CartesianChart
            {
                Series =
                [
                    new ColumnSeries<double> { Values = [2, 5], Fill = Paint("#ff0000"), DataLabelsPaint = Paint("#ff0000"), DataLabelsSize = 20 },
                    new LineSeries<double> { Values = [2, 5], Stroke = Paint("#00f", 6), DataLabelsPaint = Paint("#ff0000"), DataLabelsSize = 10, GeometrySize = 0 }
                ],
                XAxes = [new Axis { TextSize = 8, Name = "$5" }],
                YAxes = [new Axis { TextSize = 8 }]
            },
            """
            {
                "resources": { "accent": "#ff0000", "data": [2, 5], "blue": "#00f", "thick": { "type": "solid", "color": "$blue", "strokeThickness": 6 } },
                "defaults": { "series": { "dataLabelsPaint": "$accent", "dataLabelsSize": 20 }, "line": { "geometrySize": 0, "dataLabelsSize": 10 }, "axis": { "textSize": 8 } },
                "series": [
                    { "type": "column", "values": "$data", "fill": "$accent" },
                    { "type": "line", "values": "$data", "stroke": "$thick" }
                ],
                "xAxes": [{ "name": "$5" }],
                "yAxes": [{}]
            }
            """),

        ["Pie"] = (
            () => new PieChart
            {
                InitialRotation = -90,
                Series = [new PieSeries<double> { Values = [2], Name = "a", Pushout = 10 }, new PieSeries<double> { Values = [5], Name = "b", InnerRadius = 50, CornerRadius = 5 }],
                LegendPosition = LegendPosition.Left
            },
            """
            {
                "chart": "pie", "initialRotation": -90, "legendPosition": "left",
                "series": [
                    { "type": "pie", "values": [2], "name": "a", "pushout": 10 },
                    { "type": "pie", "values": [5], "name": "b", "innerRadius": 50, "cornerRadius": 5 }
                ]
            }
            """),

        ["Gauge"] = (
            () => new PieChart
            {
                LegendPosition = LegendPosition.Right,
                InitialRotation = -90,
                MaxAngle = 270,
                MinValue = 0,
                MaxValue = 100,
                Series = GaugeGenerator.BuildSolidGauge(
                    new GaugeItem(50, x => (x.Name, x.InnerRadius, x.DataLabelsPosition) = ("North", 20, PolarLabelsPosition.Start)),
                    new GaugeItem(80, x => (x.Name, x.InnerRadius, x.DataLabelsPosition) = ("South", 20, PolarLabelsPosition.Start)),
                    new GaugeItem(GaugeItem.Background, x => (x.InnerRadius, x.Fill) = (20, Paint("#e6e6e6"))))
            },
            """
            {
                "chart": "pie", "initialRotation": -90, "maxAngle": 270, "minValue": 0, "maxValue": 100, "legendPosition": "right",
                "series": [
                    { "type": "gauge", "gaugeValue": 50, "name": "North", "innerRadius": 20, "dataLabelsPosition": "start" },
                    { "type": "gauge", "gaugeValue": 80, "name": "South", "innerRadius": 20, "dataLabelsPosition": "start" },
                    { "type": "gaugeBackground", "innerRadius": 20, "fill": "#e6e6e6" }
                ]
            }
            """),

        // the background does not have a position, no matter where it is
        ["GaugeBackgroundFirst"] = (
            () => new PieChart
            {
                MinValue = 0,
                MaxValue = 100,
                Series = GaugeGenerator.BuildSolidGauge(
                    new GaugeItem(50), new GaugeItem(80), new GaugeItem(GaugeItem.Background, x => x.Fill = Paint("#e6e6e6"))) is [var a, var b, var background]
                        ? [background, a, b]
                        : []
            },
            """
            {
                "chart": "pie", "minValue": 0, "maxValue": 100,
                "series": [{ "type": "gaugeBackground", "fill": "#e6e6e6" }, { "type": "gauge", "gaugeValue": 50 }, { "type": "gauge", "gaugeValue": 80 }]
            }
            """),

        ["AngularGauge"] = (
            () => new PieChart
            {
                InitialRotation = -225,
                MaxAngle = 270,
                MinValue = 10,
                MaxValue = 100,
                // the last one is a background, XAML and the JSON do not add it
                Series = GaugeGenerator.BuildAngularGaugeSections(
                    new GaugeItem(60, x => (x.OuterRadiusOffset, x.MaxRadialColumnWidth) = (60, 20)),
                    new GaugeItem(40, x => (x.OuterRadiusOffset, x.MaxRadialColumnWidth) = (60, 20)))[..^1],
                VisualElements = [new AngularTicksVisual { LabelsSize = 16, LabelsOuterOffset = 15, OuterOffset = 65, TicksLength = 20 }, new NeedleVisual { Value = 45, Fill = Paint("#555") }]
            },
            """
            {
                "chart": "pie", "initialRotation": -225, "maxAngle": 270, "minValue": 10, "maxValue": 100,
                "series": [
                    { "type": "angularGauge", "gaugeValue": 60, "outerRadiusOffset": 60, "maxRadialColumnWidth": 20 },
                    { "type": "angularGauge", "gaugeValue": 40, "outerRadiusOffset": 60, "maxRadialColumnWidth": 20 }
                ],
                "visualElements": [
                    { "type": "angularTicks", "labelsSize": 16, "labelsOuterOffset": 15, "outerOffset": 65, "ticksLength": 20 },
                    { "type": "needle", "value": 45, "fill": "#555" }
                ]
            }
            """),

        ["Polar"] = (
            () => new PolarChart
            {
                Series =
                [
                    new PolarLineSeries<double> { Values = [15, 14, 13, 12], DataLabelsPaint = Paint("#333"), DataLabelsRotation = LiveCharts.CotangentAngle },
                    new PolarLineSeries<ObservablePolarPoint> { Values = [new(0, 10), new(2, 5)], IsClosed = false }
                ],
                RadiusAxes = [new PolarAxis { LabelsAngle = -60, MaxLimit = 30 }],
                AngleAxes = [new PolarAxis { LabelsRotation = LiveCharts.TangentAngle }]
            },
            """
            {
                "chart": "polar",
                "series": [
                    { "type": "polarLine", "values": [15, 14, 13, 12], "dataLabelsPaint": "#333", "dataLabelsRotation": "cotangent" },
                    { "type": "polarLine", "modelType": "observablePolarPoint", "values": [{ "angle": 0, "radius": 10 }, { "angle": 2, "radius": 5 }], "isClosed": false }
                ],
                "radiusAxes": [{ "labelsAngle": -60, "maxLimit": 30 }],
                "angleAxes": [{ "labelsRotation": "tangent" }]
            }
            """),

        ["Treemap"] = (
            () => new TreemapChart
            {
                Series = [new TreemapSeries<TreemapNode>
                {
                    Values = [new("Asia", [new(1400, "China"), new(1300, "India")]), new("Europe", [new(83, "Germany"), new(67, "France")])],
                    Padding = 4,
                    DataLabelsPaint = Paint("#fff")
                }]
            },
            """
            {
                "chart": "treemap",
                "series": [{
                    "type": "treemap", "padding": 4, "dataLabelsPaint": "#fff",
                    "values": [
                        { "name": "Asia", "children": [{ "value": 1400, "name": "China" }, { "value": 1300, "name": "India" }] },
                        { "name": "Europe", "children": [{ "value": 83, "name": "Germany" }, { "value": 67, "name": "France" }] }
                    ]
                }]
            }
            """),

        ["Sankey"] = (
            () =>
            {
                SankeyNode bills = new("Bills"), needs = new("Needs"), savings = new("Savings");
                return new SankeyChart
                {
                    Series = [new SankeySeries<SankeyNode>
                    {
                        Values = [bills, needs, savings],
                        Links = [new(bills, needs, 320), new(bills, savings, 80)],
                        NodeColors = [LvcColor.Parse("#f00"), LvcColor.Parse("#0f0")],
                        DataLabelsPaint = Paint("#333")
                    }]
                };
            },
            """
            {
                "chart": "sankey",
                "series": [{
                    "type": "sankey", "nodeColors": ["#f00", "#0f0"], "dataLabelsPaint": "#333",
                    "values": [{ "id": "b", "name": "Bills" }, { "name": "Needs" }, { "name": "Savings" }],
                    "links": [{ "source": "b", "target": "Needs", "weight": 320 }, { "source": "b", "target": "Savings", "weight": 80 }]
                }]
            }
            """),

        ["Map"] = (
            () => new GeoMap
            {
                MapProjection = MapProjection.Mercator,
                Stroke = Paint("#5a5a5a"),
                Series = [new HeatLandSeries { Lands = [new HeatLand { Name = "bra", Value = 13 }, new HeatLand { Name = "mex", Value = 10 }], HeatMap = [LvcColor.Parse("#ff0"), LvcColor.Parse("#f00")] }]
            },
            """
            {
                "chart": "map", "mapProjection": "mercator", "stroke": "#5a5a5a",
                "series": [{ "type": "heatLand", "lands": [{ "name": "bra", "value": 13 }, { "name": "mex", "value": 10 }], "heatMap": ["#ff0", "#f00"] }]
            }
            """),

        ["CustomMap"] = (
            () => new GeoMap { ActiveMap = LiveChartsCore.Geo.Maps.GetMapFromGeoJson(GeoJson), Fill = Paint("#0a0") },
            $$"""{ "chart": "map", "fill": "#0a0", "activeMap": { "type": "geoJson", "data": {{GeoJson}} } }""")
    };

    private const string GeoJson =
        """
        {
            "type": "FeatureCollection",
            "features": [{
                "type": "Feature", "properties": { "name": "Square", "shortName": "sq", "setOf": "x" },
                "geometry": { "type": "MultiPolygon", "coordinates": [[[[0, 0], [20, 0], [20, 20], [0, 20], [0, 0]]]] }
            }]
        }
        """;
}
