using LiveChartsCore.Win2D;
using LiveChartsCore.Win2D.Drawing.Geometries;
using LiveChartsCore.Win2D.WinUI;
using ViewModelsSamples.StepLines.Custom;

namespace WinUISample.StepLines.Custom;

// WinUI xaml parser does not support generic types
// we instead create non-generic classes that inherit from the generic one.
public class StarStepLineSeries : XamlStepLineSeries<double, StarGeometry> { }
public class SvgStepLineSeries : XamlStepLineSeries<double, VariableSVGPathGeometry> { }
public class MyGeometryStepLineSeries : XamlStepLineSeries<double, MyGeometry> { }
