using LiveChartsCore;
using LiveChartsCore.Drawing;
using LiveChartsCore.Win2D.Drawing.Geometries;
using LiveChartsCore.Win2D.Painting;
using LiveChartsCore.VisualElements;
using Microsoft.UI;

namespace ViewModelsSamples.General.VisualElements;

public class SvgVisual : Visual
{
    protected override VariableSVGPathGeometry DrawnElement { get; } =
        new VariableSVGPathGeometry
        {
            Stroke = new SolidColorPaint(Colors.Blue.AsLvcColor()),
            SVGPath = SVGPoints.Star
        };

    protected override void Measure(Chart chart)
    {
        DrawnElement.X = 200;
        DrawnElement.Y = 100;
        DrawnElement.Width = 40;
        DrawnElement.Height = 40;
    }
}

