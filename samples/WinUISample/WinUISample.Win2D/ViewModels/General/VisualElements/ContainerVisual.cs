using LiveChartsCore;
using LiveChartsCore.Drawing;
using LiveChartsCore.Win2D.Drawing.Geometries;
using LiveChartsCore.Win2D.Drawing.Layouts;
using LiveChartsCore.Win2D.Painting;
using LiveChartsCore.VisualElements;
using Microsoft.UI;

namespace ViewModelsSamples.General.VisualElements;

public class ContainerVisual : Visual
{
    private readonly Container _container;

    public ContainerVisual()
    {
        _container = new Container
        {
            Content = new LabelGeometry
            {
                Text = "Hello",
                TextSize = 20,
                Padding = new(10),
                Paint = new SolidColorPaint(Colors.Black.AsLvcColor()),
                VerticalAlign = Align.Start,
                HorizontalAlign = Align.Start
            }
        };

        _container.Geometry.Stroke = new SolidColorPaint(Colors.Black.AsLvcColor(), 3);
        _container.Geometry.Fill = new SolidColorPaint(Colors.LightGray.AsLvcColor());
    }

    protected override Container DrawnElement => _container;

    protected override void Measure(Chart chart)
    {
        DrawnElement.X = 500;
        DrawnElement.Y = 100;
    }
}
