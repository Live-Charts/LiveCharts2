using System.Linq;
using LiveChartsCore.Defaults;
using LiveChartsCore.Drawing;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Drawing.Geometries;
using LiveChartsCore.SkiaSharpView.Painting;
using LiveChartsCore.SkiaSharpView.SKCharts;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SkiaSharp;

namespace CoreTests.OtherTests;

[TestClass]
public class LabelEmptyTextTests
{
    // A common pattern: hide the data label of small values by returning "" from the formatter.
    [TestMethod]
    public void DataLabel_TextChangesToEmpty_DrawsAndMeasuresNothing()
    {
        var value = new ObservableValue(10);

        var series = new ColumnSeries<ObservableValue>
        {
            Values = [value],
            Fill = null,
            Stroke = null,
            DataLabelsPaint = new SolidColorPaint(SKColors.Red),
            DataLabelsSize = 40,
            DataLabelsFormatter = p => p.Coordinate.PrimaryValue < 5 ? "" : $"{p.Coordinate.PrimaryValue}"
        };

        var chart = new SKCartesianChart
        {
            Width = 400,
            Height = 400,
            Background = SKColors.White,
            Series = [series],
            XAxes = [new Axis { IsVisible = false }],
            YAxes = [new Axis { IsVisible = false, MinLimit = 0, MaxLimit = 12 }],
            ExplicitDisposing = true
        };

        Assert.IsTrue(CountRedPixels(chart) > 0, "the label of 10 is drawn");

        value.Value = 2;

        var label = (LabelGeometry)((LiveChartsCore.ISeries)series).Fetch(chart.CoreChart).Single().Context.Label!;
        var redPixels = CountRedPixels(chart);

        Assert.AreEqual("", label.Text);
        Assert.AreEqual(0, redPixels, "an empty label draws nothing, the old \"10\" is still drawn");
        Assert.AreEqual(0f, label.Measure().Width, "an empty label has no size");
    }

    private static int CountRedPixels(SKCartesianChart chart)
    {
        using var image = chart.GetImage();
        using var bitmap = SKBitmap.FromImage(image);

        var count = 0;
        for (var x = 0; x < bitmap.Width; x++)
            for (var y = 0; y < bitmap.Height; y++)
            {
                var c = bitmap.GetPixel(x, y);
                if (c.Red > 200 && c.Green < 100 && c.Blue < 100) count++;
            }

        return count;
    }
}
