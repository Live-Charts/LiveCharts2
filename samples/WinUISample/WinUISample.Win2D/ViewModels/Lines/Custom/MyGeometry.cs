using LiveChartsCore.Drawing;
using LiveChartsCore.Win2D.Drawing;

namespace ViewModelsSamples.Lines.Custom;

public class MyGeometry : BoundedDrawnGeometry, IDrawnElement<Win2DDrawingContext>
{
    public void Draw(Win2DDrawingContext context)
    {
        // the context draws with the active paint (fill or stroke)
        context.DrawRectangle(X, Y, Width, Height);
        context.DrawLine(X, Y, X + Width, Y + Height);
        context.DrawLine(X + Width, Y, X, Y + Height);
    }
}
