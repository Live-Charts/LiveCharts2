using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Environments;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Engines;
using BenchmarkDotNet.Running;
using LiveChartsCore;
using LiveChartsCore.Motion;
using LiveChartsCore.SkiaSharpView;

namespace Benchmarks;

public static class Program
{
    public static int Main(string[] args)
    {
        // `compare <baseJsonDir> <headJsonDir> [outMarkdown]` reads BenchmarkDotNet
        // `-report-full.json` exports from two runs and emits a markdown delta table.
        if (args.Length > 0 && args[0] == "compare")
            return ResultsCompare.Run(args.AsSpan(1));

        // Configure LiveCharts once, and disable animations so we measure only the
        // invalidate/draw cost — not time spent waiting for motion to settle.
        LiveCharts.Configure(config => config.UseDefaults());
        CoreMotionCanvas.IsTesting = true;

        // Only the bytes allocated per call are compared (see ResultsCompare). They are a count,
        // not a timing, so a short run measures them: the monitoring strategy skips the pilot and
        // overhead stages that tune a run for timing, and runs a fixed 16 calls per iteration.
        // Tiered compilation is off: no call runs unoptimized code that allocates where optimized
        // code does not (an Enum.HasFlag box), and the bytes do not depend on when the background
        // JIT finishes.
        var job = Job.Default
            .WithRuntime(CoreRuntime.Core80)
            .WithStrategy(RunStrategy.Monitoring)
            .WithWarmupCount(1)
            .WithIterationCount(3)
            .WithInvocationCount(16)
            .WithEnvironmentVariable("DOTNET_TieredCompilation", "0");

        _ = BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args, DefaultConfig.Instance.AddJob(job));
        return 0;
    }
}
