using LiveChartsCore.Drawing;
using LiveChartsCore.Win2D;
using LiveChartsCore.Win2D.InMemory;
using LiveChartsCore.Win2D.Painting;
using Windows.UI.Text;

namespace SnapshotTests;

/// <summary>
/// Text API only the Win2D backend has, the other tests are compiled from tests/SnapshotTests.
/// </summary>
[TestClass]
public sealed class Win2DTextTests
{
    [TestMethod]
    public void CondensedText()
    {
        // Bahnschrift has condensed faces, DirectWrite does not synthesize a stretch:
        // the X axis name is narrower than the Y axis name in the same font.
        static SolidColorPaint Bahnschrift(FontStretch stretch) =>
            new(new LvcColor(0, 0, 0)) { FontFamily = "Bahnschrift", FontStretch = stretch };

        var chart = new Win2DCartesianChart
        {
            Series = [
                new ColumnSeries<double> { Values = [2, 3, 8] }
            ],
            XAxes = [
                new Axis
                {
                    Name = "Condensed text",
                    NameTextSize = 40,
                    NamePaint = Bahnschrift(FontStretch.Condensed)
                }
            ],
            YAxes = [
                new Axis
                {
                    Name = "Normal text",
                    NameTextSize = 40,
                    NamePaint = Bahnschrift(FontStretch.Normal)
                }
            ],
            Width = 600,
            Height = 600
        };

        chart.AssertSnapshotMatches($"{nameof(Win2DTextTests)}_{nameof(CondensedText)}");
    }
}
