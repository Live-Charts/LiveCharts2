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

using System.Runtime.InteropServices;
using LiveChartsCore.Exports;

namespace LiveChartsCore.Native;

/// <summary>
/// The functions of the library, see <see cref="Charts"/> and livecharts.h. They are only the door: a text is an address and a length, in
/// UTF-16, and a list is an address and a count. An error of C# can not leave the library, the app receives it in its "set_error".
/// </summary>
internal static unsafe class Exports
{
    /// <summary>The first call, in the thread that will use the library. An app that starts again does not have the charts of before.</summary>
    [UnmanagedCallersOnly(EntryPoint = "lvc_init")]
    public static void Init(HostCalls* host)
    {
        Host.Use(*host);
        AppThread.Start();
        Try(Charts.UnloadAll);
    }

    /// <summary>The functions of the app will not exist, the library does not call them again until the next <see cref="Init"/>.</summary>
    [UnmanagedCallersOnly(EntryPoint = "lvc_stop")]
    public static void Stop() => AppThread.Stop();

    /// <summary>Runs what the timers of LiveCharts need in the thread of the app, after <see cref="Host.Wake"/>.</summary>
    [UnmanagedCallersOnly(EntryPoint = "lvc_run_pending")]
    public static void RunPending() => Try(AppThread.RunPending);

    /// <summary>A function of the app returns a text.</summary>
    [UnmanagedCallersOnly(EntryPoint = "lvc_set_text")]
    public static void SetText(char* text, int length) => Host.SetText(Read(text, length));

    /// <inheritdoc cref="Charts.Load"/>
    [UnmanagedCallersOnly(EntryPoint = "lvc_load")]
    public static int Load(char* json, int length) => Charts.Load(Read(json, length) ?? string.Empty);

    /// <inheritdoc cref="Charts.Unload"/>
    [UnmanagedCallersOnly(EntryPoint = "lvc_unload")]
    public static void Unload(int chart) => Try(() => Charts.Unload(chart));

    /// <inheritdoc cref="Charts.GetObject"/>
    [UnmanagedCallersOnly(EntryPoint = "lvc_get_object")]
    public static int GetObject(int chart, char* id, int idLength) => Charts.GetObject(chart, Read(id, idLength));

    /// <inheritdoc cref="Charts.Apply"/>
    [UnmanagedCallersOnly(EntryPoint = "lvc_apply")]
    public static char* Apply(int chart, int target, char* operations, int operationsLength, int* length) =>
        Results.Write(Charts.Apply(chart, target, Read(operations, operationsLength) ?? string.Empty), length);

    /// <inheritdoc cref="Charts.Write"/>
    [UnmanagedCallersOnly(EntryPoint = "lvc_write")]
    public static void Write(int chart, int target, char* name, int nameLength, char* value, int valueLength) =>
        Charts.Write(chart, target, Read(name, nameLength) ?? string.Empty, Read(value, valueLength) ?? string.Empty);

    /// <inheritdoc cref="Charts.Read"/>
    [UnmanagedCallersOnly(EntryPoint = "lvc_read")]
    public static char* Read(int chart, int target, char* name, int nameLength, int index, int* length) =>
        Results.Write(Charts.Read(chart, target, Read(name, nameLength) ?? string.Empty, index), length);

    /// <inheritdoc cref="Charts.SetState"/>
    [UnmanagedCallersOnly(EntryPoint = "lvc_set_state")]
    public static void SetState(int chart, int point, int isLabel, char* name, int nameLength, int isOn) =>
        Charts.SetState(chart, point, isLabel != 0, Read(name, nameLength) ?? string.Empty, isOn != 0);

    /// <inheritdoc cref="Charts.SetTransition"/>
    [UnmanagedCallersOnly(EntryPoint = "lvc_set_transition")]
    public static void SetTransition(
        int chart, int target, char* properties, int propertiesLength, double duration, char* easing, int easingLength, int function,
        int repeatTimes) =>
        Charts.SetTransition(
            chart, target, Read(properties, propertiesLength) ?? string.Empty, duration, Read(easing, easingLength), function, repeatTimes);

    /// <inheritdoc cref="Charts.GetPointsAt"/>
    [UnmanagedCallersOnly(EntryPoint = "lvc_get_points_at")]
    public static int* GetPointsAt(
        int chart, float x, float y, char* strategy, int strategyLength, char* findPointFor, int findPointForLength, int* count) =>
        Results.Write<int>(
            Charts.GetPointsAt(
                chart, x, y, Read(strategy, strategyLength) ?? string.Empty, Read(findPointFor, findPointForLength) ?? string.Empty),
            count);

    /// <inheritdoc cref="Charts.ScalePixelsToData"/>
    [UnmanagedCallersOnly(EntryPoint = "lvc_scale_pixels_to_data")]
    public static char* ScalePixelsToData(int chart, double x, double y, int xAxisIndex, int yAxisIndex, int* length) =>
        Results.Write(Charts.ScalePixelsToData(chart, x, y, xAxisIndex, yAxisIndex), length);

    /// <inheritdoc cref="Charts.ScaleDataToPixels"/>
    [UnmanagedCallersOnly(EntryPoint = "lvc_scale_data_to_pixels")]
    public static int ScaleDataToPixels(int chart, double x, double y, int xAxisIndex, int yAxisIndex, double* pixels)
    {
        if (Charts.ScaleDataToPixels(chart, x, y, xAxisIndex, yAxisIndex) is not [var pixelX, var pixelY]) return 0;
        (pixels[0], pixels[1]) = (pixelX, pixelY);
        return 1;
    }

    /// <inheritdoc cref="Charts.SetSharedAxes"/>
    [UnmanagedCallersOnly(EntryPoint = "lvc_set_shared_axes")]
    public static void SetSharedAxes(int* axes, int count) => Charts.SetSharedAxes(new ReadOnlySpan<int>(axes, count).ToArray());

    /// <inheritdoc cref="Charts.RotateTo"/>
    [UnmanagedCallersOnly(EntryPoint = "lvc_rotate_to")]
    public static void RotateTo(int chart, double longitude, double latitude, int durationMs) =>
        Charts.RotateTo(chart, longitude, latitude, durationMs);

    /// <inheritdoc cref="Charts.GetFrame"/>
    [UnmanagedCallersOnly(EntryPoint = "lvc_get_frame")]
    public static float* GetFrame(int chart, int* count)
    {
        *count = 0;

        try
        {
            return Charts.GetFrame(chart) is { IsEmpty: false } frame ? Results.Write(frame, count) : null;
        }
        catch (Exception e)
        {
            Host.SetError(e.Message);
            return null;
        }
    }

    /// <inheritdoc cref="Charts.Resize"/>
    [UnmanagedCallersOnly(EntryPoint = "lvc_resize")]
    public static void Resize(int chart, float width, float height) => Try(() => Charts.Resize(chart, width, height));

    /// <inheritdoc cref="Charts.PointerMove"/>
    [UnmanagedCallersOnly(EntryPoint = "lvc_pointer_move")]
    public static void PointerMove(int chart, float x, float y) => Try(() => Charts.PointerMove(chart, x, y));

    /// <inheritdoc cref="Charts.PointerDown"/>
    [UnmanagedCallersOnly(EntryPoint = "lvc_pointer_down")]
    public static void PointerDown(int chart, float x, float y, int isSecondary) =>
        Try(() => Charts.PointerDown(chart, x, y, isSecondary != 0));

    /// <inheritdoc cref="Charts.PointerUp"/>
    [UnmanagedCallersOnly(EntryPoint = "lvc_pointer_up")]
    public static void PointerUp(int chart, float x, float y, int isSecondary) =>
        Try(() => Charts.PointerUp(chart, x, y, isSecondary != 0));

    /// <inheritdoc cref="Charts.PointerLeave"/>
    [UnmanagedCallersOnly(EntryPoint = "lvc_pointer_leave")]
    public static void PointerLeave(int chart) => Try(() => Charts.PointerLeave(chart));

    /// <inheritdoc cref="Charts.Wheel"/>
    [UnmanagedCallersOnly(EntryPoint = "lvc_wheel")]
    public static int Wheel(int chart, float x, float y, float delta)
    {
        var isUsed = false;
        Try(() => isUsed = Charts.Wheel(chart, x, y, delta));
        return isUsed ? 1 : 0;
    }

    /// <inheritdoc cref="Charts.UsesTouch"/>
    [UnmanagedCallersOnly(EntryPoint = "lvc_uses_touch")]
    public static int UsesTouch(int chart)
    {
        var usesTouch = false;
        Try(() => usesTouch = Charts.UsesTouch(chart));
        return usesTouch ? 1 : 0;
    }

    /// <inheritdoc cref="Charts.Pinch"/>
    [UnmanagedCallersOnly(EntryPoint = "lvc_pinch")]
    public static void Pinch(int chart, float x, float y, float scale) => Try(() => Charts.Pinch(chart, x, y, scale));

    private static string? Read(char* text, int length) => text is null ? null : new(text, 0, length);

    private static void Try(Action action)
    {
        try
        {
            action();
        }
        catch (Exception e)
        {
            Host.SetError(e.Message);
        }
    }
}
