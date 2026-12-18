using LiveChartsCore.SkiaSharpView.SKCharts;
using SkiaSharp;

namespace Benchmarks;

// Shared surface-allocation + draw helper so each per-series bench file only has to say
// *what* to render, not how.
internal static class BenchHarness
{
    public const int Width = 1000;
    public const int Height = 600;

    // The change an UpdateOnePoint benchmark applies: up on one call, back down on the next. BenchmarkDotNet calls a
    // benchmark a different number of times in every run, and a value that only grows ends up changing the axes, so
    // the bytes per call would depend on the run.
    public static double Nudge(ref int calls) => (calls++ & 1) == 0 ? 0.1 : -0.1;

    // The chart stays loaded between frames, as a chart in a view does. By default an in-memory chart unloads after
    // every image and builds its visuals again on the next one, a cost a chart on screen never pays.
    public static void KeepLoaded(InMemorySkiaSharpChart chart) => chart.ExplicitDisposing = true;

    public static void Render(InMemorySkiaSharpChart chart)
    {
        using var surface = SKSurface.Create(new SKImageInfo(chart.Width, chart.Height))
            ?? throw new InvalidOperationException("Could not allocate SKSurface");
        chart.DrawOnCanvas(surface.Canvas);
    }
}
