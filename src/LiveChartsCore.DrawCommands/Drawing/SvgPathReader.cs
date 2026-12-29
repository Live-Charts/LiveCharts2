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

namespace LiveChartsCore.DrawCommands.Drawing;

/// <summary>
/// Reads SVG path data into a path of simple commands, so a painter does not need to know SVG.
/// </summary>
internal sealed class SvgPathReader(string text, CommandsPath path)
{
    private int _index;

    public bool Read()
    {
        // the current point, the start of the shape and the last control point
        float x = 0, y = 0, startX = 0, startY = 0, controlX = 0, controlY = 0;
        var (command, previous) = ('\0', '\0');

        while (SkipSeparators())
        {
            var c = text[_index];
            if (char.IsLetter(c))
            {
                command = c;
                _index++;
            }
            // more numbers repeat the command, after a move they are lines
            else if (command is '\0' or 'z' or 'Z') return false;
            else if (command is 'm' or 'M') command = command == 'm' ? 'l' : 'L';

            var isRelative = char.IsLower(command);
            var (ox, oy) = isRelative ? (x, y) : (0, 0);
            var kind = char.ToUpperInvariant(command);

            switch (kind)
            {
                case 'M':
                    if (!Number(out x) || !Number(out y)) return false;
                    (x, y) = (x + ox, y + oy);
                    (startX, startY) = (x, y);
                    path.MoveTo(x, y);
                    break;
                case 'L':
                    if (!Number(out x) || !Number(out y)) return false;
                    (x, y) = (x + ox, y + oy);
                    path.LineTo(x, y);
                    break;
                case 'H':
                    if (!Number(out x)) return false;
                    x += ox;
                    path.LineTo(x, y);
                    break;
                case 'V':
                    if (!Number(out y)) return false;
                    y += oy;
                    path.LineTo(x, y);
                    break;
                case 'C' or 'S':
                {
                    // S starts with the last control point of the previous curve, at the other side of the point
                    float x1 = 2 * x - controlX, y1 = 2 * y - controlY;
                    if (kind == 'S')
                    {
                        if (previous is not ('C' or 'S')) (x1, y1) = (x, y);
                    }
                    else
                    {
                        if (!Number(out x1) || !Number(out y1)) return false;
                        (x1, y1) = (x1 + ox, y1 + oy);
                    }

                    if (!Number(out controlX) || !Number(out controlY) || !Number(out x) || !Number(out y)) return false;
                    (controlX, controlY, x, y) = (controlX + ox, controlY + oy, x + ox, y + oy);
                    path.CubicTo(x1, y1, controlX, controlY, x, y);
                    break;
                }
                case 'Q' or 'T':
                    if (kind == 'T')
                    {
                        (controlX, controlY) = previous is 'Q' or 'T' ? (2 * x - controlX, 2 * y - controlY) : (x, y);
                    }
                    else
                    {
                        if (!Number(out controlX) || !Number(out controlY)) return false;
                        (controlX, controlY) = (controlX + ox, controlY + oy);
                    }

                    if (!Number(out x) || !Number(out y)) return false;
                    (x, y) = (x + ox, y + oy);
                    path.QuadTo(controlX, controlY, x, y);
                    break;
                case 'A':
                {
                    if (!Number(out var rx) || !Number(out var ry) || !Number(out var rotation) ||
                        !Flag(out var isLarge) || !Flag(out var isClockwise)) return false;

                    var (fromX, fromY) = (x, y);
                    if (!Number(out x) || !Number(out y)) return false;
                    (x, y) = (x + ox, y + oy);
                    Arc(fromX, fromY, rx, ry, rotation, isLarge, isClockwise, x, y);
                    break;
                }
                case 'Z':
                    path.Close();
                    (x, y) = (startX, startY);
                    break;
                default:
                    return false;
            }

            previous = kind;
        }

        return true;
    }

    // an arc as beziers of a quarter of an ellipse, or less (https://www.w3.org/TR/SVG/implnote.html#ArcImplementationNotes)
    private void Arc(
        double x0, double y0, double rx, double ry, double rotation, bool isLarge, bool isClockwise, double x, double y)
    {
        (rx, ry) = (Math.Abs(rx), Math.Abs(ry));
        if (rx == 0 || ry == 0)
        {
            path.LineTo((float)x, (float)y);
            return;
        }

        if (x0 == x && y0 == y) return;

        var (sin, cos) = Math.SinCos(rotation * Math.PI / 180);
        double dx = (x0 - x) / 2, dy = (y0 - y) / 2;
        double x1 = cos * dx + sin * dy, y1 = cos * dy - sin * dx;

        // the radii grow when the ellipse does not reach both points
        var scale = x1 * x1 / (rx * rx) + y1 * y1 / (ry * ry);
        if (scale > 1) (rx, ry) = (rx * Math.Sqrt(scale), ry * Math.Sqrt(scale));

        double a = rx * rx, b = ry * ry, d = a * y1 * y1 + b * x1 * x1;
        var k = Math.Sqrt(Math.Max(0, (a * b - d) / d)) * (isLarge == isClockwise ? -1 : 1);
        double cx1 = k * rx * y1 / ry, cy1 = -k * ry * x1 / rx;
        double cx = cos * cx1 - sin * cy1 + (x0 + x) / 2, cy = sin * cx1 + cos * cy1 + (y0 + y) / 2;

        var start = Math.Atan2((y1 - cy1) / ry, (x1 - cx1) / rx);
        var sweep = Math.Atan2((-y1 - cy1) / ry, (-x1 - cx1) / rx) - start;
        if (isClockwise && sweep < 0) sweep += 2 * Math.PI;
        if (!isClockwise && sweep > 0) sweep -= 2 * Math.PI;

        var count = (int)Math.Ceiling(Math.Abs(sweep) / (Math.PI / 2) - 1e-6);
        var step = sweep / count;
        var length = 4d / 3 * Math.Tan(step / 4);

        for (var i = 0; i < count; i++)
        {
            var (sin1, cos1) = Math.SinCos(start + i * step);
            var (sin2, cos2) = Math.SinCos(start + (i + 1) * step);
            var (ax, ay) = Point(cos1 - length * sin1, sin1 + length * cos1);
            var (bx, by) = Point(cos2 + length * sin2, sin2 - length * cos2);
            var (ex, ey) = i == count - 1 ? ((float)x, (float)y) : Point(cos2, sin2);
            path.CubicTo(ax, ay, bx, by, ex, ey);
        }

        (float, float) Point(double u, double v) =>
            ((float)(cx + cos * rx * u - sin * ry * v), (float)(cy + sin * rx * u + cos * ry * v));
    }

    private bool SkipSeparators()
    {
        while (_index < text.Length && (char.IsWhiteSpace(text[_index]) || text[_index] == ',')) _index++;
        return _index < text.Length;
    }

    // the flags of an arc are written with or without separators: "a1 1 0 01 5 5"
    private bool Flag(out bool value)
    {
        value = false;
        if (!SkipSeparators() || text[_index] is not ('0' or '1')) return false;
        value = text[_index++] == '1';
        return true;
    }

    private bool Number(out float value)
    {
        value = 0;
        if (!SkipSeparators()) return false;

        var start = _index;
        if (text[_index] is '+' or '-') _index++;
        Digits();
        if (_index < text.Length && text[_index] == '.')
        {
            _index++;
            Digits();
        }

        if (_index < text.Length && text[_index] is 'e' or 'E')
        {
            _index++;
            if (_index < text.Length && text[_index] is '+' or '-') _index++;
            Digits();
        }

        return float.TryParse(text.AsSpan(start, _index - start), NumberStyles.Float, CultureInfo.InvariantCulture, out value);

        void Digits()
        {
            while (_index < text.Length && char.IsAsciiDigit(text[_index])) _index++;
        }
    }
}
