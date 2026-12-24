using LiveChartsCore;
using LiveChartsCore.Kernel;
using LiveChartsCore.Win2D;

namespace ViewModelsSamples;

// the Win2D version of samples/ViewModelsSamples/LiveChartsAppSettings.cs.
public static partial class CustomLiveChartsExtensions
{
    public static LiveChartsSettings AddLiveChartsAppSettings(this LiveChartsSettings settings) =>
        settings
            .AddWin2D()
            .AddDefaultMappers()
            .AddWin2DDefaultTheme()
            .HasMap<City>((city, index) => new(index, city.Population));
}
