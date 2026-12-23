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

using System.Collections;
using System.Collections.Generic;
using System.Linq;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.SKCharts;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CoreTests.SeriesTests;

// The series used in XAML are of object, and a binding sets their values through ISeries.Values: a double[] is not
// an IReadOnlyCollection<object>, so the engine can not read the typed Values property of a series.
[TestClass]
public class UntypedValuesTests
{
    [TestMethod]
    public void APolarLineDrawsAnArrayOfDoubles() => AssertDraws(new double[] { 3, 2, 1 });

    [TestMethod]
    public void APolarLineDrawsAnEnumerableWithoutCount() => AssertDraws(new HashSet<double> { 3, 2, 1 });

    private static void AssertDraws(IEnumerable values)
    {
        var series = new PolarLineSeries<object>();
        ((ISeries)series).Values = values;

        var chart = new SKPolarChart { Width = 300, Height = 300, Series = [series], ExplicitDisposing = true };
        using (chart.GetImage()) { }

        var points = ((ISeries)series).Fetch(chart.CoreChart).ToArray();
        Assert.AreEqual(3, points.Length);
        Assert.IsTrue(points.All(p => p.Context.Visual is not null), "every point is drawn");
    }
}
