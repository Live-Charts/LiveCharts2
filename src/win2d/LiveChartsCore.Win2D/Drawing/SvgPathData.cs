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

namespace LiveChartsCore.Win2D.Drawing;

/// <summary>
/// SVG path data ("M 0 0 L 10 10 Z"), parsed once and written into a <see cref="PathWriter"/> on demand.
/// Win2D has no SVG path parser (SkiaSharp has SKPath.ParseSvgPathData), this one covers the
/// commands M, L, H, V, C, S, Q, T, A and Z, absolute and relative.
/// </summary>
public sealed class SvgPathData
{
    private readonly List<(char Command, float[] Args)> _commands;

    private SvgPathData(List<(char, float[])> commands) => _commands = commands;

    /// <summary>Parses SVG path data.</summary>
    public static SvgPathData Parse(string data)
    {
        var commands = new List<(char, float[])>();
        var i = 0;
        var command = '\0';

        while (true)
        {
            SkipSeparators(data, ref i);
            if (i >= data.Length) break;

            if (char.IsLetter(data[i]) && data[i] is not ('e' or 'E'))
            {
                command = data[i++];
                if (command is 'Z' or 'z')
                {
                    commands.Add((command, []));
                    continue;
                }
            }

            var count = ArgCount(command);
            if (count == 0) throw new FormatException($"Unsupported SVG path command '{command}'.");

            var args = new float[count];
            for (var a = 0; a < count; a++)
            {
                SkipSeparators(data, ref i);
                // the arc flags can be written without separators ("a1 1 0 01 10 10").
                args[a] = command is 'A' or 'a' && a is 3 or 4
                    ? data[i++] - '0'
                    : ReadNumber(data, ref i);
            }

            commands.Add((command, args));

            // a moveto followed by more pairs means lineto.
            if (command == 'M') command = 'L';
            else if (command == 'm') command = 'l';
        }

        return new SvgPathData(commands);
    }

    /// <summary>Writes the path into the writer.</summary>
    public void WriteTo(PathWriter path)
    {
        float x = 0, y = 0, startX = 0, startY = 0;
        float lastCx = 0, lastCy = 0;
        var lastCommand = '\0';

        foreach (var (command, a) in _commands)
        {
            var relative = char.IsLower(command);
            float ox = relative ? x : 0, oy = relative ? y : 0;

            switch (char.ToUpperInvariant(command))
            {
                case 'M':
                    x = ox + a[0]; y = oy + a[1];
                    path.MoveTo(x, y);
                    startX = x; startY = y;
                    break;
                case 'L':
                    x = ox + a[0]; y = oy + a[1];
                    path.LineTo(x, y);
                    break;
                case 'H':
                    x = ox + a[0];
                    path.LineTo(x, y);
                    break;
                case 'V':
                    y = oy + a[0];
                    path.LineTo(x, y);
                    break;
                case 'C':
                    path.CubicTo(ox + a[0], oy + a[1], ox + a[2], oy + a[3], ox + a[4], oy + a[5]);
                    lastCx = ox + a[2]; lastCy = oy + a[3];
                    x = ox + a[4]; y = oy + a[5];
                    break;
                case 'S':
                {
                    var (c1x, c1y) = char.ToUpperInvariant(lastCommand) is 'C' or 'S'
                        ? (2 * x - lastCx, 2 * y - lastCy)
                        : (x, y);
                    path.CubicTo(c1x, c1y, ox + a[0], oy + a[1], ox + a[2], oy + a[3]);
                    lastCx = ox + a[0]; lastCy = oy + a[1];
                    x = ox + a[2]; y = oy + a[3];
                    break;
                }
                case 'Q':
                    path.QuadTo(ox + a[0], oy + a[1], ox + a[2], oy + a[3]);
                    lastCx = ox + a[0]; lastCy = oy + a[1];
                    x = ox + a[2]; y = oy + a[3];
                    break;
                case 'T':
                {
                    var (cx, cy) = char.ToUpperInvariant(lastCommand) is 'Q' or 'T'
                        ? (2 * x - lastCx, 2 * y - lastCy)
                        : (x, y);
                    path.QuadTo(cx, cy, ox + a[0], oy + a[1]);
                    lastCx = cx; lastCy = cy;
                    x = ox + a[0]; y = oy + a[1];
                    break;
                }
                case 'A':
                    x = ox + a[5]; y = oy + a[6];
                    path.ArcTo(Math.Abs(a[0]), Math.Abs(a[1]), a[2], a[3] != 0, a[4] != 0, x, y);
                    break;
                case 'Z':
                    path.Close();
                    x = startX; y = startY;
                    break;
                default:
                    break;
            }

            lastCommand = command;
        }
    }

    private static int ArgCount(char command) =>
        char.ToUpperInvariant(command) switch
        {
            'M' or 'L' or 'T' => 2,
            'H' or 'V' => 1,
            'C' => 6,
            'S' or 'Q' => 4,
            'A' => 7,
            _ => 0
        };

    private static void SkipSeparators(string s, ref int i)
    {
        while (i < s.Length && (char.IsWhiteSpace(s[i]) || s[i] == ',')) i++;
    }

    private static float ReadNumber(string s, ref int i)
    {
        var start = i;
        if (i < s.Length && s[i] is '+' or '-') i++;

        var hasDot = false;
        while (i < s.Length)
        {
            var c = s[i];
            if (char.IsDigit(c)) { i++; continue; }
            if (c == '.' && !hasDot) { hasDot = true; i++; continue; }
            if (c is 'e' or 'E')
            {
                i++;
                if (i < s.Length && s[i] is '+' or '-') i++;
                continue;
            }
            break;
        }

        if (start == i) throw new FormatException($"Invalid SVG path data near index {start}.");
        return float.Parse(s.AsSpan(start, i - start), NumberStyles.Float, CultureInfo.InvariantCulture);
    }
}
