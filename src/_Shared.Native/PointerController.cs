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

// just diable this... this events are not called for all the platforms
// this is an annoying warning that makes no sense in this case
#pragma warning disable CS0067 // The event is never used

using LiveChartsCore.Native.Events;

namespace LiveChartsCore.Native;

internal partial class PointerController
{
    public event PressedHandler? Pressed;

    public event PressedHandler? Released;

    public event ScreenHandler? Moved;

    public event Handler? Exited;

    public event PinchHandler? Pinched;

    public event ScrollHandler? Scrolled;

    /// <summary>
    /// Gets or sets a function that returns whether the chart uses the scroll, for example to zoom. It is for the
    /// platforms that must know it when the scroll starts, the others use <see cref="ScrollEventArgs.Handled"/>.
    /// </summary>
    public System.Func<bool>? UsesScroll { get; set; }

    /// <summary>
    /// Gets or sets a function that returns whether the fingers zoom or pan the chart. When they do not, the container
    /// can use them, for example to scroll.
    /// </summary>
    public System.Func<bool>? UsesTouch { get; set; }
}
