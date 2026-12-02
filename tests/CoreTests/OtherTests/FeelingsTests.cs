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
using System.Linq;
using LiveChartsCore;
using LiveChartsCore.Defaults;
using LiveChartsCore.Drawing;
using LiveChartsCore.Kernel;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Drawing.Geometries;
using LiveChartsCore.SkiaSharpView.Painting;
using LiveChartsCore.SkiaSharpView.SKCharts;
using LiveChartsCore.Themes;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SkiaSharp;

namespace CoreTests.OtherTests;

// The feelings: each one has to reach every chart type, a chart the feeling forgets keeps the default look and
// breaks it; and colors set by the user replace the palette only.
[TestClass]
public class FeelingsTests
{
    private static readonly string[] s_feelings =
        ["clean", "precise", "futuristic", "editorial", "playful", "terminal", "vintage", "industrial"];

    [TestMethod]
    public void EveryChartFollowsTheFeeling()
    {
        foreach (var feeling in s_feelings)
            foreach (var dark in new[] { false, true })
            {
                var name = $"{feeling} {(dark ? "dark" : "light")}";
                var theme = Build(feeling, dark);

                // the series take the feeling's palette
                var line = new LineSeries<double> { Values = [1, 3, 2] };
                Draw(new SKCartesianChart { Width = 300, Height = 200, Series = [line], ChartTheme = theme });

                // the theme sets its colors once a chart initializes it
                var surface = theme.VirtualBackroundColor;
                Assert.AreEqual(theme.Colors[0], ((SolidColorPaint)line.Stroke!).Color.AsLvcColor(), $"{name}: line color");

                // polar labels on the surface of the feeling, not on black or white
                var angle = new PolarAxis();
                var radius = new PolarAxis();
                Draw(new SKPolarChart
                {
                    Width = 300,
                    Height = 300,
                    Series = [new PolarLineSeries<double> { Values = [3, 2, 4, 1], IsClosed = true }],
                    AngleAxes = [angle],
                    RadiusAxes = [radius],
                    ChartTheme = theme
                });
                Assert.AreEqual(surface, angle.LabelsBackground, $"{name}: angle labels background");
                Assert.AreEqual(surface, radius.LabelsBackground, $"{name}: radius labels background");

                // heat cells, boxes and map lands are not left with the library's colors
                var heat = new HeatSeries<WeightedPoint> { Values = [new(0, 0, 1), new(1, 0, 2), new(0, 1, 3)] };
                var box = new BoxSeries<BoxValue> { Values = [new(9, 7, 5, 3, 6)] };
                Draw(new SKCartesianChart { Width = 300, Height = 200, Series = [heat, box], ChartTheme = theme });
                Assert.AreNotEqual(LvcColor.FromArgb(255, 87, 103, 222), heat.HeatMap[0], $"{name}: heat colors");
                var whiskers = ((SolidColorPaint)box.Stroke!).Color;
                Assert.IsTrue(whiskers != new SKColor(30, 30, 30) && whiskers != new SKColor(220, 220, 220), $"{name}: box whiskers");

                var lands = new HeatLandSeries { Lands = [new HeatLand { Name = "mex", Value = 3 }, new HeatLand { Name = "usa", Value = 5 }] };
                var map = new SKGeoMap { Width = 400, Height = 300, Series = [lands], ChartTheme = theme };
                Draw(map);
                var land = ((SolidColorPaint)map.Fill!).Color;
                Assert.IsTrue(land != new SKColor(240, 240, 240) && land != new SKColor(55, 55, 55), $"{name}: map land");
                Assert.AreNotEqual(LvcColor.FromArgb(255, 179, 229, 252), lands.HeatMap[0], $"{name}: map heat colors");
            }
    }

    [TestMethod]
    public void TheUsersColorsReplaceOnlyThePalette()
    {
        var mine = new SKColor(200, 30, 120);

        foreach (var feeling in s_feelings)
        {
            var theirs = new LineSeries<double> { Values = [1, 3, 2] };
            var ours = new LineSeries<double> { Values = [1, 3, 2] };

            Draw(new SKCartesianChart { Width = 300, Height = 200, Series = [theirs], ChartTheme = Build(feeling, false) });
            Draw(new SKCartesianChart
            {
                Width = 300,
                Height = 200,
                Series = [ours],
                ChartTheme = Build(feeling, false, t => t.OnInitialized(() => t.Colors = [mine.AsLvcColor()]))
            });

            var theirStroke = (SolidColorPaint)theirs.Stroke!;
            var ourStroke = (SolidColorPaint)ours.Stroke!;

            Assert.AreEqual(mine, ourStroke.Color, $"{feeling}: the user's color");
            Assert.AreEqual(theirStroke.StrokeThickness, ourStroke.StrokeThickness, $"{feeling}: the line width stays");
            Assert.AreEqual(theirs.GeometrySize, ours.GeometrySize, $"{feeling}: the markers stay");
            Assert.AreEqual(theirs.Fill is null, ours.Fill is null, $"{feeling}: the fill stays");
        }
    }

    private static Theme Build(string feeling, bool dark, Action<Theme>? mine = null)
    {
        var kind = dark ? LvcThemeKind.Dark : LvcThemeKind.Light;
        var settings = new LiveChartsSettings();

        _ = feeling switch
        {
            "clean" => settings.AddCleanTheme(mine, kind),
            "precise" => settings.AddPreciseTheme(mine, kind),
            "futuristic" => settings.AddFuturisticTheme(mine, kind),
            "editorial" => settings.AddEditorialTheme(mine, kind),
            "playful" => settings.AddPlayfulTheme(mine, kind),
            "terminal" => settings.AddTerminalTheme(mine, kind),
            "vintage" => settings.AddVintageTheme(mine, kind),
            "industrial" => settings.AddIndustrialTheme(mine, kind),
            _ => throw new ArgumentException(feeling)
        };

        return settings.GetTheme();
    }

    private static void Draw(InMemorySkiaSharpChart chart)
    {
        using var image = chart.GetImage();
    }
}
