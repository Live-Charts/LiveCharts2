using LiveChartsCore;
using LiveChartsCore.Cli;
using LiveChartsCore.SkiaSharpView;
using SkiaSharp;
using SkiaThemes = LiveChartsCore.SkiaSharpView.ThemesExtensions;

// the clock of the animations is shared by all the charts.
[assembly: DoNotParallelize]

namespace DrawCommandsTests;

[TestClass]
public static class TestsInitializer
{
    public static SkiaTexts Texts { get; } = new();

    // A chart updates itself a moment after a property changes, in other thread. The tests measure and draw when they
    // need it, so that update must never come in the middle.
    [AssemblyInitialize]
    public static void Initialize(TestContext _)
    {
        LiveCharts.Configure(config => SkiaThemes.AddDefaultTheme(config)
            .AddSkiaSharp()
            .AddDefaultMappers()
            // the font of the machine, then a text with other alphabet does not change the default one
            .HasTextSettings(new TextSettings { DefaultTypeface = SKTypeface.Default })
            .WithUpdateThrottlingTimeout(TimeSpan.FromDays(1)));

        LiveChartsDrawCommands.Configure(config => config.UseDefaults(Texts));
    }
}
