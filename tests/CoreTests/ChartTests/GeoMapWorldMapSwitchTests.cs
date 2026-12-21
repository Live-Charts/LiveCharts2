using System;
using LiveChartsCore.Geo;
using LiveChartsCore.SkiaSharpView.SKCharts;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CoreTests.ChartTests;

// The feature switch LiveChartsCore.Geo.Maps.IsEmbeddedWorldMapSupported lets a trimmed or AOT app leave the
// embedded world map out. The switch is process-wide, so these tests never run next to others and put it back.
[TestClass]
[DoNotParallelize]
public class GeoMapWorldMapSwitchTests
{
    private const string Switch = "LiveChartsCore.Geo.Maps.IsEmbeddedWorldMapSupported";

    [TestMethod]
    public void WorldMapSwitchOff_GetWorldMap_Throws()
    {
        AppContext.SetSwitch(Switch, false);
        try
        {
            var exception = Assert.ThrowsExactly<NotSupportedException>(() => Maps.GetWorldMap());
            StringAssert.Contains(exception.Message, Switch);
        }
        finally
        {
            AppContext.SetSwitch(Switch, true);
        }
    }

    [TestMethod]
    public void WorldMapSwitchOff_MapChart_StartsEmpty()
    {
        AppContext.SetSwitch(Switch, false);
        try
        {
            var chart = new SKGeoMap { Width = 400, Height = 400 };
            chart.CoreChart.Measure();

            Assert.AreEqual(0, chart.ActiveMap.Layers.Count, "the chart should start with an empty map");
        }
        finally
        {
            AppContext.SetSwitch(Switch, true);
        }
    }

    [TestMethod]
    public void WorldMapSwitchOn_MapChart_StartsWithTheWorldMap()
    {
        AppContext.SetSwitch(Switch, true);

        var chart = new SKGeoMap { Width = 400, Height = 400 };
        chart.CoreChart.Measure();

        Assert.IsNotNull(chart.ActiveMap.FindLand("fra"));
        Assert.IsNotNull(Maps.GetWorldMap().FindLand("usa"));
    }
}
