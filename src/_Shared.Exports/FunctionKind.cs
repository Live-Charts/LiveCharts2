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

namespace LiveChartsCore.Exports;

/// <summary>
/// What a function of the app receives, the code of each language has the same numbers, functions.js for example.
/// </summary>
internal enum FunctionKind
{
    /// <summary>A number.</summary>
    Number = 1,

    /// <summary>A date, in milliseconds since 1970.</summary>
    Date = 2,

    /// <summary>The object of a point.</summary>
    Point = 3,

    /// <summary>The objects of many points, in a list.</summary>
    Points = 4,

    /// <summary>The value of a land, and its series.</summary>
    LandValue = 5,

    /// <summary>The x and the y of the pointer.</summary>
    Pointer = 6,

    /// <summary>The objects of the new points and then the old ones, the number is the count of the new ones.</summary>
    Hover = 7,

    /// <summary>Only the chart.</summary>
    Chart = 8,

    /// <summary>The x and the y of the pointer, the closest element, and all of them.</summary>
    VisualElements = 9,

    /// <summary>The x and the y of the pointer, and the element.</summary>
    VisualElement = 10,

    /// <summary>A node of a sankey.</summary>
    Node = 11,

    /// <summary>The source and the target of a link of a sankey, the number is its weight.</summary>
    Link = 12,
}
