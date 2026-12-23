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

using System.Collections.Generic;
using System.Linq;
using LiveChartsCore.Defaults;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Extensions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CoreTests.SeriesTests;

[TestClass]
public class GaugeBuilderTests
{
    [TestMethod]
    public void EachItemGetsItsOwnSeriesInOrderAndTheBackgroundIsTheLast()
    {
        var built = new List<PieSeries<ObservableValue>>();

        var series = GaugeGenerator.BuildSolidGauge(
            new GaugeItem(30, built.Add), new GaugeItem(50, built.Add), new GaugeItem(70, built.Add));

        Assert.AreEqual(4, series.Length);
        CollectionAssert.AreEqual(built, series.Take(3).ToArray());
        CollectionAssert.AreEqual(
            new double?[] { 30, 50, 70 },
            series.Take(3).Select(s => s.Values!.First(v => v?.Value is not null)!.Value).ToArray());
        Assert.IsTrue(series[3].IsFillSeries);
    }

    [TestMethod]
    public void AsPieSeriesKeepsTheOrderOfTheSource()
    {
        var series = new[] { 3, 1, 2 }.AsPieSeries((value, s) => s.Name = $"{value}");

        CollectionAssert.AreEqual(new[] { "3", "1", "2" }, series.Select(s => s.Name).ToArray());
    }
}
