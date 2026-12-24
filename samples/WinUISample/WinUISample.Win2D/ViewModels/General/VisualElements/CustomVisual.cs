using LiveChartsCore;
using LiveChartsCore.Win2D.Painting;
using LiveChartsCore.VisualElements;
using Microsoft.UI;

namespace ViewModelsSamples.General.VisualElements;

public class CustomVisual : Visual
{
    protected override CustomSkiaShape DrawnElement { get; } =
        new CustomSkiaShape { Stroke = new SolidColorPaint(Colors.Red.AsLvcColor()) };

    protected override void Measure(Chart chart)
    {
        DrawnElement.X = 250;
        DrawnElement.Y = 100;
        DrawnElement.Width = 40;
        DrawnElement.Height = 40;
    }
}
