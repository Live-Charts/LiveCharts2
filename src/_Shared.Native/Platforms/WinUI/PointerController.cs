// The MIT License(MIT)
//
// Copyright(c) 2021 Alberto Rodriguez Orozco & LiveCharts Contributors
//
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
//
// The above copyright notice and this permission notice shall be included in all
// copies or substantial portions of the Software.
//
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
// SOFTWARE.

#if WINDOWS

// reachable on winui, maui winui, uno winui

using System;
using System.Collections.Generic;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;

namespace LiveChartsCore.Native;

internal partial class PointerController : INativePointerController
{
    // ids of the touch contacts that are down: two or more is a pinch. Counting contacts,
    // not ManipulationStarted, matters because a mouse drag starts a manipulation too, so on
    // a touch-capable machine every mouse drag lost its moves (#2389).
    private readonly HashSet<uint> _touchContacts = [];
    private bool _isPointerDown;
    // Remember the original press's button so the synthetic release we raise on
    // PointerCaptureLost reports the same button (right-click drags interrupted by
    // an ancestor capture-steal must not be reported as a primary-button release).
    private bool _wasSecondaryPress;
    private LiveChartsCore.Drawing.LvcPoint _lastPointerPosition;
    private DateTime _pressedTime;

    public void InitializeController(object view)
    {
        var winUIView = (UIElement)view;

        winUIView.PointerPressed += OnWindowsPointerPressed;
        winUIView.PointerMoved += OnWindowsPointerMoved;
        winUIView.PointerReleased += OnWindowsPointerReleased;
        winUIView.PointerCaptureLost += OnWindowsPointerCaptureLost;
        winUIView.PointerCanceled += OnWindowsPointerCanceled;
        winUIView.PointerWheelChanged += OnWindowsPointerWheelChanged;
        winUIView.PointerExited += OnWindowsPointerExited;

        winUIView.PointerEntered += OnPointerEntered;
        SetManipulationMode(winUIView);
        winUIView.ManipulationDelta += OnPinching;
    }

    public void DisposeController(object view)
    {
        var winUIView = (UIElement)view;

        winUIView.PointerPressed -= OnWindowsPointerPressed;
        winUIView.PointerMoved -= OnWindowsPointerMoved;
        winUIView.PointerReleased -= OnWindowsPointerReleased;
        winUIView.PointerCaptureLost -= OnWindowsPointerCaptureLost;
        winUIView.PointerCanceled -= OnWindowsPointerCanceled;
        winUIView.PointerWheelChanged -= OnWindowsPointerWheelChanged;
        winUIView.PointerExited -= OnWindowsPointerExited;

        winUIView.PointerEntered -= OnPointerEntered;
        winUIView.ManipulationDelta -= OnPinching;
    }

    // the zoom could change since the last touch, a touch enters before it is pressed.
    private void OnPointerEntered(object sender, PointerRoutedEventArgs e) =>
        SetManipulationMode((UIElement)sender);

    // Scale is the pinch, and then the container does not scroll. When the chart does not zoom or pan, a finger that
    // goes up or down is for the container (System), and sideways it is for the chart, it moves the tooltip.
    private void SetManipulationMode(UIElement element)
    {
        var mode = UsesTouch?.Invoke() == false
            ? ManipulationModes.System | ManipulationModes.TranslateX
            : ManipulationModes.Scale;

        if (element.ManipulationMode != mode) element.ManipulationMode = mode;
    }

    private void OnWindowsPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        var element = (UIElement)sender;

        var p = e.GetCurrentPoint(element);
        if (p is null) return;

        if (e.Pointer.PointerDeviceType == PointerDeviceType.Touch)
            _ = _touchContacts.Add(e.Pointer.PointerId);

#if WINDOWS || DESKTOP
        _ = element.CapturePointer(e.Pointer);
#endif

        _isPointerDown = true;
        _wasSecondaryPress = p.Properties.IsRightButtonPressed;
        _lastPointerPosition = new(p.Position.X, p.Position.Y);

        Pressed?.Invoke(
            sender,
            new(_lastPointerPosition, _wasSecondaryPress, e));

        _pressedTime = DateTime.Now;
    }

    private void OnWindowsPointerMoved(object sender, PointerRoutedEventArgs e)
    {
        // ignore moves while two or more fingers are down (a pinch, handled by OnPinching), and
        // the first 100ms after a press, in case it becomes a pinch.
        if (_touchContacts.Count > 1 || ((DateTime.Now - _pressedTime).TotalMilliseconds < 100)) return;

        var p = e.GetCurrentPoint(sender as UIElement);
        if (p is null) return;

        _lastPointerPosition = new(p.Position.X, p.Position.Y);

        Moved?.Invoke(
            sender,
            new(_lastPointerPosition, e));
    }

    private void OnWindowsPointerReleased(object sender, PointerRoutedEventArgs e)
    {
        _ = _touchContacts.Remove(e.Pointer.PointerId);

        var element = (UIElement)sender;

        var p = e.GetCurrentPoint(element);
        if (p is null || element.PointerCaptures is null || element.PointerCaptures.Count == 0) return;

#if WINDOWS || DESKTOP
        element.ReleasePointerCapture(element.PointerCaptures[0]);
#endif

        _isPointerDown = false;
        _lastPointerPosition = new(p.Position.X, p.Position.Y);

        Released?.Invoke(
            sender,
            new(_lastPointerPosition, p.Properties.IsRightButtonPressed, e));
    }

    // When an ancestor (e.g. a button wrapping the chart, see #1576) calls
    // CapturePointer mid-gesture, capture is transferred away from the chart and
    // PointerReleased is then routed to the ancestor; the chart never sees it and
    // pan/drag state stays armed. Treat capture loss as a synthetic release.
    private void OnWindowsPointerCaptureLost(object sender, PointerRoutedEventArgs e)
    {
        // e is null when this handler is invoked directly, as the capture-lost UI tests do
        // (WinUI pointer event args can't be constructed).
        if (e?.Pointer is { } pointer) _ = _touchContacts.Remove(pointer.PointerId);

        if (!_isPointerDown) return;
        _isPointerDown = false;

        // Mark this Released as synthetic so the shared OnReleased handler skips
        // PointerReleasedCommand: the user is still holding the button; we are
        // raising this only so the core chart can release its pan/drag state.
        Released?.Invoke(
            sender,
            new(_lastPointerPosition, _wasSecondaryPress, isSyntheticRelease: true, e));
    }

    private void OnWindowsPointerCanceled(object sender, PointerRoutedEventArgs e) =>
        _touchContacts.Remove(e.Pointer.PointerId);

    private void OnWindowsPointerWheelChanged(object sender, PointerRoutedEventArgs e)
    {
        var p = e.GetCurrentPoint(sender as UIElement);
        var args = new Events.ScrollEventArgs(new(p.Position.X, p.Position.Y), p.Properties.MouseWheelDelta, e);

        Scrolled?.Invoke(sender, args);
        if (args.Handled) e.Handled = true;
    }

    private void OnWindowsPointerExited(object sender, PointerRoutedEventArgs e) =>
        Exited?.Invoke(sender, new(e));

    private void OnPinching(object sender, ManipulationDeltaRoutedEventArgs e)
    {
        var element = (UIElement)sender;

        Pinched?.Invoke(sender, new(e.Delta.Scale, new(e.Position.X, e.Position.Y), e));
    }

}

#endif
