using LiveChartsCore.Win2D;
using LiveChartsCore.Win2D.Drawing.Geometries;
using LiveChartsCore.Win2D.WinUI;

namespace WinUISample.Lines.Basic;

// WinUI xaml parser does not support generic types
// we instead create a non-generic class that inherits from the generic one.
public class CustomStarLineSeries : XamlLineSeries<int, StarGeometry> { }
