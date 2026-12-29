using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.SKCharts;
using LiveChartsCore.Themes;

// the clock of the animations is shared by all the charts.
[assembly: DoNotParallelize]

namespace DrawCommandsTests;

[TestClass]
public static class TestsInitializer
{
    // The commands do not have the themes yet, both backends start from an empty one.
    // A chart updates itself a moment after a property changes, in other thread. The tests measure and draw when they
    // need it, so that update must never come in the middle.
    [AssemblyInitialize]
    public static void Initialize(TestContext _) =>
        LiveCharts.Configure(config => config
            .AddSkiaSharp()
            .AddDefaultMappers()
            .WithUpdateThrottlingTimeout(TimeSpan.FromDays(1))
            .HasTheme(static theme => theme
                .HasDefaultTooltip(static () => new SKDefaultTooltip())
                .HasDefaultLegend(static () => new SKDefaultLegend())));
}
