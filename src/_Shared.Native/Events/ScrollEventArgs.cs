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

using LiveChartsCore.Drawing;

namespace LiveChartsCore.Native.Events;

/// <summary>
/// Defines the scroll event args.
/// </summary>
/// <remarks>
/// Initializes a new instance of the <see cref="ScreenEventArgs"/> class.
/// </remarks>
/// <param name="location">The pointer location.</param>
/// <param name="scrollDelta">Indicates the scroll delta.</param>
/// <param name="originalEvent">The original event.</param>
public class ScrollEventArgs(LvcPoint location, double scrollDelta, object originalEvent) : ScreenEventArgs(location, originalEvent)
{

    /// <summary>
    /// Gets the scroll delta.
    /// </summary>
    public double ScrollDelta { get; } = scrollDelta;

    /// <summary>
    /// Gets or sets whether the chart used the scroll, for example to zoom, then the container must not scroll.
    /// </summary>
    public bool Handled { get; set; }
}
