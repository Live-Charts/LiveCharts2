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

#if AVALONIA_UI_TESTING
using System.Reflection;
using Avalonia.Input;
using Avalonia.Interactivity;
using Factos;
using LiveChartsCore.Geo;
using LiveChartsCore.Measure;
using LiveChartsCore.SkiaSharpView.Avalonia;
using SharedUITests.Helpers;
using Xunit;

namespace SharedUITests.Events;

public class TouchTests
{
    public AppController App => AppController.Current;

    // the ScrollViewer took the finger from the chart, then the page scrolled and the chart did not pan.
    [AppTestMethod]
    public async Task Chart_should_keep_the_finger_only_when_the_zoom_or_the_pan_are_on()
    {
        var sut = new CartesianChart();
        await App.NavigateToView(sut);
        await sut.WaitUntilChartRenders();

        Assert.False(KeepsTheFinger(sut, () => sut.ZoomMode = ZoomAndPanMode.None));
        Assert.True(KeepsTheFinger(sut, () => sut.ZoomMode = ZoomAndPanMode.PanX));
        Assert.True(KeepsTheFinger(sut, () => sut.ZoomMode = ZoomAndPanMode.ZoomX));
    }

    [AppTestMethod]
    public async Task Map_should_keep_the_finger_only_when_the_zoom_or_the_pan_are_on()
    {
        var sut = new GeoMap();
        await App.NavigateToView(sut);
        await sut.WaitUntilChartRenders();

        Assert.False(KeepsTheFinger(sut, () => sut.InteractionMode = MapInteractionMode.None));
        Assert.True(KeepsTheFinger(sut, () => sut.InteractionMode = MapInteractionMode.Pan));
        Assert.True(KeepsTheFinger(sut, () => sut.InteractionMode = MapInteractionMode.Zoom));
    }

    private static bool KeepsTheFinger(Interactive chart, Action setMode)
    {
        setMode();
        var e = new PointerPressedEventArgs(
            chart, new Avalonia.Input.Pointer(1, PointerType.Touch, true), chart, new(10, 10), 0,
            new(RawInputModifiers.LeftMouseButton, PointerUpdateKind.LeftButtonPressed), KeyModifiers.None);
        chart.RaiseEvent(e);

        // PreventGestureRecognition() sets it, and Avalonia has no public way to read it.
        return (bool)typeof(PointerEventArgs)
            .GetProperty("IsGestureRecognitionSkipped", BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(e)!;
    }
}
#endif
