using LiveChartsCore;
using Microsoft.UI.Xaml;
using ViewModelsSamples;

namespace WinUISample;

public partial class App : Application
{
    private Window? _window;

    public App()
    {
        InitializeComponent();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        LiveCharts.Configure(c => c.AddLiveChartsAppSettings());

        _window = new MainWindow();
        _window.Title = "LiveCharts WinUI samples - Win2D";
        _window.Activate();

#if UI_TESTING
        Factos.WinUI.SetupExtensions.UseFactosApp(this);
#endif
    }
}
