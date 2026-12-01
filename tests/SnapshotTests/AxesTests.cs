using LiveChartsCore;
using LiveChartsCore.Defaults;
using LiveChartsCore.Kernel;
using LiveChartsCore.Measure;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using LiveChartsCore.SkiaSharpView.Painting.Effects;
using LiveChartsCore.SkiaSharpView.SKCharts;
using SkiaSharp;

namespace SnapshotTests;

[TestClass]
public sealed class AxesTests
{
    [TestMethod]
    public void ColorsAndPositions()
    {
        var chart = new SKCartesianChart
        {
            Series = [
                new ColumnSeries<double> { Values = [2, 3, 8] }
            ],
            XAxes = [
                new Axis
                {
                    Position = AxisPosition.End,
                    Name = "X Axis",
                    NamePaint = new SolidColorPaint(SKColors.Green),
                    LabelsPaint = new SolidColorPaint(SKColors.Green)
                }
            ],
            YAxes = [
                new Axis
                {
                    Position = AxisPosition.End,
                    Name = "Y Axis",
                    NamePaint = new SolidColorPaint(SKColors.Red),
                    LabelsPaint = new SolidColorPaint(SKColors.Red)
                }
            ],
            Width = 600,
            Height = 600
        };

        chart.AssertSnapshotMatches($"{nameof(AxesTests)}_{nameof(ColorsAndPositions)}");
    }

    [TestMethod]
    public void Crosshairs()
    {
        var crosshairColor = new SKColor(255, 0, 51);
        var crosshairBackground = new LiveChartsCore.Drawing.LvcColor(255, 0, 51);
        static string labelFormatter(double value) => value.ToString("N0");

        var chart = new SKCartesianChart
        {
            Series = [
                new ColumnSeries<double> { Values = [ 200, 558, 458, 249, 457, 339, 587 ] }
            ],
            XAxes = [
                new Axis
                {
                    Name = "X Axis",
                    Labeler = labelFormatter,
                    CrosshairPaint = new SolidColorPaint(crosshairColor, 2),
                    CrosshairLabelsPaint = new SolidColorPaint(SKColors.White),
                    CrosshairLabelsBackground = crosshairBackground,
                }
            ],
            YAxes = [
                new Axis
                {
                    Name = "Y Axis",
                    Labeler = labelFormatter,
                    CrosshairPaint = new SolidColorPaint(crosshairColor, 2),
                    CrosshairLabelsPaint = new SolidColorPaint(SKColors.White),
                    CrosshairLabelsBackground = crosshairBackground,
                    CrosshairSnapEnabled = true
                }
            ],
            Width = 600,
            Height = 600
        };

        // hack to initialize crosshairs, so CrosshairSnapEnabled works.
        // the issue is that livecharts is not able to snap to the data because
        // the drawn shape is not initialized until the chart is rendered for the first time.
        // so lets first build the chart, then move the pointer to initialize the crosshair shapes, and then take the snapshot.
        _ = chart.GetImage();

        chart.PointerAt(320, 300);
        chart.AssertSnapshotMatches($"{nameof(AxesTests)}_{nameof(Crosshairs)}");
    }

    [TestMethod]
    public void CustomSeparatorsInterval()
    {
        double[] customSeparators = [0, 10, 25, 50, 100];

        var chart = new SKCartesianChart
        {
            Series = [
                new LineSeries<double> { Values = [10, 55, 45, 68, 60, 70, 75, 120] }
            ],
            XAxes = [
                new Axis
                {

                }
            ],
            YAxes = [
                new Axis
                {
                    CustomSeparators = customSeparators
                }
            ],
            Width = 600,
            Height = 600
        };

        chart.AssertSnapshotMatches($"{nameof(AxesTests)}_{nameof(CustomSeparatorsInterval)}");
    }

    [TestMethod]
    public void DateTimeScaled()
    {
        var values = new DateTimePoint[]
        {
            new() { DateTime = new DateTime(2021, 1, 1), Value = 3 },
            new() { DateTime = new DateTime(2021, 1, 2), Value = 6 },
            new() { DateTime = new DateTime(2021, 1, 3), Value = 5 },
            new() { DateTime = new DateTime(2021, 1, 4), Value = 3 },
            new() { DateTime = new DateTime(2021, 1, 5), Value = 5 },
            new() { DateTime = new DateTime(2021, 1, 6), Value = 8 },
            new() { DateTime = new DateTime(2021, 1, 7), Value = 6 }
        };

        static string Formatter(DateTime date) => date.ToString("MM dd");

        var chart = new SKCartesianChart
        {
            Series = [
                new ColumnSeries<DateTimePoint> { Values = values }
            ],
            XAxes = [
                new DateTimeAxis(TimeSpan.FromDays(1), Formatter)
            ],
            YAxes = [
                new Axis
                {

                }
            ],
            Width = 600,
            Height = 600
        };

        chart.AssertSnapshotMatches($"{nameof(AxesTests)}_{nameof(DateTimeScaled)}");
    }

    [TestMethod]
    public void LabelsFormat()
    {
        double[] customSeparators = [0, 10, 25, 50, 100];

        var chart = new SKCartesianChart
        {
            Series = [
                new LineSeries<double> { Values = [10, 55, 45, 68, 60, 70, 75, 120] }
            ],
            XAxes = [
                new Axis
                {

                }
            ],
            YAxes = [
                new Axis
                {
                    CustomSeparators = customSeparators
                }
            ],
            Width = 600,
            Height = 600
        };

        chart.AssertSnapshotMatches($"{nameof(AxesTests)}_{nameof(LabelsFormat)}");
    }

    [TestMethod]
    public void NonLatinLabels()
    {
        var chart = new SKCartesianChart
        {
            Series = [
                new LineSeries<double> { Values = [1, 2, 3] }
            ],
            XAxes = [
                new Axis
                {
                    Labels = [ "王", "赵", "张" ],
                    TextSize = 50,
                }
            ],
            YAxes = [
                new Axis
                {

                }
            ],
            Width = 600,
            Height = 600
        };

        chart.AssertSnapshotMatches($"{nameof(AxesTests)}_{nameof(NonLatinLabels)}");
    }

    [TestMethod]
    public void LabelsRotation()
    {
        var chart = new SKCartesianChart
        {
            Series = [
                new LineSeries<double> { Values = [1, 2, 3] }
            ],
            XAxes = [
                new Axis
                {
                    Labels = [ "HELLO", "THIS", "ROTATE" ],
                    TextSize = 50,
                    LabelsRotation = 45
                }
            ],
            YAxes = [
                new Axis
                {

                }
            ],
            Width = 600,
            Height = 600
        };

        chart.AssertSnapshotMatches($"{nameof(AxesTests)}_{nameof(LabelsRotation)}");
    }

    [TestMethod]
    public void LogarithmicScale()
    {
        var values = new LogarithmicPoint[]
        {
            new(1, 1),
            new(2, 10),
            new(3, 100),
            new(4, 1000),
            new(5, 10000),
            new(6, 100000),
            new(7, 1000000),
            new(8, 10000000)
        };

        var chart = new SKCartesianChart
        {
            Series = [
                new LineSeries<LogarithmicPoint> { Values = values }
            ],
            XAxes = [
                new Axis
                {
                }
            ],
            YAxes = [
                new LogarithmicAxis(10)
                {
                    SeparatorsPaint = new SolidColorPaint(SKColors.LightSlateGray),
                    SubseparatorsPaint = new SolidColorPaint(SKColors.LightSlateGray) { StrokeThickness = 0.5f },
                    SubseparatorsCount = 9
                }
            ],
            Width = 600,
            Height = 600
        };
        chart.AssertSnapshotMatches($"{nameof(AxesTests)}_{nameof(LogarithmicScale)}");
    }

    [TestMethod]
    public void LogarithmicScaleX()
    {
        // Mirror of LogarithmicScale but with the logarithmic axis on X, so the X
        // subseparators are exercised (LogarithmicScale only covers the Y axis). On a
        // log scale they must tighten as they approach the next power of ten (left to
        // right); the previous code mirrored the spacing so the gaps grew toward the
        // next power instead.
        var values = new LogarithmicPointX[]
        {
            new(1, 1),
            new(10, 2),
            new(100, 3),
            new(1000, 4),
            new(10000, 5),
            new(100000, 6),
            new(1000000, 7),
            new(10000000, 8)
        };

        var chart = new SKCartesianChart
        {
            Series = [
                new LineSeries<LogarithmicPointX> { Values = values }
            ],
            XAxes = [
                new LogarithmicAxis(10)
                {
                    SeparatorsPaint = new SolidColorPaint(SKColors.LightSlateGray),
                    SubseparatorsPaint = new SolidColorPaint(SKColors.LightSlateGray) { StrokeThickness = 0.5f },
                    SubseparatorsCount = 9
                }
            ],
            YAxes = [
                new Axis
                {
                }
            ],
            Width = 600,
            Height = 600
        };
        chart.AssertSnapshotMatches($"{nameof(AxesTests)}_{nameof(LogarithmicScaleX)}");
    }

    [TestMethod]
    public void LogarithmicSubticks()
    {
        // Subticks must follow the same logarithmic distribution as the subseparators
        // so they stay aligned with them; the previous code placed subticks at evenly
        // spaced (linear) positions on a log axis, drifting away from the subseparators.
        var values = new LogarithmicPointX[]
        {
            new(1, 1),
            new(10, 2),
            new(100, 3),
            new(1000, 4),
            new(10000, 5),
            new(100000, 6),
            new(1000000, 7),
            new(10000000, 8)
        };

        var chart = new SKCartesianChart
        {
            Series = [
                new LineSeries<LogarithmicPointX> { Values = values }
            ],
            XAxes = [
                new LogarithmicAxis(10)
                {
                    SeparatorsPaint = new SolidColorPaint(SKColors.LightSlateGray),
                    SubseparatorsPaint = new SolidColorPaint(SKColors.LightSlateGray) { StrokeThickness = 0.5f },
                    TicksPaint = new SolidColorPaint(SKColors.LightSlateGray) { StrokeThickness = 2 },
                    SubticksPaint = new SolidColorPaint(SKColors.LightSlateGray) { StrokeThickness = 1 },
                    SubseparatorsCount = 9
                }
            ],
            YAxes = [
                new Axis
                {
                }
            ],
            Width = 600,
            Height = 600
        };
        chart.AssertSnapshotMatches($"{nameof(AxesTests)}_{nameof(LogarithmicSubticks)}");
    }

    [TestMethod]
    public void LogarithmicOversubscribed()
    {
        // A base-10 decade has only 8 interior integer minor lines, so asking for more
        // subseparators than (base - 1) over-subscribes it. The extra subdivisions must
        // collapse onto the major separator rather than being drawn before it (in the
        // previous decade); GetSubdivisionStep clamps the log step at 0 to guarantee this.
        var values = new LogarithmicPointX[]
        {
            new(1, 1),
            new(10, 2),
            new(100, 3),
            new(1000, 4),
            new(10000, 5),
            new(100000, 6),
            new(1000000, 7),
            new(10000000, 8)
        };

        var chart = new SKCartesianChart
        {
            Series = [
                new LineSeries<LogarithmicPointX> { Values = values }
            ],
            XAxes = [
                new LogarithmicAxis(10)
                {
                    SeparatorsPaint = new SolidColorPaint(SKColors.LightSlateGray),
                    SubseparatorsPaint = new SolidColorPaint(SKColors.LightSlateGray) { StrokeThickness = 0.5f },
                    SubseparatorsCount = 14 // > base - 1, so the low end must clamp to the major
                }
            ],
            YAxes = [
                new Axis
                {
                }
            ],
            Width = 600,
            Height = 600
        };
        chart.AssertSnapshotMatches($"{nameof(AxesTests)}_{nameof(LogarithmicOversubscribed)}");
    }

    [TestMethod]
    public void MatchScale()
    {
        // y from 0 to 5. x should calculate the range, so the grid forms a perfect square,
        // so the distance between the separators in x and y are the same.

        var chart = new SKCartesianChart
        {
            Series = [
            ],
            XAxes = [
                new Axis
                {
                    MinStep = 0.25,
                    ForceStepToMin = true,
                    LabelsRotation = 45,
                    SeparatorsPaint = new SolidColorPaint(SKColors.Gray),
                }
            ],
            YAxes = [
                new Axis
                {
                    MinLimit = 0,
                    MaxLimit = 5,
                    MinStep = 0.25,
                    ForceStepToMin = true,
                    LabelsRotation = 45,
                    SeparatorsPaint = new SolidColorPaint(SKColors.Gray),
                }
            ],
            MatchAxesScreenDataRatio = true,
            DrawMarginFrame = new DrawMarginFrame
            {
                Stroke = new SolidColorPaint(SKColors.Gray, 2)
            },
            Width = 1200,
            Height = 600
        };

        chart.AssertSnapshotMatches($"{nameof(AxesTests)}_{nameof(MatchScale)}");
    }

    [TestMethod]
    public void MultipleYAxes()
    {
        var chart = new SKCartesianChart
        {
            Series = [
                new LineSeries<double> { Values = [1, 2, 3], ScalesYAt = 0 },
                new ColumnSeries<double> { Values = [10, 20, 30], ScalesYAt = 1 },
                new ScatterSeries<double> { Values = [100, 200, 300], ScalesYAt = 2 }
            ],
            XAxes = [
                new Axis
                {
                },
            ],
            YAxes = [
                new Axis
                {
                },
                new Axis
                {
                },
                new Axis
                {
                }
            ],
            Width = 600,
            Height = 600
        };
        chart.AssertSnapshotMatches($"{nameof(AxesTests)}_{nameof(MultipleYAxes)}");
    }

    [TestMethod]
    public void MultipleXAxes()
    {
        var chart = new SKCartesianChart
        {
            Series = [
                new RowSeries<double> { Values = [1, 2, 3], ScalesXAt = 0 },
                new RowSeries<double> { Values = [10, 20, 30], ScalesXAt = 1 },
                new RowSeries<double> { Values = [100, 200, 300], ScalesXAt = 2 }
            ],
            XAxes = [
                new Axis
                {
                },
                new Axis
                {
                },
                new Axis
                {
                }
            ],
            YAxes = [
                new Axis
                {
                },
            ],
            Width = 600,
            Height = 600
        };
        chart.AssertSnapshotMatches($"{nameof(AxesTests)}_{nameof(MultipleXAxes)}");
    }

    [TestMethod]
    public void ShortAxis()
    {
        // Issue #2071: a 60px plot showed one gridline because each label was counted with its padding. It shows as
        // many labels as fit, without drawing them over each other.

        var chart = new SKCartesianChart
        {
            Series = [
                new LineSeries<double> { Values = [0, 11] }
            ],
            XAxes = [
                new Axis()
            ],
            YAxes = [
                new Axis()
            ],
            Width = 400,
            Height = 120
        };

        chart.AssertSnapshotMatches($"{nameof(AxesTests)}_{nameof(ShortAxis)}");
    }

    [TestMethod]
    public void StyledAxes()
    {
        var values = new ObservablePoint[1001];
        var fx = EasingFunctions.BounceInOut;
        for (var i = 0; i < 1001; i++)
        {
            var x = i / 1000f;
            var y = fx(x);
            values[i] = new ObservablePoint(x - 0.5, y - 0.5);
        }

        var gray = new SKColor(195, 195, 195);
        var gray1 = new SKColor(160, 160, 160);
        var gray2 = new SKColor(90, 90, 90);
        var gray3 = new SKColor(60, 60, 60);

        var series = new ISeries[]
        {
            new LineSeries<ObservablePoint>
            {
                Values = values,
                Stroke = new SolidColorPaint(new SKColor(33, 150, 243), 4), // #2196F3
                Fill = null,
                GeometryFill = null,
                GeometryStroke = null
            }
        };

        var dashEffect = new DashEffect([3, 3]);

        var xAxis = new Axis
        {
            Name = "X Axis",
            NamePaint = new SolidColorPaint(gray1),
            TextSize = 18,
            LabelsPaint = new SolidColorPaint(gray),
            SeparatorsPaint = new SolidColorPaint(gray, 1) { PathEffect = dashEffect },
            SubseparatorsPaint = new SolidColorPaint(gray2, 0.5f),
            SubseparatorsCount = 9,
            ZeroPaint = new SolidColorPaint(gray1, 2),
            TicksPaint = new SolidColorPaint(gray, 1.5f),
            SubticksPaint = new SolidColorPaint(gray, 1)
        };
        var yAxis = new Axis
        {
            Name = "Y Axis",
            NamePaint = new SolidColorPaint(gray1),
            TextSize = 18,
            LabelsPaint = new SolidColorPaint(gray),
            SeparatorsPaint = new SolidColorPaint(gray, 1) { PathEffect = dashEffect },
            SubseparatorsPaint = new SolidColorPaint(gray2, 0.5f),
            SubseparatorsCount = 9,
            ZeroPaint = new SolidColorPaint(gray1, 2),
            TicksPaint = new SolidColorPaint(gray, 1.5f),
            SubticksPaint = new SolidColorPaint(gray, 1)
        };

        var frame = new DrawMarginFrame
        {
            Stroke = new SolidColorPaint(gray, 2)
        };

        var chart = new SKCartesianChart
        {
            Background = new SKColor(30, 30, 30),
            Series = series,
            XAxes = [
                xAxis
            ],
            YAxes = [
                yAxis
            ],
            DrawMarginFrame = frame,
            Width = 600,
            Height = 600
        };

        chart.AssertSnapshotMatches($"{nameof(AxesTests)}_{nameof(StyledAxes)}");
    }

    // Snapshot matrix for issue #1419 — exercises axis name/label placement
    // when InLineNamePlacement is true, plus non-inline control samples for
    // multi-axis and mixed Start+End configurations on both X and Y. Two
    // corner combos at the end cover both axes inline simultaneously.
    // (Single-axis non-inline cases are exercised by the basic tests above.)
    // Each axis has a Name and a colored LabelsPaint so overlap between
    // names and labels is visually detectable.

    [TestMethod]
    public void XAxis_Start_InLine()
    {
        var chart = new SKCartesianChart
        {
            Series = [new ColumnSeries<double> { Values = [2, 5, 4, 8, 6] }],
            XAxes = [
                new Axis
                {
                    Name = "X axis (Start, InLine)",
                    Position = AxisPosition.Start,
                    InLineNamePlacement = true,
                    NamePaint = new SolidColorPaint(SKColors.Crimson),
                    LabelsPaint = new SolidColorPaint(SKColors.Black)
                }
            ],
            YAxes = [new Axis()],
            Width = 600,
            Height = 600
        };
        chart.AssertSnapshotMatches($"{nameof(AxesTests)}_{nameof(XAxis_Start_InLine)}");
    }

    [TestMethod]
    public void XAxis_End_InLine()
    {
        var chart = new SKCartesianChart
        {
            Series = [new ColumnSeries<double> { Values = [2, 5, 4, 8, 6] }],
            XAxes = [
                new Axis
                {
                    Name = "X axis (End, InLine)",
                    Position = AxisPosition.End,
                    InLineNamePlacement = true,
                    NamePaint = new SolidColorPaint(SKColors.Crimson),
                    LabelsPaint = new SolidColorPaint(SKColors.Black)
                }
            ],
            YAxes = [new Axis()],
            Width = 600,
            Height = 600
        };
        chart.AssertSnapshotMatches($"{nameof(AxesTests)}_{nameof(XAxis_End_InLine)}");
    }

    [TestMethod]
    public void MultipleXAxes_Start_InLine()
    {
        // The #1419 bug: three X axes at Start with InLineNamePlacement = true; their
        // names rendered on top of each other because bs was assigned (= h) instead of
        // accumulated each iteration.

        var chart = new SKCartesianChart
        {
            Series = [
                new ColumnSeries<double> { Values = [2, 5, 4, 8, 6], ScalesXAt = 0 },
                new ColumnSeries<double> { Values = [20, 50, 40, 80, 60], ScalesXAt = 1 },
                new ColumnSeries<double> { Values = [200, 500, 400, 800, 600], ScalesXAt = 2 }
            ],
            XAxes = [
                new Axis { Name = "X-0 Start InLine", Position = AxisPosition.Start, InLineNamePlacement = true,
                    NamePaint = new SolidColorPaint(SKColors.Crimson), LabelsPaint = new SolidColorPaint(SKColors.Crimson) },
                new Axis { Name = "X-1 Start InLine", Position = AxisPosition.Start, InLineNamePlacement = true,
                    NamePaint = new SolidColorPaint(SKColors.SeaGreen), LabelsPaint = new SolidColorPaint(SKColors.SeaGreen) },
                new Axis { Name = "X-2 Start InLine", Position = AxisPosition.Start, InLineNamePlacement = true,
                    NamePaint = new SolidColorPaint(SKColors.RoyalBlue), LabelsPaint = new SolidColorPaint(SKColors.RoyalBlue) }
            ],
            YAxes = [new Axis()],
            Width = 600,
            Height = 600
        };
        chart.AssertSnapshotMatches($"{nameof(AxesTests)}_{nameof(MultipleXAxes_Start_InLine)}");
    }

    [TestMethod]
    public void MultipleXAxes_End()
    {
        var chart = new SKCartesianChart
        {
            Series = [
                new ColumnSeries<double> { Values = [2, 5, 4, 8, 6], ScalesXAt = 0 },
                new ColumnSeries<double> { Values = [20, 50, 40, 80, 60], ScalesXAt = 1 },
                new ColumnSeries<double> { Values = [200, 500, 400, 800, 600], ScalesXAt = 2 }
            ],
            XAxes = [
                new Axis { Name = "X-0 End", Position = AxisPosition.End,
                    NamePaint = new SolidColorPaint(SKColors.Crimson), LabelsPaint = new SolidColorPaint(SKColors.Crimson) },
                new Axis { Name = "X-1 End", Position = AxisPosition.End,
                    NamePaint = new SolidColorPaint(SKColors.SeaGreen), LabelsPaint = new SolidColorPaint(SKColors.SeaGreen) },
                new Axis { Name = "X-2 End", Position = AxisPosition.End,
                    NamePaint = new SolidColorPaint(SKColors.RoyalBlue), LabelsPaint = new SolidColorPaint(SKColors.RoyalBlue) }
            ],
            YAxes = [new Axis()],
            Width = 600,
            Height = 600
        };
        chart.AssertSnapshotMatches($"{nameof(AxesTests)}_{nameof(MultipleXAxes_End)}");
    }

    [TestMethod]
    public void MultipleXAxes_End_InLine()
    {
        var chart = new SKCartesianChart
        {
            Series = [
                new ColumnSeries<double> { Values = [2, 5, 4, 8, 6], ScalesXAt = 0 },
                new ColumnSeries<double> { Values = [20, 50, 40, 80, 60], ScalesXAt = 1 },
                new ColumnSeries<double> { Values = [200, 500, 400, 800, 600], ScalesXAt = 2 }
            ],
            XAxes = [
                new Axis { Name = "X-0 End InLine", Position = AxisPosition.End, InLineNamePlacement = true,
                    NamePaint = new SolidColorPaint(SKColors.Crimson), LabelsPaint = new SolidColorPaint(SKColors.Crimson) },
                new Axis { Name = "X-1 End InLine", Position = AxisPosition.End, InLineNamePlacement = true,
                    NamePaint = new SolidColorPaint(SKColors.SeaGreen), LabelsPaint = new SolidColorPaint(SKColors.SeaGreen) },
                new Axis { Name = "X-2 End InLine", Position = AxisPosition.End, InLineNamePlacement = true,
                    NamePaint = new SolidColorPaint(SKColors.RoyalBlue), LabelsPaint = new SolidColorPaint(SKColors.RoyalBlue) }
            ],
            YAxes = [new Axis()],
            Width = 600,
            Height = 600
        };
        chart.AssertSnapshotMatches($"{nameof(AxesTests)}_{nameof(MultipleXAxes_End_InLine)}");
    }

    [TestMethod]
    public void MultipleXAxes_StartEnd_Mixed()
    {
        var chart = new SKCartesianChart
        {
            Series = [
                new ColumnSeries<double> { Values = [2, 5, 4, 8, 6], ScalesXAt = 0 },
                new ColumnSeries<double> { Values = [20, 50, 40, 80, 60], ScalesXAt = 1 }
            ],
            XAxes = [
                new Axis { Name = "X-0 Start", Position = AxisPosition.Start,
                    NamePaint = new SolidColorPaint(SKColors.Crimson), LabelsPaint = new SolidColorPaint(SKColors.Crimson) },
                new Axis { Name = "X-1 End", Position = AxisPosition.End,
                    NamePaint = new SolidColorPaint(SKColors.SeaGreen), LabelsPaint = new SolidColorPaint(SKColors.SeaGreen) }
            ],
            YAxes = [new Axis()],
            Width = 600,
            Height = 600
        };
        chart.AssertSnapshotMatches($"{nameof(AxesTests)}_{nameof(MultipleXAxes_StartEnd_Mixed)}");
    }

    [TestMethod]
    public void MultipleXAxes_StartEnd_Mixed_InLine()
    {
        var chart = new SKCartesianChart
        {
            Series = [
                new ColumnSeries<double> { Values = [2, 5, 4, 8, 6], ScalesXAt = 0 },
                new ColumnSeries<double> { Values = [20, 50, 40, 80, 60], ScalesXAt = 1 }
            ],
            XAxes = [
                new Axis { Name = "X-0 Start InLine", Position = AxisPosition.Start, InLineNamePlacement = true,
                    NamePaint = new SolidColorPaint(SKColors.Crimson), LabelsPaint = new SolidColorPaint(SKColors.Crimson) },
                new Axis { Name = "X-1 End InLine", Position = AxisPosition.End, InLineNamePlacement = true,
                    NamePaint = new SolidColorPaint(SKColors.SeaGreen), LabelsPaint = new SolidColorPaint(SKColors.SeaGreen) }
            ],
            YAxes = [new Axis()],
            Width = 600,
            Height = 600
        };
        chart.AssertSnapshotMatches($"{nameof(AxesTests)}_{nameof(MultipleXAxes_StartEnd_Mixed_InLine)}");
    }

    [TestMethod]
    public void YAxis_Start_InLine()
    {
        var chart = new SKCartesianChart
        {
            Series = [new ColumnSeries<double> { Values = [2, 5, 4, 8, 6] }],
            XAxes = [new Axis()],
            YAxes = [
                new Axis
                {
                    Name = "Y axis (Start, InLine)",
                    Position = AxisPosition.Start,
                    InLineNamePlacement = true,
                    NamePaint = new SolidColorPaint(SKColors.Crimson),
                    LabelsPaint = new SolidColorPaint(SKColors.Black)
                }
            ],
            Width = 600,
            Height = 600
        };
        chart.AssertSnapshotMatches($"{nameof(AxesTests)}_{nameof(YAxis_Start_InLine)}");
    }

    [TestMethod]
    public void YAxis_End_InLine()
    {
        var chart = new SKCartesianChart
        {
            Series = [new ColumnSeries<double> { Values = [2, 5, 4, 8, 6] }],
            XAxes = [new Axis()],
            YAxes = [
                new Axis
                {
                    Name = "Y axis (End, InLine)",
                    Position = AxisPosition.End,
                    InLineNamePlacement = true,
                    NamePaint = new SolidColorPaint(SKColors.Crimson),
                    LabelsPaint = new SolidColorPaint(SKColors.Black)
                }
            ],
            Width = 600,
            Height = 600
        };
        chart.AssertSnapshotMatches($"{nameof(AxesTests)}_{nameof(YAxis_End_InLine)}");
    }

    [TestMethod]
    public void MultipleYAxes_Start_InLine()
    {
        var chart = new SKCartesianChart
        {
            Series = [
                new LineSeries<double> { Values = [1, 2, 3], ScalesYAt = 0 },
                new ColumnSeries<double> { Values = [10, 20, 30], ScalesYAt = 1 },
                new ScatterSeries<double> { Values = [100, 200, 300], ScalesYAt = 2 }
            ],
            XAxes = [new Axis()],
            YAxes = [
                new Axis { Name = "Y-0 Start InLine", Position = AxisPosition.Start, InLineNamePlacement = true,
                    NamePaint = new SolidColorPaint(SKColors.Crimson), LabelsPaint = new SolidColorPaint(SKColors.Crimson) },
                new Axis { Name = "Y-1 Start InLine", Position = AxisPosition.Start, InLineNamePlacement = true,
                    NamePaint = new SolidColorPaint(SKColors.SeaGreen), LabelsPaint = new SolidColorPaint(SKColors.SeaGreen) },
                new Axis { Name = "Y-2 Start InLine", Position = AxisPosition.Start, InLineNamePlacement = true,
                    NamePaint = new SolidColorPaint(SKColors.RoyalBlue), LabelsPaint = new SolidColorPaint(SKColors.RoyalBlue) }
            ],
            Width = 600,
            Height = 600
        };
        chart.AssertSnapshotMatches($"{nameof(AxesTests)}_{nameof(MultipleYAxes_Start_InLine)}");
    }

    [TestMethod]
    public void MultipleYAxes_End()
    {
        var chart = new SKCartesianChart
        {
            Series = [
                new LineSeries<double> { Values = [1, 2, 3], ScalesYAt = 0 },
                new ColumnSeries<double> { Values = [10, 20, 30], ScalesYAt = 1 },
                new ScatterSeries<double> { Values = [100, 200, 300], ScalesYAt = 2 }
            ],
            XAxes = [new Axis()],
            YAxes = [
                new Axis { Name = "Y-0 End", Position = AxisPosition.End,
                    NamePaint = new SolidColorPaint(SKColors.Crimson), LabelsPaint = new SolidColorPaint(SKColors.Crimson) },
                new Axis { Name = "Y-1 End", Position = AxisPosition.End,
                    NamePaint = new SolidColorPaint(SKColors.SeaGreen), LabelsPaint = new SolidColorPaint(SKColors.SeaGreen) },
                new Axis { Name = "Y-2 End", Position = AxisPosition.End,
                    NamePaint = new SolidColorPaint(SKColors.RoyalBlue), LabelsPaint = new SolidColorPaint(SKColors.RoyalBlue) }
            ],
            Width = 600,
            Height = 600
        };
        chart.AssertSnapshotMatches($"{nameof(AxesTests)}_{nameof(MultipleYAxes_End)}");
    }

    [TestMethod]
    public void MultipleYAxes_End_InLine()
    {
        var chart = new SKCartesianChart
        {
            Series = [
                new LineSeries<double> { Values = [1, 2, 3], ScalesYAt = 0 },
                new ColumnSeries<double> { Values = [10, 20, 30], ScalesYAt = 1 },
                new ScatterSeries<double> { Values = [100, 200, 300], ScalesYAt = 2 }
            ],
            XAxes = [new Axis()],
            YAxes = [
                new Axis { Name = "Y-0 End InLine", Position = AxisPosition.End, InLineNamePlacement = true,
                    NamePaint = new SolidColorPaint(SKColors.Crimson), LabelsPaint = new SolidColorPaint(SKColors.Crimson) },
                new Axis { Name = "Y-1 End InLine", Position = AxisPosition.End, InLineNamePlacement = true,
                    NamePaint = new SolidColorPaint(SKColors.SeaGreen), LabelsPaint = new SolidColorPaint(SKColors.SeaGreen) },
                new Axis { Name = "Y-2 End InLine", Position = AxisPosition.End, InLineNamePlacement = true,
                    NamePaint = new SolidColorPaint(SKColors.RoyalBlue), LabelsPaint = new SolidColorPaint(SKColors.RoyalBlue) }
            ],
            Width = 600,
            Height = 600
        };
        chart.AssertSnapshotMatches($"{nameof(AxesTests)}_{nameof(MultipleYAxes_End_InLine)}");
    }

    [TestMethod]
    public void MultipleYAxes_StartEnd_Mixed()
    {
        var chart = new SKCartesianChart
        {
            Series = [
                new LineSeries<double> { Values = [1, 2, 3], ScalesYAt = 0 },
                new ColumnSeries<double> { Values = [10, 20, 30], ScalesYAt = 1 }
            ],
            XAxes = [new Axis()],
            YAxes = [
                new Axis { Name = "Y-0 Start", Position = AxisPosition.Start,
                    NamePaint = new SolidColorPaint(SKColors.Crimson), LabelsPaint = new SolidColorPaint(SKColors.Crimson) },
                new Axis { Name = "Y-1 End", Position = AxisPosition.End,
                    NamePaint = new SolidColorPaint(SKColors.SeaGreen), LabelsPaint = new SolidColorPaint(SKColors.SeaGreen) }
            ],
            Width = 600,
            Height = 600
        };
        chart.AssertSnapshotMatches($"{nameof(AxesTests)}_{nameof(MultipleYAxes_StartEnd_Mixed)}");
    }

    [TestMethod]
    public void MultipleYAxes_StartEnd_Mixed_InLine()
    {
        var chart = new SKCartesianChart
        {
            Series = [
                new LineSeries<double> { Values = [1, 2, 3], ScalesYAt = 0 },
                new ColumnSeries<double> { Values = [10, 20, 30], ScalesYAt = 1 }
            ],
            XAxes = [new Axis()],
            YAxes = [
                new Axis { Name = "Y-0 Start InLine", Position = AxisPosition.Start, InLineNamePlacement = true,
                    NamePaint = new SolidColorPaint(SKColors.Crimson), LabelsPaint = new SolidColorPaint(SKColors.Crimson) },
                new Axis { Name = "Y-1 End InLine", Position = AxisPosition.End, InLineNamePlacement = true,
                    NamePaint = new SolidColorPaint(SKColors.SeaGreen), LabelsPaint = new SolidColorPaint(SKColors.SeaGreen) }
            ],
            Width = 600,
            Height = 600
        };
        chart.AssertSnapshotMatches($"{nameof(AxesTests)}_{nameof(MultipleYAxes_StartEnd_Mixed_InLine)}");
    }

    [TestMethod]
    public void BothAxesInLine_StartCorner()
    {
        var chart = new SKCartesianChart
        {
            Series = [new ColumnSeries<double> { Values = [2, 5, 4, 8, 6] }],
            XAxes = [
                new Axis { Name = "X Start InLine", Position = AxisPosition.Start, InLineNamePlacement = true,
                    NamePaint = new SolidColorPaint(SKColors.Crimson), LabelsPaint = new SolidColorPaint(SKColors.Black) }
            ],
            YAxes = [
                new Axis { Name = "Y Start InLine", Position = AxisPosition.Start, InLineNamePlacement = true,
                    NamePaint = new SolidColorPaint(SKColors.Crimson), LabelsPaint = new SolidColorPaint(SKColors.Black) }
            ],
            Width = 600,
            Height = 600
        };
        chart.AssertSnapshotMatches($"{nameof(AxesTests)}_{nameof(BothAxesInLine_StartCorner)}");
    }

    [TestMethod]
    public void BothAxesInLine_EndCorner()
    {
        var chart = new SKCartesianChart
        {
            Series = [new ColumnSeries<double> { Values = [2, 5, 4, 8, 6] }],
            XAxes = [
                new Axis { Name = "X End InLine", Position = AxisPosition.End, InLineNamePlacement = true,
                    NamePaint = new SolidColorPaint(SKColors.Crimson), LabelsPaint = new SolidColorPaint(SKColors.Black) }
            ],
            YAxes = [
                new Axis { Name = "Y End InLine", Position = AxisPosition.End, InLineNamePlacement = true,
                    NamePaint = new SolidColorPaint(SKColors.Crimson), LabelsPaint = new SolidColorPaint(SKColors.Black) }
            ],
            Width = 600,
            Height = 600
        };
        chart.AssertSnapshotMatches($"{nameof(AxesTests)}_{nameof(BothAxesInLine_EndCorner)}");
    }

    private class LogarithmicPoint(double x, double y) : IChartEntity
    {
        public double X { get; set; } = x;
        public double Y { get; set; } = y;
        public ChartEntityMetaData? MetaData { get; set; }
        public Coordinate Coordinate => new(X, Math.Log(Y, 10));
    }

    private class LogarithmicPointX(double x, double y) : IChartEntity
    {
        public double X { get; set; } = x;
        public double Y { get; set; } = y;
        public ChartEntityMetaData? MetaData { get; set; }
        public Coordinate Coordinate => new(Math.Log(X, 10), Y);
    }
}
