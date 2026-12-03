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

using System;
using LiveChartsCore;
using LiveChartsCore.Kernel;
using LiveChartsCore.Measure;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.SKCharts;
using LiveChartsCore.Themes;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace SnapshotTests;

// Each feeling, light and dark, on a line chart, stacked columns with names and a doughnut. The charts set no
// colors, sizes or fonts: everything that differs between the images comes from the feeling.
[TestClass]
public class FeelingsTests
{
    [TestMethod]
    [DataRow("Clean")]
    [DataRow("Precise")]
    [DataRow("Futuristic")]
    [DataRow("Editorial")]
    [DataRow("Playful")]
    [DataRow("Terminal")]
    [DataRow("Vintage")]
    [DataRow("Industrial")]
    public void Feeling(string feeling)
    {
        foreach (var variant in new[] { LvcThemeKind.Light, LvcThemeKind.Dark })
        {
            var theme = Build(feeling, variant);
            var name = $"{nameof(FeelingsTests)}_{feeling}_{variant}";

            new SKCartesianChart
            {
                Width = 500,
                Height = 300,
                ChartTheme = theme,
                LegendPosition = LegendPosition.Top,
                Series =
                [
                    new LineSeries<double> { Name = "This year", Values = [14, 15, 17, 16, 19, 21, 20, 23, 25, 24, 27, 29] },
                    new LineSeries<double> { Name = "Last year", Values = [11, 10, 12, 13, 13, 15, 16, 16, 18, 19, 19, 21] }
                ],
                XAxes = [new Axis { Labels = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"] }]
            }.AssertSnapshotMatches($"{name}_Lines");

            new SKCartesianChart
            {
                Width = 500,
                Height = 300,
                ChartTheme = theme,
                LegendPosition = LegendPosition.Top,
                Series =
                [
                    new StackedColumnSeries<int> { Name = "Web", Values = [142, 158, 151, 176, 92] },
                    new StackedColumnSeries<int> { Name = "App", Values = [98, 104, 117, 121, 64] },
                    new StackedColumnSeries<int> { Name = "Store", Values = [40, 36, 52, 47, 30] }
                ],
                XAxes = [new Axis { Labels = ["Week 1", "Week 2", "Week 3", "Week 4", "Week 5"] }]
            }.AssertSnapshotMatches($"{name}_Columns");

            new SKPieChart
            {
                Width = 500,
                Height = 300,
                ChartTheme = theme,
                LegendPosition = LegendPosition.Right,
                Series =
                [
                    new PieSeries<int> { Name = "Desktop", Values = [6], InnerRadius = 60 },
                    new PieSeries<int> { Name = "Mobile", Values = [5], InnerRadius = 60 },
                    new PieSeries<int> { Name = "Tablet", Values = [3], InnerRadius = 60 },
                    new PieSeries<int> { Name = "Other", Values = [2], InnerRadius = 60 }
                ]
            }.AssertSnapshotMatches($"{name}_Doughnut");
        }
    }

    // a theme of its own for each chart: the tests run in parallel, the global theme stays the default
    private static Theme Build(string feeling, LvcThemeKind variant)
    {
        var settings = new LiveChartsSettings();

        _ = feeling switch
        {
            "Clean" => settings.AddCleanTheme(requestedTheme: variant),
            "Precise" => settings.AddPreciseTheme(requestedTheme: variant),
            "Futuristic" => settings.AddFuturisticTheme(requestedTheme: variant),
            "Editorial" => settings.AddEditorialTheme(requestedTheme: variant),
            "Playful" => settings.AddPlayfulTheme(requestedTheme: variant),
            "Terminal" => settings.AddTerminalTheme(requestedTheme: variant),
            "Vintage" => settings.AddVintageTheme(requestedTheme: variant),
            "Industrial" => settings.AddIndustrialTheme(requestedTheme: variant),
            _ => throw new ArgumentException(feeling)
        };

        return settings.GetTheme();
    }
}
