using System.Reflection;
using BenchmarkDotNet.Attributes;

// Bytes allocated per call of every [Benchmark] method in tests/Benchmarks: the bench's [GlobalSetup], a warm-up,
// then GC.GetTotalAllocatedBytes(precise) over `measured` calls (every thread). Deterministic for a given build.
// usage: AllocProbe [filter] [warmup] [measured]
var filter = args.Length > 0 ? args[0] : "";
var warmup = args.Length > 1 ? int.Parse(args[1]) : 5;
var measured = args.Length > 2 ? int.Parse(args[2]) : 20;
var types = args.Contains("types") ? new AllocTypes() : null;
// "live": the charts stay loaded between images (ExplicitDisposing), as a chart in a view does; by default an
// in-memory chart unloads after every image
var live = args.Contains("live");

var benches = typeof(Benchmarks.LineSeriesBench).Assembly.GetTypes()
    .Where(t => t.GetMethods().Any(m => m.GetCustomAttribute<BenchmarkAttribute>() is not null))
    .OrderBy(t => t.Name);

var s_explicitDisposing = typeof(LiveChartsCore.SkiaSharpView.SKCharts.InMemorySkiaSharpChart)
    .GetProperty("ExplicitDisposing", BindingFlags.Instance | BindingFlags.NonPublic)!; // internal

Console.WriteLine("bench\tparams\tmethod\tbytes/call\tgen0/call\tus/call");
foreach (var type in benches)
{
    var param = type.GetFields().FirstOrDefault(f => f.GetCustomAttribute<ParamsAttribute>() is not null);
    var values = param?.GetCustomAttribute<ParamsAttribute>()!.Values ?? [null];
    foreach (var value in values)
    {
        foreach (var method in type.GetMethods().Where(m => m.GetCustomAttribute<BenchmarkAttribute>() is not null))
        {
            var name = $"{type.Name}.{method.Name}";
            if (filter.Length > 0 && name != filter) continue;

            // a fresh bench per method, as BenchmarkDotNet does (one process per benchmark)
            var bench = Activator.CreateInstance(type)!;
            param?.SetValue(bench, value);
            type.GetMethods().FirstOrDefault(m => m.GetCustomAttribute<GlobalSetupAttribute>() is not null)?.Invoke(bench, null);

            if (live)
                foreach (var f in type.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public))
                    if (f.GetValue(bench) is LiveChartsCore.SkiaSharpView.SKCharts.InMemorySkiaSharpChart c) s_explicitDisposing.SetValue(c, true);

            var call = method.CreateDelegate<Action>(bench);
            for (var i = 0; i < warmup; i++) call();

            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            var gen0 = GC.CollectionCount(0);
            var before = GC.GetTotalAllocatedBytes(precise: true);
            if (types is not null) types.On = true;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            for (var i = 0; i < measured; i++) call();
            clock.Stop();
            if (types is not null) types.On = false;
            var after = GC.GetTotalAllocatedBytes(precise: true);
            var gcs = GC.CollectionCount(0) - gen0;

            Console.WriteLine($"{type.Name}\t{value}\t{method.Name}\t{(after - before) / measured}\t{(double)gcs / measured:F2}\t{clock.Elapsed.TotalMilliseconds * 1000 / measured:F0}");
        }
    }
}

if (types is not null)
{
    var total = types.Bytes.Values.Sum();
    Console.WriteLine($"\nsampled by type ({total / 1024} KB sampled):");
    foreach (var (type, bytes) in types.Bytes.OrderByDescending(kv => kv.Value).Take(25))
        Console.WriteLine($"{bytes * 100.0 / total,6:F1}%  {type}");
}
