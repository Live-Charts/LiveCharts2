#if WINUI_UI_TESTING || UNO_UI_TESTING
using Factos;
using LiveChartsCore.Measure;
using LiveChartsCore.SkiaSharpView.WinUI;
using Microsoft.UI.Xaml.Input;
using SharedUITests.Helpers;
using Xunit;

namespace SharedUITests.Events;

public class TouchTests
{
    public AppController App => AppController.Current;

    // a ScrollViewer scrolls with a finger that starts on a child only when the ManipulationMode of the child
    // has System. The chart had only Scale, then the page did not scroll when the finger started on a chart.
    [AppTestMethod]
    public async Task The_container_should_scroll_with_a_finger_only_when_the_zoom_and_the_pan_are_off()
    {
        Assert.True(await LetsTheContainerScroll(ZoomAndPanMode.None));
        Assert.False(await LetsTheContainerScroll(ZoomAndPanMode.PanX));
        Assert.False(await LetsTheContainerScroll(ZoomAndPanMode.ZoomX));
    }

    private async Task<bool> LetsTheContainerScroll(ZoomAndPanMode mode)
    {
        var sut = new CartesianChart { ZoomMode = mode };
        await App.NavigateToView(sut);
        await sut.WaitUntilChartRenders();
        return sut.ManipulationMode.HasFlag(ManipulationModes.System);
    }
}
#endif
