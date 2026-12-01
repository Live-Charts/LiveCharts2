using LiveChartsCore.Win2D.Drawing;
using LiveChartsCore.Win2D.Drawing.Geometries;
using LiveChartsCore.Win2D.Painting;
using Microsoft.Graphics.Canvas.Text;
using Microsoft.UI;
using Microsoft.UI.Text;

namespace WinUISample.Pies.Icons;

public class SvgLabel : LabelGeometry
{
    private static readonly CanvasTextFormat s_nameFormat = new()
    {
        FontSize = 16,
        FontWeight = FontWeights.Bold,
        WordWrapping = CanvasWordWrapping.NoWrap
    };

    private readonly VariableSVGPathGeometry _icon = new();

    public string Name { get; set; }
    public float Size { get; set; }

    public string SvgString
    {
        get => _icon.SVGPath;
        set => _icon.SVGPath = value;
    }

    public override void Draw(Win2DDrawingContext context)
    {
        var color = Colors.WhiteSmoke;

        // the icon fills the label box, drawn with the label brush in the icon color.
        _icon.X = X;
        _icon.Y = Y;
        _icon.Width = Size;
        _icon.Height = Size;
        context.DrawWithColor(color.AsLvcColor(), () => _icon.Draw(context));

        // the name, its baseline 10 pixels above the icon.
        var session = context.DrawingSession;
        using var layout = new CanvasTextLayout(session, Name, s_nameFormat, 0, 0);
        session.DrawTextLayout(layout, X, Y - 10 - layout.LineMetrics[0].Baseline, color);
    }
}
