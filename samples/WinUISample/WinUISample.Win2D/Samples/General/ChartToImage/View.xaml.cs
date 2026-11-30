using LiveChartsCore.Win2D.InMemory;
using Microsoft.UI.Xaml.Controls;

namespace WinUISample.General.ChartToImage;

public sealed partial class View : UserControl
{
    public View()
    {
        InitializeComponent();

        // in this case when the view is loaded // mark
        // we render our chart controls as images // mark
        Loaded += View_Loaded;
    }

    private void View_Loaded(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
    {
        CreateImageFromCartesianControl();
        CreateImageFromPieControl();
    }

    private void CreateImageFromCartesianControl()
    {
        // you can take any chart in the UI, and build an image from it // mark
        var chartControl = cartesianChart;
        var image = new Win2DCartesianChart(chartControl);
        image.SaveImage("CartesianImageFromControl.png");
    }

    private void CreateImageFromPieControl()
    {
        var chartControl = pieChart;
        var image = new Win2DPieChart(chartControl);
        image.SaveImage("PieImageFromControl.png");
    }
}
