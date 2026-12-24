using LiveChartsCore.Drawing;
using LiveChartsCore.Win2D.Drawing;

namespace ViewModelsSamples.Scatter.Custom;

public class MyGeometry : BoundedDrawnGeometry, IDrawnElement<Win2DDrawingContext>
{
    public void Draw(Win2DDrawingContext context)
    {
        var y = Y;

        while (y < Y + Height)
        {
            context.DrawLine(X, y, X + Width, y);
            y += 10;
        }
    }
}
