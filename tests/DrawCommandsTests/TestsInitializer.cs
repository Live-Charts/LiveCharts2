using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using SkiaThemes = LiveChartsCore.SkiaSharpView.ThemesExtensions;

// the clock of the animations is shared by all the charts.
[assembly: DoNotParallelize]

namespace DrawCommandsTests;

[TestClass]
public static class TestsInitializer
{
    // A chart updates itself a moment after a property changes, in other thread. The tests measure and draw when they
    // need it, so that update must never come in the middle.
    [AssemblyInitialize]
    public static void Initialize(TestContext _)
    {
        LiveCharts.Configure(config => SkiaThemes.AddDefaultTheme(config)
            .AddSkiaSharp()
            .AddDefaultMappers()
            // the font of the machine, then a text with other alphabet does not change the default one
            .HasTextSettings(new TextSettings { DefaultTypeface = SkiaTexts.Default })
            .WithUpdateThrottlingTimeout(TimeSpan.FromDays(1)));

        LiveChartsDrawCommands.Configure(config => config.UseDefaults(new SkiaTexts()));
    }
}
