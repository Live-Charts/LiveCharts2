using LiveChartsCore.Drawing;
using LiveChartsCore.Win2D.Drawing;

namespace ViewModelsSamples.StepLines.Custom;

public class MyGeometry : BoundedDrawnGeometry, IDrawnElement<Win2DDrawingContext>
{
    public void Draw(Win2DDrawingContext context)
    {
        context.DrawRectangle(X, Y, Width, Height);
        context.DrawLine(X, Y, X + Width, Y + Height);
        context.DrawLine(X + Width, Y, X, Y + Height);
    }
}
