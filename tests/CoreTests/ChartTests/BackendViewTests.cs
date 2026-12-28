using System;
using System.Collections.Generic;
using System.Linq;
using LiveChartsCore;
using LiveChartsCore.Defaults;
using LiveChartsCore.Drawing;
using LiveChartsCore.Geo;
using LiveChartsCore.Kernel;
using LiveChartsCore.Kernel.Providers;
using LiveChartsCore.Kernel.Sketches;
using LiveChartsCore.Measure;
using LiveChartsCore.Motion;
using LiveChartsCore.Painting;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Drawing.Geometries;
using LiveChartsCore.SkiaSharpView.SKCharts;
using LiveChartsCore.Themes;
using LiveChartsCore.VisualElements;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CoreTests.ChartTests;

// Two backends in the same app: a view that has its own settings (IBackendView) takes the provider and the theme
// from them, and never from the global ones. The views without settings keep using LiveCharts.DefaultSettings.
[TestClass]
public class BackendViewTests
{
    private sealed class RecordingProvider : SkiaSharpProvider
    {
        private readonly int _threadId = Environment.CurrentManagedThreadId;

        public HashSet<string> Calls { get; } = [];

        // a chart of another test could still be updating in another thread, with the global provider.
        private void Record(string call)
        {
            if (Environment.CurrentManagedThreadId == _threadId) _ = Calls.Add(call);
        }

        public override DataFactory<TModel> GetDefaultDataFactory<TModel>()
        {
            Record(nameof(GetDefaultDataFactory));
            return base.GetDefaultDataFactory<TModel>();
        }

        public override ISeriesRenderOverride? GetRenderOverride(ISeries series)
        {
            Record(nameof(GetRenderOverride));
            return base.GetRenderOverride(series);
        }

        public override IMapFactory GetDefaultMapFactory()
        {
            Record(nameof(GetDefaultMapFactory));
            return base.GetDefaultMapFactory();
        }

        public override ICartesianAxis GetDefaultCartesianAxis()
        {
            Record(nameof(GetDefaultCartesianAxis));
            return base.GetDefaultCartesianAxis();
        }

        public override IPolarAxis GetDefaultPolarAxis()
        {
            Record(nameof(GetDefaultPolarAxis));
            return base.GetDefaultPolarAxis();
        }

        public override Paint GetSolidColorPaint(LvcColor color)
        {
            Record(nameof(GetSolidColorPaint));
            return base.GetSolidColorPaint(color);
        }

        public override BoundedDrawnGeometry InitializeZoommingSection(CoreMotionCanvas canvas)
        {
            Record(nameof(InitializeZoommingSection));
            return base.InitializeZoommingSection(canvas);
        }
    }

    private sealed class OwnCartesianChart(LiveChartsSettings settings) : SKCartesianChart, IBackendView
    {
        public LiveChartsSettings Settings { get; } = settings;
    }

    private sealed class OwnPieChart(LiveChartsSettings settings) : SKPieChart, IBackendView
    {
        public LiveChartsSettings Settings { get; } = settings;
    }

    private sealed class OwnPolarChart(LiveChartsSettings settings) : SKPolarChart, IBackendView
    {
        public LiveChartsSettings Settings { get; } = settings;
    }

    private sealed class OwnGeoMap(LiveChartsSettings settings) : SKGeoMap, IBackendView
    {
        public LiveChartsSettings Settings { get; } = settings;
    }

    // runs the test with a recording provider as the global one, and another one for the views with settings.
    private static void WithTwoBackends(Action<RecordingProvider, RecordingProvider, LiveChartsSettings> test)
    {
        var global = new RecordingProvider();
        var own = new RecordingProvider();
        var settings = new LiveChartsSettings().HasProvider(own).AddDefaultTheme();

        try
        {
            LiveCharts.Configure(s => s.HasProvider(global));
            test(global, own, settings);
        }
        finally
        {
            LiveCharts.Configure(s => s.AddSkiaSharp());
        }
    }

    private static void AssertOnlyOwn(RecordingProvider global, RecordingProvider own, params string[] expected)
    {
        Assert.AreEqual(string.Empty, string.Join(", ", global.Calls), "the global provider must not be used");
        foreach (var call in expected)
            Assert.IsTrue(own.Calls.Contains(call), $"{call} must be asked to the provider of the view");
    }

    [TestMethod]
    public void CartesianChart_UsesTheProviderOfItsView() =>
        WithTwoBackends((global, own, settings) =>
        {
            var chart = new OwnCartesianChart(settings)
            {
                Width = 600,
                Height = 400,
                LegendPosition = LegendPosition.Right,
                Series = [
                    new LineSeries<double> { Values = [1, 2, 3] },
                    new ColumnSeries<double> { Values = [1, 2, 3] },
                    new RowSeries<double> { Values = [1, 2, 3] },
                    new HeatSeries<WeightedPoint> { Values = [new(0, 0, 1), new(1, 1, 2)] },
                    new BoxSeries<BoxValue> { Values = [new(5, 4, 2, 1, 3)] },
                    new CandlesticksSeries<FinancialPointI> { Values = [new(5, 4, 2, 1)] }
                ]
            };

            _ = chart.GetImage();
            ((CartesianChartEngine)chart.CoreChart).StartZoomingSection(ZoomAndPanMode.ZoomX, new(300, 200));

            AssertOnlyOwn(
                global, own,
                nameof(ChartEngine.GetDefaultDataFactory), nameof(ChartEngine.GetRenderOverride),
                nameof(ChartEngine.GetDefaultCartesianAxis), nameof(ChartEngine.GetSolidColorPaint),
                nameof(ChartEngine.InitializeZoommingSection));
        });

    [TestMethod]
    public void PieChart_UsesTheProviderOfItsView() =>
        WithTwoBackends((global, own, settings) =>
        {
            var chart = new OwnPieChart(settings)
            {
                Width = 600,
                Height = 400,
                Series = [new PieSeries<double> { Values = [1] }, new PieSeries<double> { Values = [2] }]
            };

            _ = chart.GetImage();

            AssertOnlyOwn(global, own, nameof(ChartEngine.GetDefaultDataFactory));
        });

    [TestMethod]
    public void PolarChart_UsesTheProviderOfItsView() =>
        WithTwoBackends((global, own, settings) =>
        {
            var chart = new OwnPolarChart(settings)
            {
                Width = 600,
                Height = 400,
                Series = [new PolarLineSeries<double> { Values = [1, 2, 3] }]
            };

            _ = chart.GetImage();

            AssertOnlyOwn(
                global, own,
                nameof(ChartEngine.GetDefaultDataFactory), nameof(ChartEngine.GetDefaultPolarAxis));
        });

    [TestMethod]
    public void GeoMap_UsesTheProviderOfItsView() =>
        WithTwoBackends((global, own, settings) =>
        {
            var series = new HeatLandSeries { Lands = [new() { Name = "mex", Value = 10 }] };
            var chart = new OwnGeoMap(settings) { Width = 600, Height = 400, Series = [series] };

            // the paints that a Skia view and a Skia series create for themselves are not part of this test.
            global.Calls.Clear();
            string[] expected = [nameof(ChartEngine.GetDefaultMapFactory), nameof(ChartEngine.GetSolidColorPaint)];

            // created with the chart
            AssertOnlyOwn(global, own, expected);

            // the lands
            own.Calls.Clear();
            _ = chart.GetImage();
            AssertOnlyOwn(global, own, nameof(ChartEngine.GetSolidColorPaint));

            // and created again when the map comes back
            chart.CoreChart.Unload();
            own.Calls.Clear();
            chart.CoreChart.Load();
            AssertOnlyOwn(global, own, expected);
        });

    [TestMethod]
    public void HoveringAndRemovingASeries_UseTheProviderOfTheView() =>
        WithTwoBackends((global, own, settings) =>
        {
            var chart = new OwnCartesianChart(settings)
            {
                Width = 600,
                Height = 400,
                ExplicitDisposing = true,
                Series = [new LineSeries<double> { Values = [1, 2, 3] }]
            };
            _ = chart.GetImage();

            own.Calls.Clear();
            _ = chart.GetPointsAt(new LvcPointD(300, 200), FindingStrategy.CompareAll).ToArray();
            AssertOnlyOwn(global, own, nameof(ChartEngine.GetRenderOverride));

            // the chart has no series now, only the removed one asks for its override.
            own.Calls.Clear();
            chart.Series = [];
            _ = chart.GetImage();
            AssertOnlyOwn(global, own, nameof(ChartEngine.GetRenderOverride));
        });

#pragma warning disable CS0618 // Obsolete, but they still ask for a paint
    [TestMethod]
    public void ThePanels_UseTheProviderOfTheView()
    {
        VisualElement[] panels = [
            new StackPanel<RectangleGeometry>(),
            new TableLayout<RectangleGeometry>(),
            new RelativePanel<RectangleGeometry>()
        ];

        foreach (var panel in panels)
        {
            WithTwoBackends((global, own, settings) =>
            {
                var chart = new OwnPieChart(settings);
                panel.Invalidate(chart.CoreChart);
                AssertOnlyOwn(global, own, nameof(ChartEngine.GetSolidColorPaint));
            });
        }
    }
#pragma warning restore CS0618

    [TestMethod]
    public void RemovingASeriesThatWasNeverDrawn_DoesNotAskForAProvider() =>
        WithTwoBackends((global, own, settings) =>
        {
            var chart = new OwnCartesianChart(settings);
            var series = new LineSeries<double> { Values = [1, 2, 3] };

            series.RestartAnimations();
            series.RemoveFromUI(chart.CoreChart);

            Assert.IsEmpty(global.Calls);
            Assert.IsEmpty(own.Calls);
        });

    [TestMethod]
    public void TheThemeComesFromTheBackendOfTheView()
    {
        var settings = new LiveChartsSettings().HasProvider(new RecordingProvider()).AddDefaultTheme();

        var own = new OwnCartesianChart(settings);
        var common = new SKCartesianChart();
        var custom = new Theme();

        Assert.AreSame(settings.GetTheme(), own.CoreChart.GetTheme());
        Assert.AreSame(LiveCharts.DefaultSettings.GetTheme(), common.CoreChart.GetTheme());
        Assert.AreNotSame(own.CoreChart.GetTheme(), common.CoreChart.GetTheme());

        // the theme of the chart still wins
        own.ChartTheme = custom;
        Assert.AreSame(custom, own.CoreChart.GetTheme());
    }

    [TestMethod]
    public void AViewWithoutSettings_KeepsTheGlobalProvider() =>
        WithTwoBackends((global, own, settings) =>
        {
            var chart = new SKCartesianChart
            {
                Width = 600,
                Height = 400,
                Series = [new LineSeries<double> { Values = [1, 2, 3] }]
            };

            _ = chart.GetImage();

            Assert.IsTrue(global.Calls.Contains(nameof(ChartEngine.GetDefaultDataFactory)));
            Assert.IsTrue(global.Calls.Contains(nameof(ChartEngine.GetDefaultCartesianAxis)));
            Assert.IsEmpty(own.Calls);
        });

    [TestMethod]
    public void TheFallbackProvider_IsOnlyUsedWithoutAnotherOne()
    {
        var fallback = new RecordingProvider();
        var provider = new RecordingProvider();

        var settings = new LiveChartsSettings();
        _ = Assert.ThrowsExactly<NotImplementedException>(() => settings.GetProvider());

        _ = settings.HasFallbackProvider(fallback);
        Assert.AreSame(fallback, settings.GetProvider());

        _ = settings.HasProvider(provider);
        Assert.AreSame(provider, settings.GetProvider());
    }
}
