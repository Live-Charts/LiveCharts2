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

using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Drawing.Geometries;
using LiveChartsCore.SkiaSharpView.SKCharts;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CoreTests.ChartTests;

// A map releases its paints and its map factory when it is unloaded, but its data can still change and queue a
// measure: it threw a NullReferenceException on every change.
[TestClass]
public class GeoMapUnloadTests
{
    [TestMethod]
    public void AnUnloadedMapIsNotMeasured()
    {
        var land = new HeatLand { Name = "mex", Value = 5 };
        var map = new SKGeoMap
        {
            Width = 300,
            Height = 300,
            Series = [new HeatLandSeries { Lands = [land] }],
            ExplicitDisposing = true
        };
        using (map.GetImage()) { }
        Assert.IsTrue(map.CoreCanvas.CountGeometries() > 0);

        map.CoreChart.Unload();
        land.Value = 10;
        map.CoreChart.Measure();

        // and it draws again when it is back
        map.CoreChart.Load();
        map.CoreChart.Measure();
        Assert.IsTrue(map.CoreCanvas.CountGeometries() > 0, "the map is drawn after it is loaded again");
    }
}
