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

using System.Linq;
using LiveChartsCore.Geo;
using LiveChartsCore.Motion;
using LiveChartsCore.SkiaSharpView.Painting;
using LiveChartsCore.SkiaSharpView.SKCharts;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SkiaSharp;

namespace CoreTests.CoreObjectsTests;

// The order things are drawn in is visible when they overlap; a tie must keep the order they were added in.
[TestClass]
public class DrawOrderTests
{
    [TestMethod]
    public void PaintsAreSortedByZIndexAndATieKeepsTheOrder()
    {
        var zone = new CanvasZone();
        double[] zIndexes = [3, 1, 2, 1, 3, -5, 1, 2];
        var paints = zIndexes.Select(z => new SolidColorPaint(SKColors.Red) { ZIndex = z }).ToArray();
        foreach (var paint in paints) zone.AddTask(paint);

        int[] expected = [5, 1, 3, 6, 2, 7, 0, 4];
        CollectionAssert.AreEqual(expected.Select(i => paints[i]).ToArray(), zone.EnumerateTasks());

        paints[0].ZIndex = -10;
        Assert.AreSame(paints[0], zone.EnumerateTasks()[0], "a new ZIndex sorts the paints again");
    }

    [TestMethod]
    public void TheRingsOfALandGoFromBigToSmallAndATieKeepsTheOrder()
    {
        // the size of each square ring, and where it starts
        (double Size, double X)[] rings = [(1, 0), (4, 10), (1, 20), (4, 30), (2, 40)];
        var polygons = rings.Select(r =>
            $"[[[{r.X},0],[{r.X + r.Size},0],[{r.X + r.Size},{r.Size}],[{r.X},{r.Size}],[{r.X},0]]]");
        var geoJson =
            $$"""
            { "type": "FeatureCollection", "features": [ { "type": "Feature", "properties": { "shortName": "a" },
              "geometry": { "type": "MultiPolygon", "coordinates": [{{string.Join(",", polygons)}}] } } ] }
            """;

        var map = new DrawnMap();
        var land = map.AddLayerFromGeoJson(geoJson).Lands["a"];

        CollectionAssert.AreEqual(
            new double[] { 10, 30, 40, 0, 20 },
            land.Data.Select(x => x.Coordinates[0].X).ToArray());
    }

    [TestMethod]
    public void MapLayersGoFromTheHighestProcessIndexAndATieKeepsTheOrder()
    {
        (string Name, int ProcessIndex, bool IsVisible)[] layers =
            [("a", 0, true), ("b", 2, true), ("c", 2, true), ("d", 5, false), ("e", 0, true), ("f", 7, true)];

        var map = new DrawnMap();
        foreach (var (name, processIndex, isVisible) in layers)
        {
            var layer = map.AddLayerFromGeoJson(
                $$"""
                { "type": "FeatureCollection", "features": [ { "type": "Feature", "properties": { "shortName": "x" },
                  "geometry": { "type": "Polygon", "coordinates": [[[0,0],[10,0],[10,10],[0,10],[0,0]]] } } ] }
                """, name);
            layer.ProcessIndex = processIndex;
            layer.IsVisible = isVisible;
        }

        // all the layers share this paint, so its geometries are in the order the layers were drawn
        var fill = new SolidColorPaint(SKColors.Red);
        var chart = new SKGeoMap { Width = 200, Height = 200, ActiveMap = map, Fill = fill, ExplicitDisposing = true };
        using (chart.GetImage()) { }

        var drawn = fill.GetGeometries(chart.CoreCanvas)
            .Select(g => map.Layers.Values.First(l => ReferenceEquals(l.Lands["x"].Data[0].Shape, g)).Name);

        Assert.AreEqual("f b c a e", string.Join(" ", drawn));
    }
}
