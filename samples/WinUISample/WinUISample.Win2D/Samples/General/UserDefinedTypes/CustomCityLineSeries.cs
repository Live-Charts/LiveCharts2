using LiveChartsCore.Win2D;
using LiveChartsCore.Win2D.WinUI;
using ViewModelsSamples.General.UserDefinedTypes;

namespace WinUISample.General.UserDefinedTypes;

// WinUI xaml parser does not support generic types
// we instead create a non-generic class that inherits from the generic one.
public class CustomCityLineSeries : XamlLineSeries<City> { }
