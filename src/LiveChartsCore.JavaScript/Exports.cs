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

using System.Runtime.InteropServices.JavaScript;
using LiveChartsCore.Exports;

namespace LiveChartsCore.JavaScript;

/// <summary>
/// The functions of the .wasm, see <see cref="Charts"/>. They are only the door: .NET changes the types of JavaScript to the ones of C#.
/// </summary>
public static partial class Exports
{
    /// <inheritdoc cref="Charts.Load"/>
    [JSExport]
    public static int Load(string json) => Charts.Load(json);

    /// <inheritdoc cref="Charts.Unload"/>
    [JSExport]
    public static void Unload(int chart) => Charts.Unload(chart);

    /// <inheritdoc cref="Charts.GetObject"/>
    [JSExport]
    public static int GetObject(int chart, string? id) => Charts.GetObject(chart, id);

    /// <inheritdoc cref="Charts.Apply"/>
    [JSExport]
    public static string? Apply(int chart, int target, string operations) => Charts.Apply(chart, target, operations);

    /// <inheritdoc cref="Charts.Write"/>
    [JSExport]
    public static void Write(int chart, int target, string name, string value) => Charts.Write(chart, target, name, value);

    /// <inheritdoc cref="Charts.Read"/>
    [JSExport]
    public static string? Read(int chart, int target, string name, int index) => Charts.Read(chart, target, name, index);

    /// <inheritdoc cref="Charts.SetState"/>
    [JSExport]
    public static void SetState(int chart, int point, bool isLabel, string name, bool isOn) =>
        Charts.SetState(chart, point, isLabel, name, isOn);

    /// <inheritdoc cref="Charts.SetTransition"/>
    [JSExport]
    public static void SetTransition(int chart, int target, string properties, double duration, string? easing, int function, int repeatTimes) =>
        Charts.SetTransition(chart, target, properties, duration, easing, function, repeatTimes);

    /// <inheritdoc cref="Charts.GetPointsAt"/>
    [JSExport]
    public static int[]? GetPointsAt(int chart, float x, float y, string strategy, string findPointFor) =>
        Charts.GetPointsAt(chart, x, y, strategy, findPointFor);

    /// <inheritdoc cref="Charts.ScalePixelsToData"/>
    [JSExport]
    public static string? ScalePixelsToData(int chart, double x, double y, int xAxisIndex, int yAxisIndex) =>
        Charts.ScalePixelsToData(chart, x, y, xAxisIndex, yAxisIndex);

    /// <inheritdoc cref="Charts.ScaleDataToPixels"/>
    [JSExport]
    public static double[]? ScaleDataToPixels(int chart, double x, double y, int xAxisIndex, int yAxisIndex) =>
        Charts.ScaleDataToPixels(chart, x, y, xAxisIndex, yAxisIndex);

    /// <inheritdoc cref="Charts.SetSharedAxes"/>
    [JSExport]
    public static void SetSharedAxes(int[] axes) => Charts.SetSharedAxes(axes);

    /// <inheritdoc cref="Charts.RotateTo"/>
    [JSExport]
    public static void RotateTo(int chart, double longitude, double latitude, int durationMs) =>
        Charts.RotateTo(chart, longitude, latitude, durationMs);

    /// <inheritdoc cref="Charts.GetFrame"/>
    [JSExport]
    public static float[]? GetFrame(int chart) => Charts.GetFrame(chart) is { IsEmpty: false } frame ? frame.ToArray() : null;

    /// <inheritdoc cref="Charts.Resize"/>
    [JSExport]
    public static void Resize(int chart, float width, float height) => Charts.Resize(chart, width, height);

    /// <inheritdoc cref="Charts.PointerMove"/>
    [JSExport]
    public static void PointerMove(int chart, float x, float y) => Charts.PointerMove(chart, x, y);

    /// <inheritdoc cref="Charts.PointerDown"/>
    [JSExport]
    public static void PointerDown(int chart, float x, float y, bool isSecondary) => Charts.PointerDown(chart, x, y, isSecondary);

    /// <inheritdoc cref="Charts.PointerUp"/>
    [JSExport]
    public static void PointerUp(int chart, float x, float y, bool isSecondary) => Charts.PointerUp(chart, x, y, isSecondary);

    /// <inheritdoc cref="Charts.PointerLeave"/>
    [JSExport]
    public static void PointerLeave(int chart) => Charts.PointerLeave(chart);

    /// <inheritdoc cref="Charts.Wheel"/>
    [JSExport]
    public static bool Wheel(int chart, float x, float y, float delta) => Charts.Wheel(chart, x, y, delta);

    /// <inheritdoc cref="Charts.UsesTouch"/>
    [JSExport]
    public static bool UsesTouch(int chart) => Charts.UsesTouch(chart);

    /// <inheritdoc cref="Charts.Pinch"/>
    [JSExport]
    public static void Pinch(int chart, float x, float y, float scale) => Charts.Pinch(chart, x, y, scale);
}
