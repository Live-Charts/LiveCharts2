#if WPF_UI_TESTING || WINFORMS_UI_TESTING
using Factos;
using LiveChartsCore.Geo;
using LiveChartsCore.Measure;
using SharedUITests.Helpers;
using Xunit;
#if WPF_UI_TESTING
using System.Windows;
using System.Windows.Input;
using LiveChartsCore.SkiaSharpView.WPF;
#else
using System.Reflection;
using System.Windows.Forms;
using LiveChartsCore.SkiaSharpView.WinForms;
#endif

namespace SharedUITests.Events;

// the wheel is for the chart when the zoom is on, and for the container (for example a ScrollViewer)
// when it is off. PointerInputTests has the same test for WinUI and MAUI on Windows.
public class WheelTests
{
    public AppController App => AppController.Current;

    [AppTestMethod]
    public async Task Chart_should_take_the_wheel_only_when_the_zoom_is_on()
    {
        var sut = new CartesianChart();
        await App.NavigateToView(sut);
        await sut.WaitUntilChartRenders();

        Assert.False(IsHandled(sut, () => sut.ZoomMode = ZoomAndPanMode.None));
        Assert.False(IsHandled(sut, () => sut.ZoomMode = ZoomAndPanMode.PanX | ZoomAndPanMode.PanY));
        Assert.True(IsHandled(sut, () => sut.ZoomMode = ZoomAndPanMode.ZoomX));
        Assert.True(IsHandled(sut, () => sut.ZoomMode = ZoomAndPanMode.Both));
    }

    [AppTestMethod]
    public async Task Map_should_take_the_wheel_only_when_the_zoom_is_on()
    {
        var sut = new GeoMap();
        await App.NavigateToView(sut);
        await sut.WaitUntilChartRenders();

        Assert.False(IsHandled(sut, () => sut.InteractionMode = MapInteractionMode.None));
        Assert.False(IsHandled(sut, () => sut.InteractionMode = MapInteractionMode.Pan));
        Assert.True(IsHandled(sut, () => sut.InteractionMode = MapInteractionMode.Zoom));
        Assert.True(IsHandled(sut, () => sut.InteractionMode = MapInteractionMode.Both));
    }

#if WPF_UI_TESTING
    private static bool IsHandled(UIElement chart, Action setMode) =>
        chart.Dispatcher.Invoke(() =>
        {
            setMode();
            var e = new MouseWheelEventArgs(Mouse.PrimaryDevice, 0, 120) { RoutedEvent = UIElement.MouseWheelEvent };
            chart.RaiseEvent(e);
            return e.Handled;
        });
#else
    private static bool IsHandled(LiveChartsGeneratedCode.SourceGenDrawnView chart, Action setMode)
    {
        var isHandled = false;
        chart.Invoke(new Action(() =>
        {
            setMode();
            // the same args that WinForms creates for a real wheel.
            var e = new HandledMouseEventArgs(MouseButtons.None, 0, 10, 10, 120);
            _ = typeof(Control).GetMethod("OnMouseWheel", BindingFlags.Instance | BindingFlags.NonPublic)!
                .Invoke(chart.GetDrawnControl(), [e]);
            isHandled = e.Handled;
        }));
        return isHandled;
    }
#endif
}
#endif
