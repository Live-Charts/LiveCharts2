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
using SkiaSharp;

namespace LiveChartsCore.Cli;

/// <summary>
/// Draws the chart of a JSON in an image, as it is when its animations end.
/// </summary>
public static class ChartImage
{
    static ChartImage() =>
        LiveChartsDrawCommands.Configure(config => config
            .UseDefaults(Texts)
            // a chart is measured once, not a moment after a property changes
            .WithUpdateThrottlingTimeout(TimeSpan.FromDays(1)));

    /// <summary>Gets the texts of the images.</summary>
    public static ToolTexts Texts { get; } = new();

    /// <summary>Gets a chart as a PNG file.</summary>
    /// <param name="json">The JSON of the chart.</param>
    /// <param name="width">The width of the chart.</param>
    /// <param name="height">The height of the chart.</param>
    /// <param name="scale">The pixels of each unit, with 2 it is the same chart with more detail.</param>
    public static SKData GetPng(string json, int width, int height, float scale)
    {
        var view = JsonChart.Load(json).View;
        var writer = new CommandsWriter();

        view.Resize(width, height);
        view.DrawImage(writer);

        using var bitmap = new SKBitmap((int)(width * scale), (int)(height * scale), SKColorType.Rgba8888, SKAlphaType.Premul);
        using var canvas = new SKCanvas(bitmap);
        using var painter = new SkiaPainter(Texts);

        canvas.Scale(scale);
        painter.Paint(canvas, writer.Frame);

        return bitmap.Encode(SKEncodedImageFormat.Png, 100);
    }
}
