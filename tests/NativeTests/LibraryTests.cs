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

using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using JavaScriptTests;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace NativeTests;

[TestClass]
public class LibraryTests
{
    private static readonly string s_folder = Path.Combine(AppContext.BaseDirectory, "Charts");
    private static Dictionary<string, (float[][] Net, float[][] Native)> s_frames = [];

    public static IEnumerable<object[]> Charts =>
        Directory.GetFiles(s_folder, "*.json").Select(x => new object[] { Path.GetFileNameWithoutExtension(x) });

    [ClassInitialize]
    public static async Task Draw(TestContext context)
    {
        NetFrames.Configure();
        _ = App.Library;

        // all of them at the same time, as in an app
        var frames = await Task.WhenAll(Charts.Select(async x =>
        {
            var file = Path.Combine(s_folder, $"{x[0]}.json");
            var native = Task.Run(() => DrawWithTheLibrary(file));
            return (Name: (string)x[0], Net: await NetFrames.Draw(file), Native: await native);
        }));
        s_frames = frames.ToDictionary(x => x.Name, x => (x.Net, x.Native));
    }

    [TestCleanup]
    public void CheckThreads() => Assert.AreEqual(0, App.WrongThreads, "the library called the app from another thread");

    [TestMethod]
    [DynamicData(nameof(Charts))]
    public void TheLibraryDrawsTheSame(string chart)
    {
        var (net, native) = s_frames[chart];

        Assert.IsGreaterThan(20, net[0].Length, "the chart is empty");
        AssertAreSame(net[0], native[0], "the chart");
        AssertAreSame(net[1], native[1], "the chart with the pointer over it");
    }

    [TestMethod]
    public void TheHeaderHasTheFunctionsOfTheLibrary()
    {
        var header = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "native", "livecharts.h"));
        var names = Regex.Matches(header, @"^[\w* ]*?\b(lvc_\w+)\(", RegexOptions.Multiline).Select(x => x.Groups[1].Value).ToArray();

        Assert.HasCount(26, names);
        foreach (var name in names) Assert.IsTrue(NativeLibrary.TryGetExport(App.Library, name, out _), name);
    }

    [TestMethod]
    public void AnErrorInTheJsonHasItsMessage()
    {
        var (chart, error) = App.Run(() =>
        {
            App.Errors.Clear();
            return (App.Load("""{ "series": [{ "type": "column", "valuez": [1] }] }"""), App.Errors.LastOrDefault());
        });

        Assert.AreEqual(0, chart);
        StringAssert.Contains(error, "valuez");
    }

    [TestMethod]
    public void AnUnknownChartIsAnError()
    {
        // an error that leaves the library would close the app
        var errors = App.Run(() =>
        {
            App.Errors.Clear();
            App.Resize(9999, 1, 1);
            App.PointerDown(9999, 1, 1);
            Assert.IsNull(App.GetFrame(9999));
            return App.Errors.Count;
        });

        Assert.AreEqual(3, errors);
    }

    [TestMethod]
    public void TheObjectsChange()
    {
        var chart = Show("""{ "series": [{ "type": "column", "id": "sales", "values": [1, 2, 3] }], "xAxes": [{ "id": "x" }] }""");

        App.Run(() =>
        {
            App.Apply(chart, """{ "op": "add", "target": "sales", "path": "values", "value": 9 }""");
            Assert.AreEqual("[1,2,3,9]", App.Apply(chart, """{ "op": "get", "target": "sales", "path": "values" }"""));

            var axis = App.GetObject(chart, "x");
            App.Write(chart, axis, "minLimit", "-0.25");
            Assert.AreEqual("-0.25", App.Read(chart, axis, "minLimit"));
            return true;
        });

        Assert.IsGreaterThan(20, App.GetLastFrame(chart).Length);
        App.Run(() => { App.Unload(chart); return true; });
    }

    [TestMethod]
    public void TheFunctionsOfTheAppRun()
    {
        var clicked = new List<string?>();
        var labels = 0;
        var chart = 0;

        App.Functions["money"] = (_, numbers, _) => { labels++; return $"${numbers[0]}"; };
        App.Functions["map"] = (_, _, _) => null;
        App.Functions["clicked"] = (kind, _, points) =>
        {
            // the app can use the library while the library waits for it
            clicked.AddRange(points.Select(x => $"{kind} {App.Read(chart, x, "value")}"));
            App.Write(chart, int.Parse(App.Read(chart, points[0], "visual")!.TrimStart('#')), "fill", "\"#ff0000\"");
            return null;
        };

        chart = Show(
            """
            {
              "dataPointerDown": "@clicked",
              "series": [{ "type": "column", "mapping": "@map", "values": [{ "a": 0, "b": 5 }, { "a": 1, "b": 8 }] }],
              "yAxes": [{ "labeler": "@money" }]
            }
            """);
        var before = App.GetLastFrame(chart);

        var (points, requests) = App.Run(() =>
        {
            var place = App.ScaleDataToPixels(chart, 1, 4)!;
            var found = App.GetPointsAt(chart, (float)place[0], (float)place[1]);
            App.PointerDown(chart, (float)place[0], (float)place[1]);
            return (found.Length, App.Requests);
        });
        var after = App.GetLastFrame(chart);

        Assert.IsGreaterThan(0, labels);
        Assert.IsGreaterThan(0, requests);
        Assert.AreEqual(1, points);
        CollectionAssert.AreEqual(new[] { "4 8" }, clicked);
        CollectionAssert.AreNotEqual(before, after, "the column has another color");

        App.Run(() => { App.Unload(chart); return true; });
    }

    [TestMethod]
    public void AnAppThatStopsIsNotCalled()
    {
        const string json = """{ "series": [{ "type": "column", "id": "sales", "values": [1, 2, 3] }] }""";

        for (var i = 0; i < 10; i++)
        {
            // the timers of the charts are waiting when the app stops
            var charts = Enumerable.Range(0, 10).Select(_ => Show(json)).ToArray();
            Thread.Sleep(i * 5);
            App.Stop();
            Thread.Sleep(150);
            App.Restart();

            // the charts of before are not there
            App.Run(() => { App.Errors.Clear(); return App.GetObject(charts[0], "sales"); });
            Assert.HasCount(1, App.Errors);
        }

        Assert.AreEqual(0, App.LostCalls);

        var chart = Show(json);
        Assert.IsGreaterThan(20, App.GetLastFrame(chart).Length);
        App.Run(() => { App.Unload(chart); return true; });
    }

    private static int Show(string json) => App.Run(() =>
    {
        App.Errors.Clear();
        var chart = App.Load(json);
        if (chart == 0) Assert.Fail(App.Errors.LastOrDefault());
        App.Resize(chart, 600, 400);
        return chart;
    });

    private static float[][] DrawWithTheLibrary(string file)
    {
        var chart = Show(File.ReadAllText(file));
        var loaded = App.GetLastFrame(chart);

        App.Run(() => { App.PointerMove(chart, 200, 200); return true; });
        var hovered = App.GetLastFrame(chart);

        App.Run(() => { App.Unload(chart); return true; });
        return [loaded, hovered];
    }

    private static void AssertAreSame(float[] net, float[] native, string name)
    {
        Assert.HasCount(net.Length, native, name);

        // the last digit of a sine or a cosine is not the same in every platform
        for (var i = 0; i < net.Length; i++)
            if (!net[i].Equals(native[i]) && !(Math.Abs(net[i] - native[i]) < 0.0005))
                Assert.Fail($"{name}, the number {i} is {net[i]} in .NET, and {native[i]} in the library");
    }
}
