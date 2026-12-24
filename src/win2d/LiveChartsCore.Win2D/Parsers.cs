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

using System.Globalization;
using LiveChartsCore.Drawing;
using LiveChartsCore.Measure;

namespace LiveChartsCore.Win2D;

/// <summary>
/// Parses the text forms of LiveCharts values: "4", "4,8" or "1,2,3,4".
/// </summary>
public static class Parsers
{
    /// <summary>Parses a margin, a side can be "Auto".</summary>
    public static Margin Margin(string value)
    {
        var p = value.Split(',').Select(x => x.Trim()).Select(x =>
            string.Equals(x, "auto", StringComparison.OrdinalIgnoreCase)
                ? LiveChartsCore.Measure.Margin.Auto
                : float.TryParse(x, NumberStyles.Float, CultureInfo.InvariantCulture, out var f) ? f : 0).ToArray();
        return p.Length switch
        {
            1 => new Margin(p[0]),
            2 => new Margin(p[0], p[1]),
            4 => new Margin(p[0], p[1], p[2], p[3]),
            _ => new Margin()
        };
    }

    /// <summary>Parses a padding.</summary>
    public static Padding Padding(string value)
    {
        var p = Split(value);
        return p.Length switch
        {
            1 => new Padding(p[0]),
            2 => new Padding(p[0], p[1]),
            4 => new Padding(p[0], p[1], p[2], p[3]),
            _ => new Padding()
        };
    }

    /// <summary>Parses a point.</summary>
    public static LvcPoint Point(string value)
    {
        var p = Split(value);
        return p.Length switch
        {
            1 => new LvcPoint(p[0], p[0]),
            2 => new LvcPoint(p[0], p[1]),
            _ => new LvcPoint()
        };
    }

    /// <summary>Parses a point with double precision.</summary>
    public static LvcPointD PointD(string value)
    {
        var p = Split(value);
        return p.Length switch
        {
            1 => new LvcPointD(p[0], p[0]),
            2 => new LvcPointD(p[0], p[1]),
            _ => new LvcPointD()
        };
    }

    /// <summary>Parses a list of numbers separated by commas or spaces.</summary>
    public static float[] Floats(string value) => Split(value);

    private static float[] Split(string value) =>
        [.. value.Split([',', ' '], StringSplitOptions.RemoveEmptyEntries)
            .Select(x => float.TryParse(x, NumberStyles.Float, CultureInfo.InvariantCulture, out var f) ? f : 0)];
}
