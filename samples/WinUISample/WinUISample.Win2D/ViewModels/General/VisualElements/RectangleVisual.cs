using LiveChartsCore;
using LiveChartsCore.Win2D.Drawing.Geometries;
using LiveChartsCore.Win2D.Painting;
using LiveChartsCore.VisualElements;
using Microsoft.UI;

namespace ViewModelsSamples.General.VisualElements;

public class RectangleVisual : Visual
{
    protected override RectangleGeometry DrawnElement { get; } =
        new RectangleGeometry { Fill = new SolidColorPaint(Colors.Red.AsLvcColor()) };

    protected override void Measure(Chart chart)
    {
        DrawnElement.X = 100;
        DrawnElement.Y = 100;
        DrawnElement.Width = 40;
        DrawnElement.Height = 40;
    }
}
