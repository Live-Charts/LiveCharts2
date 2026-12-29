using LiveChartsCore;
using LiveChartsCore.DrawCommands;
using LiveChartsCore.DrawCommands.Drawing;

[assembly: DoNotParallelize]

namespace JsonTests;

[TestClass]
public static class TestsInitializer
{
    // the charts are measured when a test needs it, not a moment after a property changes
    [AssemblyInitialize]
    public static void Initialize(TestContext _) =>
        LiveChartsDrawCommands.Configure(config => config
            .UseDefaults(new Texts())
            .WithUpdateThrottlingTimeout(TimeSpan.FromDays(1)));

    // each character has the same width, then the tests do not depend on the fonts of the machine
    private sealed class Texts : ITextMeasurer
    {
        public string DefaultFamily => "Test";

        public FontMetrics GetMetrics(string family, int weight, int slant) =>
            new(-0.8f * LabelFont.MetricsSize, 0.2f * LabelFont.MetricsSize, 0, 0.7f * LabelFont.MetricsSize);

        // a bold text is wider
        public int[] GetAdvances(string family, int weight, int slant, string text) =>
            [.. text.EnumerateRunes().Select(_ => LabelFont.AdvancesSize * (400 + weight) / 1600)];

        public bool HasFamily(string family) => true;
    }
}
