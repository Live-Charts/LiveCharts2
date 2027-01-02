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

using LiveChartsCore.Exports;

namespace LiveChartsCore.Native;

/// <summary>
/// The functions of the app, in the order of "lvc_host" in livecharts.h. A text has its address and its length, in UTF-16.
/// </summary>
internal unsafe struct HostCalls
{
    /// <summary>The app must call lvc_run_pending in its thread; the only function that is called from any thread.</summary>
    public delegate* unmanaged<void> Wake;

    /// <inheritdoc cref="Host.RequestFrame"/>
    public delegate* unmanaged<int, void> RequestFrame;

    /// <inheritdoc cref="Host.SetError"/>
    public delegate* unmanaged<char*, int, void> SetError;

    /// <inheritdoc cref="Host.GetDefaultFamily"/>
    public delegate* unmanaged<void> GetDefaultFamily;

    /// <inheritdoc cref="Host.HasFamily"/>
    public delegate* unmanaged<char*, int, int> HasFamily;

    /// <inheritdoc cref="Host.GetMetrics"/>
    public delegate* unmanaged<char*, int, int, int, double*, void> GetMetrics;

    /// <inheritdoc cref="Host.GetAdvances"/>
    public delegate* unmanaged<char*, int, int, int, char*, int, int*, int> GetAdvances;

    /// <inheritdoc cref="Host.FindFunction"/>
    public delegate* unmanaged<int, char*, int, int> FindFunction;

    /// <inheritdoc cref="Host.Call"/>
    public delegate* unmanaged<int, int, double*, int, int*, int, void> Call;

    /// <inheritdoc cref="Host.CallMapping"/>
    public delegate* unmanaged<int, char*, int, int, double*, int> CallMapping;

    /// <inheritdoc cref="Host.CallEasing"/>
    public delegate* unmanaged<int, double, double> CallEasing;
}
