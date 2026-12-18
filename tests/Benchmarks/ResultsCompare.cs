using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Benchmarks;

// Reads BenchmarkDotNet `*-report-full.json` exports from a base run and a head run,
// matches benchmarks by (method, params), computes a % delta on the bytes allocated per
// call, and emits a markdown table.
//
// Times are not compared: on shared GitHub runners they moved by 15-20% on benchmarks a PR
// did not touch. Bytes allocated per call are a count, not a timing: they repeat to within a
// few bytes between runs. The comparison is informative, it never fails the job.
internal static class ResultsCompare
{
    // a change beyond ±10% is marked 🟢/🔴
    private const double AllocThreshold = 0.10;

    // FirstRender builds a whole new chart on every call, and its bytes per call moved by up to
    // 27% between CI runs of the same code (11% locally), so its change is shown but not
    // marked. Every other benchmark repeats to within a few bytes.
    private const string NoisyAllocations = ".FirstRender";

    public static int Run(ReadOnlySpan<string> args)
    {
        if (args.Length < 2)
        {
            Console.Error.WriteLine("usage: compare <baseDir> <headDir> [outMarkdown]");
            return 64;
        }

        var baseResults = LoadAll(args[0]);
        var headResults = LoadAll(args[1]);
        var outPath = args.Length >= 3 ? args[2] : null;

        var rows = new List<Row>();
        foreach (var (key, head) in headResults)
        {
            baseResults.TryGetValue(key, out var @base);
            rows.Add(new Row(key, @base, head));
        }
        // Also list benchmarks that disappeared
        foreach (var (key, @base) in baseResults)
            if (!headResults.ContainsKey(key))
                rows.Add(new Row(key, @base, null));

        rows.Sort((a, b) => string.CompareOrdinal(a.Key, b.Key));

        var (more, less) = Classify(rows);
        var hasInteresting = more + less > 0;

        var md = RenderMarkdown(rows, more, less);
        if (outPath is not null)
            File.WriteAllText(outPath, md);
        else
            Console.Write(md);

        // Expose a flag to the workflow so it can decide whether to post the table.
        var githubOutput = Environment.GetEnvironmentVariable("GITHUB_OUTPUT");
        if (!string.IsNullOrEmpty(githubOutput))
            File.AppendAllLines(githubOutput, ["has_interesting=" + (hasInteresting ? "true" : "false")]);

        Console.WriteLine($"has_interesting={hasInteresting}");

        return 0;
    }

    private static (int More, int Less) Classify(List<Row> rows)
    {
        var more = 0;
        var less = 0;
        foreach (var row in rows)
        {
            if (row.Base is null || row.Head is null) continue;
            if (!IsAllocChange(row.Base, row.Head, out var pct)) continue;
            if (pct > 0) more++;
            else less++;
        }
        return (more, less);
    }

    private static bool IsAllocChange(BenchmarkStats @base, BenchmarkStats head, out double pct)
    {
        pct = 0;
        if (@base.Allocated is not { } baseBytes || head.Allocated is not { } headBytes || baseBytes <= 0)
            return false;
        pct = (headBytes - baseBytes) / baseBytes;
        return Math.Abs(pct) > AllocThreshold
            && !@base.Name.Contains(NoisyAllocations, StringComparison.Ordinal);
    }

    private static Dictionary<string, BenchmarkStats> LoadAll(string dir)
    {
        var result = new Dictionary<string, BenchmarkStats>(StringComparer.Ordinal);
        foreach (var file in Directory.EnumerateFiles(dir, "*-report-full.json", SearchOption.AllDirectories))
        {
            using var stream = File.OpenRead(file);
            using var doc = JsonDocument.Parse(stream);
            if (!doc.RootElement.TryGetProperty("Benchmarks", out var benchmarks)) continue;

            foreach (var b in benchmarks.EnumerateArray())
            {
                var fullName = b.GetProperty("FullName").GetString() ?? "";

                // If the benchmark errored out (worker crash, no results), Statistics
                // is serialised as null. Skip it so one bad row doesn't kill the diff.
                if (!b.TryGetProperty("Statistics", out var stats)
                    || stats.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                {
                    Console.Error.WriteLine($"warn: no statistics for '{fullName}', skipping.");
                    continue;
                }

                double? allocated = null;
                if (b.TryGetProperty("Memory", out var mem)
                    && mem.ValueKind is JsonValueKind.Object
                    && mem.TryGetProperty("BytesAllocatedPerOperation", out var alloc))
                {
                    allocated = alloc.GetDouble();
                }
                result[fullName] = new BenchmarkStats(fullName, allocated);
            }
        }
        return result;
    }

    private static string RenderMarkdown(List<Row> rows, int more, int less)
    {
        var sb = new StringBuilder();
        // Read by pr-comment.yml for the comment's headline.
        _ = sb.AppendLine(CultureInfo.InvariantCulture, $"<!-- bench-counts alloc-more={more} alloc-less={less} -->");
        _ = sb.AppendLine("| Benchmark | Alloc base | Alloc head | Δ alloc |");
        _ = sb.AppendLine("|---|---:|---:|---:|");
        foreach (var row in rows)
        {
            var @base = row.Base;
            var head = row.Head;
            var baseAlloc = @base?.Allocated is null ? "—" : FormatBytes(@base.Allocated.Value);
            var headAlloc = head?.Allocated is null ? "—" : FormatBytes(head.Allocated.Value);
            var allocDelta = AllocDeltaCell(@base, head);
            // No backticks around the name — comment-progress injects this table into a JS
            // template literal and backticks would close it, producing a syntax error.
            _ = sb.AppendLine(CultureInfo.InvariantCulture, $"| {Short(row.Key)} | {baseAlloc} | {headAlloc} | {allocDelta} |");
        }
        return sb.ToString();
    }

    private static string AllocDeltaCell(BenchmarkStats? @base, BenchmarkStats? head)
    {
        if (@base is null || head is null || @base.Allocated is null || head.Allocated is null) return "—";
        var significant = IsAllocChange(@base, head, out var pct);
        var str = (pct * 100).ToString("+0.0;-0.0;0.0", CultureInfo.InvariantCulture) + "%";
        if (!significant) return str;
        return (pct > 0 ? "🔴 " : "🟢 ") + str;
    }

    private static string FormatBytes(double bytes)
    {
        if (bytes < 1024) return $"{bytes:N0} B";
        if (bytes < 1024 * 1024) return $"{bytes / 1024:N1} KB";
        return $"{bytes / (1024.0 * 1024):N1} MB";
    }

    // Drop the `Benchmarks.` namespace prefix to keep table width readable.
    private static string Short(string fullName) =>
        fullName.StartsWith("Benchmarks.", StringComparison.Ordinal) ? fullName[11..] : fullName;

    private sealed record BenchmarkStats(string Name, double? Allocated);
    private sealed record Row(string Key, BenchmarkStats? Base, BenchmarkStats? Head);
}
