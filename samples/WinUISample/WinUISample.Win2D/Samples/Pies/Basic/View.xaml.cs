using LiveChartsCore.Win2D.WinUI;
using Microsoft.UI.Xaml.Controls;

namespace WinUISample.Pies.Basic;

public sealed partial class View : UserControl
{
    public View()
    {
        InitializeComponent();
    }

#if UI_TESTING
    public PieChart Chart => (PieChart)Content!;
#endif
}
