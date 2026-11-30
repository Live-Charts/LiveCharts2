using LiveChartsCore.Win2D;
using LiveChartsCore.Win2D.Drawing.Geometries;
using LiveChartsCore.Win2D.WinUI;
using ViewModelsSamples.Lines.Custom;

namespace WinUISample.Lines.Custom;

// WinUI xaml parser does not support generic types
// we instead create non-generic classes that inherit from the generic one.
public class CustomStarLineSeries : XamlLineSeries<double, StarGeometry> { }
public class CustomVariableSVGPathLineSeries : XamlLineSeries<double, VariableSVGPathGeometry> { }
public class CustomMyGeometryLineSeries : XamlLineSeries<double, MyGeometry> { }
