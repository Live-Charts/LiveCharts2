// The same app compiled twice: with WIN2D against LiveChartsCore.Win2D, without it against
// the SkiaSharp WinUI package, so the size and frame numbers compare like for like.

using System.Diagnostics;
using LiveChartsCore;
using LiveChartsCore.Kernel.Sketches;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
#if WIN2D
using LiveChartsCore.Win2D;
using LiveChartsCore.Win2D.WinUI;
#else
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.WinUI;
#endif

namespace SpikeApp;

public static class Program
{
    internal static readonly Stopwatch Clock = Stopwatch.StartNew();

    [STAThread]
    private static void Main(string[] args)
    {
        WinRT.ComWrappersSupport.InitializeComWrappers();
        Application.Start(p =>
        {
            var context = new Microsoft.UI.Dispatching.DispatcherQueueSynchronizationContext(
                Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread());
            SynchronizationContext.SetSynchronizationContext(context);
            _ = new App(args);
        });
    }
}

public sealed class Options
{
    public string Mode { get; set; } = "visual";   // visual | static | update
    public int Points { get; set; } = 1000;
    public int Seconds { get; set; } = 10;
    public string? Out { get; set; }
    public bool Gpu { get; set; }                  // SkiaSharp GPU mode (SKSwapChainPanel)
    public bool Warp { get; set; }                 // Win2D software renderer

    public static Options Parse(string[] args)
    {
        var o = new Options();
        foreach (var a in args)
        {
            var kv = a.TrimStart('-').Split('=', 2);
            var v = kv.Length > 1 ? kv[1] : "true";
            switch (kv[0])
            {
                case "mode": o.Mode = v; break;
                case "points": o.Points = int.Parse(v); break;
                case "seconds": o.Seconds = int.Parse(v); break;
                case "out": o.Out = v; break;
                case "gpu": o.Gpu = bool.Parse(v); break;
                case "warp": o.Warp = bool.Parse(v); break;
            }
        }
        return o;
    }
}

public sealed partial class App(string[] args) : Application
{
#if WIN2D
    private const string Backend = "Win2D";
#else
    private const string Backend = "SkiaSharp";
#endif

    private Window? _window;

    protected override void OnLaunched(LaunchActivatedEventArgs e)
    {
        var o = Options.Parse(args);

        // LiveCharts reports measure failures through Trace.
        Trace.Listeners.Add(new TextWriterTraceListener((o.Out ?? "out") + ".trace"));
        Trace.AutoFlush = true;

        UnhandledException += (_, ex) =>
        {
            File.AppendAllText(o.Out ?? "crash.txt", Environment.NewLine + "CRASH " + ex.Exception);
            ex.Handled = true;
            Environment.Exit(1);
        };

        try { Launch(o); }
        catch (Exception ex) { File.WriteAllText(o.Out ?? "crash.txt", "CRASH " + ex); Environment.Exit(1); }
    }

    private void Launch(Options o)
    {

#if WIN2D
        LiveChartsWin2D.ForceSoftwareRenderer = o.Warp;
#else
        LiveCharts.RenderingSettings.UseGPU = o.Gpu;
#endif

        var chart = new CartesianChart { Background = new SolidColorBrush(Microsoft.UI.Colors.White) };

        _window = new Window { Title = $"LiveCharts {Backend} spike - {o.Mode}", Content = chart };
        _window.AppWindow.Resize(new(1200, 800));
        _window.AppWindow.Move(new(40, 40));

        if (o.Mode == "visual") BuildVisual(chart);
        else BuildPerf(chart, o);

        _window.Activate();

        if (o.Mode == "visual") _ = FinishVisual(chart, o);
        else _ = RunPerf(chart, o);
    }

    private static void BuildVisual(CartesianChart chart)
    {
        chart.Series =
        [
            new ColumnSeries<double>(3, 5, 2, 6, 4, 7, 3, 5),
            new LineSeries<double>(2, 4, 3, 7, 5, 6, 8, 6),
            new LineSeries<double>(5, 2, 6, 3, 7, 2, 4, 3)
        ];
        chart.XAxes = [new Axis { Name = "Month", Labels = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug"], LabelsRotation = 30 }];
        chart.YAxes = [new Axis { Name = "Sales (millions)", MinLimit = 0 }];
    }

    private double[] _data = [];
    private int _offset;

    private void BuildPerf(CartesianChart chart, Options o)
    {
        _data = new double[o.Points];
        Fill(_data, 0);

        chart.AnimationsSpeed = TimeSpan.Zero;
        chart.Series =
        [
            new LineSeries<double>(_data) { GeometryFill = null, GeometryStroke = null, Fill = null }
        ];
    }

    private static void Fill(double[] data, int offset)
    {
        for (var i = 0; i < data.Length; i++)
            data[i] = 50 + 30 * Math.Sin((i + offset) * 0.02) + 10 * Math.Sin((i + offset) * 0.31);
    }

    private async Task FinishVisual(CartesianChart chart, Options o)
    {
        var firstUpdate = -1L;
        chart.UpdateFinished += _ => { if (firstUpdate < 0) firstUpdate = Program.Clock.ElapsedMilliseconds; };

        await Task.Delay(4000); // let the 800 ms animations end

        Write(o,
            ("Backend", Backend),
            ("Renderer", ((IChartView)chart).CoreCanvas.RendererName),
            ("FirstMeasureMs", firstUpdate),
            ("WorkingSetMB", Process.GetCurrentProcess().WorkingSet64 / 1024d / 1024d),
            ("Scale", _window!.Content.XamlRoot.RasterizationScale)
#if WIN2D
            , ("Size", $"{chart.ActualWidth}x{chart.ActualHeight}")
            , ("Drawables", ((IChartView)chart).CoreCanvas.DrawablesCount)
#endif
            );
        // the runner takes a screenshot, then closes the window.
    }

    private async Task RunPerf(CartesianChart chart, Options o)
    {
        await Task.Delay(2000);

        var intervals = new List<double>();
        var last = Program.Clock.Elapsed.TotalMilliseconds;
        var end = last + o.Seconds * 1000;
        var tcs = new TaskCompletionSource();

        void OnRendering(object? s, object e)
        {
            var now = Program.Clock.Elapsed.TotalMilliseconds;
            intervals.Add(now - last);
            last = now;

            if (o.Mode == "update")
            {
                Fill(_data, _offset += 5);
                chart.CoreChart.Update(new() { IsAutomaticUpdate = false, Throttling = false });
            }
            else
            {
                // redraw only, no measure: the cost is the backend drawing the same frame.
                ((IChartView)chart).CoreCanvas.Invalidate();
            }

            if (now >= end) tcs.TrySetResult();
        }

        CompositionTarget.Rendering += OnRendering;
        await tcs.Task;
        CompositionTarget.Rendering -= OnRendering;

        intervals.RemoveAt(0);
        var sorted = intervals.OrderBy(x => x).ToArray();

        Write(o,
            ("Backend", Backend),
            ("Renderer", ((IChartView)chart).CoreCanvas.RendererName),
            ("Mode", o.Mode),
            ("Points", o.Points),
            ("Frames", intervals.Count),
            ("Fps", intervals.Count / (intervals.Sum() / 1000)),
            ("MeanMs", intervals.Average()),
            ("P95Ms", sorted[(int)(sorted.Length * 0.95)]),
            ("MaxMs", sorted[^1]),
            ("WorkingSetMB", Process.GetCurrentProcess().WorkingSet64 / 1024d / 1024d));

        _window!.Close();
    }

    // key=value lines, no JSON serializer so the app also runs when published with Native AOT.
    private static void Write(Options o, params (string Key, object Value)[] values)
    {
        var text = string.Join(Environment.NewLine, values.Select(v =>
            $"{v.Key}={(v.Value is double d ? d.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) : v.Value)}"));
        if (o.Out is null) Debug.WriteLine(text);
        else File.WriteAllText(o.Out, text);
    }
}
