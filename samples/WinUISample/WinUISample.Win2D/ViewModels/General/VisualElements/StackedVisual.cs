using LiveChartsCore;
using LiveChartsCore.Drawing;
using LiveChartsCore.Win2D.Drawing.Geometries;
using LiveChartsCore.Win2D.Drawing.Layouts;
using LiveChartsCore.Win2D.Painting;
using LiveChartsCore.VisualElements;
using Microsoft.UI;

namespace ViewModelsSamples.General.VisualElements;

public class StackedVisual : Visual
{
    protected override StackLayout DrawnElement { get; } =
        new StackLayout
        {
            // X and Y coordinates are relative to the parent
            Orientation = ContainerOrientation.Vertical,
            Children = [
                new CircleGeometry
                {
                    Width = 40,
                    Height = 40,
                    Fill = new SolidColorPaint(Colors.CadetBlue.AsLvcColor())
                },
                new RectangleGeometry
                {
                    Width = 40,
                    Height = 40,
                    Fill = new SolidColorPaint(Colors.DeepSkyBlue.AsLvcColor())
                },
                new DiamondGeometry
                {
                    Width = 40,
                    Height = 40,
                    Fill = new SolidColorPaint(Colors.LightSteelBlue.AsLvcColor())
                }
            ]
        };

    protected override void Measure(Chart chart)
    {
        DrawnElement.X = 350;
        DrawnElement.Y = 100;
    }
}

