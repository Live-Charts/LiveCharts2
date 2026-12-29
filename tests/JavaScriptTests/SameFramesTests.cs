// The MIT License(MIT)
//
// Copyright(c) 2021 Alberto Rodriguez Orozco & LiveCharts Contributors
//
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
//
// The above copyright notice and this permission notice shall be included in all
// copies or substantial portions of the Software.
//
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
// SOFTWARE.

using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using LiveChartsCore.DrawCommands;
using LiveChartsCore.DrawCommands.Drawing;
using LiveChartsCore.Json;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace JavaScriptTests;

[TestClass]
public class SameFramesTests
{
    private static readonly string s_folder = Path.Combine(AppContext.BaseDirectory, "Charts");
    private static JsonElement s_wasm;
    private static Dictionary<string, float[][]> s_net = [];

    public static IEnumerable<object[]> Charts =>
        Directory.GetFiles(s_folder, "*.json").Select(x => new object[] { Path.GetFileNameWithoutExtension(x) });

    [ClassInitialize]
    public static async Task Draw(TestContext context)
    {
        LiveChartsDrawCommands.Configure(config => config.UseDefaults(new TestTexts()));

        s_wasm = await DrawWithWasm();

        var charts = Charts.Select(x => (string)x[0]).ToArray();
        var frames = await Task.WhenAll(charts.Select(DrawWithNet));
        s_net = charts.Zip(frames).ToDictionary(x => x.First, x => x.Second);
    }

    [TestMethod]
    [DynamicData(nameof(Charts))]
    public void TheWasmDrawsTheSame(string chart)
    {
        var wasm = s_wasm.GetProperty(chart);
        if (wasm.TryGetProperty("error", out var error)) Assert.Fail(error.GetString());

        var frames = wasm.GetProperty("frames");

        Assert.IsGreaterThan(20, s_net[chart][0].Length, "the chart is empty");
        AssertAreSame(s_net[chart][0], frames[0], "the chart");
        AssertAreSame(s_net[chart][1], frames[1], "the chart with the pointer over it");
    }

    private static void AssertAreSame(float[] net, JsonElement wasmBytes, string name)
    {
        var wasm = MemoryMarshal.Cast<byte, float>(wasmBytes.GetBytesFromBase64()).ToArray();

        Assert.HasCount(net.Length, wasm, name);

        // the last digit of a sine or a cosine is not the same in every platform
        for (var i = 0; i < net.Length; i++)
            if (!net[i].Equals(wasm[i]) && !(Math.Abs(net[i] - wasm[i]) < 0.0005))
                Assert.Fail($"{name}, the number {i} is {net[i]} in .NET, and {wasm[i]} in the .wasm");
    }

    // all the charts are in one process, as in a page
    private static async Task<JsonElement> DrawWithWasm()
    {
        var wasm = Path.Combine(AppContext.BaseDirectory, "wasm");
        if (!File.Exists(Path.Combine(wasm, "LiveCharts.wasm")))
            throw new Exception("The .wasm is missing, run: dotnet publish -c Release -o out, in src/LiveChartsCore.JavaScript");

        var start = new ProcessStartInfo("node", [Path.Combine(AppContext.BaseDirectory, "frames.mjs"), wasm, s_folder])
        {
            RedirectStandardOutput = true
        };

        using var node = Process.Start(start)!;
        var json = await node.StandardOutput.ReadToEndAsync();
        await node.WaitForExitAsync();

        Assert.AreEqual(0, node.ExitCode, "frames.mjs failed");
        return JsonDocument.Parse(json).RootElement;
    }

    // the same steps of frames.mjs
    private static async Task<float[][]> DrawWithNet(string chart)
    {
        var view = JsonChart.Load(await File.ReadAllTextAsync(Path.Combine(s_folder, $"{chart}.json"))).View;

        view.Load();
        view.Resize(600, 400);
        var loaded = await GetLastFrame();

        view.PointerMove(200, 200);
        var hovered = await GetLastFrame();

        view.Unload();
        return [loaded, hovered];

        async Task<float[]> GetLastFrame()
        {
            var writer = new CommandsWriter();
            float[] last = [];

            for (var quiet = 0; quiet < 25; quiet++)
            {
                if (view.DrawFrame(writer)) (last, quiet) = (writer.Frame.ToArray(), 0);
                await Task.Delay(20);
            }

            return last;
        }
    }

    private sealed class TestTexts : ITextMeasurer
    {
        public string DefaultFamily => "Test";

        public bool HasFamily(string family) => true;

        public FontMetrics GetMetrics(string family, int weight, int slant) => new(1900, 500, 60, 1450);

        public int[] GetAdvances(string family, int weight, int slant, string text) =>
            [.. text.EnumerateRunes().Select(x => 200 + x.Value % 7 * 20 + (weight > 400 ? 15 : 0))];
    }
}
