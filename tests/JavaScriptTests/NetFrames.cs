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

using LiveChartsCore.DrawCommands;
using LiveChartsCore.DrawCommands.Drawing;
using LiveChartsCore.Json;

namespace JavaScriptTests;

/// <summary>
/// Draws a chart with .NET, the other languages must draw the same. NativeTests also uses this file.
/// </summary>
internal static class NetFrames
{
    /// <summary>Sets the texts, call it once.</summary>
    public static void Configure() => LiveChartsDrawCommands.Configure(config => config.UseDefaults(new TestTexts()));

    /// <summary>Gets the last frame of a chart, and the last one with the pointer over it.</summary>
    public static async Task<float[][]> Draw(string file)
    {
        var view = JsonChart.Load(await File.ReadAllTextAsync(file)).View;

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
