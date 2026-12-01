using LiveChartsCore.Win2D.Drawing;
using LiveChartsCore.Win2D.Drawing.Geometries;

namespace ViewModelsSamples.Pies.AngularGauge;

public class CustomNeedle : NeedleGeometry
{
    public override void Draw(Win2DDrawingContext context) =>
        context.DrawRectangle(X - Width * 0.5f, Y, Width, Radius);
}
