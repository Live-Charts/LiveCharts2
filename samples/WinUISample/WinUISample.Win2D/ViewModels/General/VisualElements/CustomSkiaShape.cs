using LiveChartsCore.Drawing;
using LiveChartsCore.Win2D.Drawing;

namespace ViewModelsSamples.General.VisualElements;

// the same name as the shared SkiaSharp sample, this file replaces it in the Win2D app.
public class CustomSkiaShape : BoundedDrawnGeometry, IDrawnElement<Win2DDrawingContext>
{
    public void Draw(Win2DDrawingContext context)
    {
        var x = X + Width / 2f;
        var y = Y + Height / 2f;
        var r = (float)Width / 2f;

        context.DrawEllipse(x, y, r, r);
        context.DrawEllipse(x, y, r * 0.75f, r * 0.75f);
        context.DrawEllipse(x, y, r * 0.5f, r * 0.5f);
    }
}
