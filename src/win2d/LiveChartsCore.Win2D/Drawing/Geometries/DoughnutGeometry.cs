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

namespace LiveChartsCore.Win2D.Drawing.Geometries;

/// <summary>A slice of a pie or doughnut.</summary>
public class DoughnutGeometry : BaseDoughnutGeometry, IDrawnElement<Win2DDrawingContext>
{
    private const float ToRadians = (float)(Math.PI / 180);

    /// <inheritdoc cref="IDrawnElement{TDrawingContext}.Draw(TDrawingContext)" />
    public virtual void Draw(Win2DDrawingContext context)
    {
        var pushout = PushOut;
        var session = context.DrawingSession;
        var transform = session.Transform;

        if (pushout > 0)
        {
            var pushoutAngle = (StartAngle + 0.5f * SweepAngle) * ToRadians;
            session.Transform = System.Numerics.Matrix3x2.CreateTranslation(
                pushout * MathF.Cos(pushoutAngle), pushout * MathF.Sin(pushoutAngle)) * transform;
        }

        if (CornerRadius == 0) ClassicDraw(context);
        else if (SweepAngle > 0.01) RoundedDraw(context);

        if (pushout > 0) session.Transform = transform;
    }

    private void ClassicDraw(Win2DDrawingContext context)
    {
        var cx = CenterX;
        var cy = CenterY;
        var wedge = InnerRadius;
        var r = Width * 0.5f;
        var startAngle = StartAngle;
        var sweepAngle = SweepAngle;

        context.DrawPath(path =>
        {
            path.MoveTo(
                cx + MathF.Cos(startAngle * ToRadians) * wedge,
                cy + MathF.Sin(startAngle * ToRadians) * wedge);
            path.LineTo(
                cx + MathF.Cos(startAngle * ToRadians) * r,
                cy + MathF.Sin(startAngle * ToRadians) * r);
            path.ArcTo(X, Y, Width, Height, startAngle, sweepAngle);
            path.LineTo(
                cx + MathF.Cos((sweepAngle + startAngle) * ToRadians) * wedge,
                cy + MathF.Sin((sweepAngle + startAngle) * ToRadians) * wedge);

            if (wedge > 0)
                path.ArcTo(
                    wedge, wedge, 0, sweepAngle > 180, false,
                    cx + MathF.Cos(startAngle * ToRadians) * wedge,
                    cy + MathF.Sin(startAngle * ToRadians) * wedge);

            path.Close();
        });
    }

    // a port of the SkiaSharp DoughnutGeometry.RoundedDraw, see that file for the geometry.
    private void RoundedDraw(Win2DDrawingContext context)
    {
        var cx = CenterX;
        var cy = CenterY;
        var innerRadius = InnerRadius;
        var r = Width * 0.5f;
        var startAngle = StartAngle;
        var sweepAngle = SweepAngle;
        var pushout = PushOut;
        var cr = CornerRadius;
        var crDir = InvertedCornerRadius ? -1 : 1;

        var hMax = (r + pushout - innerRadius) * 0.5f;
        if (cr > hMax) cr = hMax;

        var px1 = cx + MathF.Cos(startAngle * ToRadians) * innerRadius;
        var py1 = cy + MathF.Sin(startAngle * ToRadians) * innerRadius;
        var px2 = cx + MathF.Cos(startAngle * ToRadians) * r;
        var py2 = cy + MathF.Sin(startAngle * ToRadians) * r;

        var or = Math.Sqrt(Math.Pow(cx - px2, 2) + Math.Pow(cy - py2, 2));
        var coa = crDir * Math.Atan(cr / (or - cr));

        if (sweepAngle * ToRadians < Math.Abs(2 * coa))
        {
            cr = 0.01f;
            coa = crDir * Math.Atan(cr / (or - cr));
            crDir = 1;
        }

        var a1 = startAngle * ToRadians + coa;
        var xic1 = cx + MathF.Cos(startAngle * ToRadians) * (r - cr);
        var yic1 = cy + MathF.Sin(startAngle * ToRadians) * (r - cr);
        var xjc1 = (float)(cx + Math.Cos(a1) * r);
        var yjc1 = (float)(cy + Math.Sin(a1) * r);

        var xmc2 = cx + MathF.Cos((startAngle + sweepAngle) * ToRadians) * r;
        var ymc2 = cy + MathF.Sin((startAngle + sweepAngle) * ToRadians) * r;
        var xjc2 = cx + MathF.Cos((startAngle + sweepAngle) * ToRadians) * (r - cr);
        var yjc2 = cy + MathF.Sin((startAngle + sweepAngle) * ToRadians) * (r - cr);

        var px3 = cx + MathF.Cos((sweepAngle + startAngle) * ToRadians) * innerRadius;
        var py3 = cy + MathF.Sin((sweepAngle + startAngle) * ToRadians) * innerRadius;
        var ir = Math.Sqrt(Math.Pow(cx - px3, 2) + Math.Pow(cy - py3, 2));
        var cia = crDir * Math.Atan(cr / (ir + cr));
        var a3 = (startAngle + sweepAngle) * ToRadians - cia;
        var xic3 = cx + MathF.Cos((startAngle + sweepAngle) * ToRadians) * (innerRadius + cr);
        var yic3 = cy + MathF.Sin((startAngle + sweepAngle) * ToRadians) * (innerRadius + cr);
        var xjc3 = (float)(cx + Math.Cos(a3) * innerRadius);
        var yjc3 = (float)(cy + Math.Sin(a3) * innerRadius);

        var a4 = startAngle * ToRadians + cia;
        var xic4 = (float)(cx + Math.Cos(a4) * innerRadius);
        var yic4 = (float)(cy + Math.Sin(a4) * innerRadius);
        var xjc4 = cx + MathF.Cos(startAngle * ToRadians) * (innerRadius + cr);
        var yjc4 = cy + MathF.Sin(startAngle * ToRadians) * (innerRadius + cr);

        context.DrawPath(path =>
        {
            path.MoveTo(xjc4, yjc4);
            path.LineTo(xic1, yic1);
            path.ArcTo(px2, py2, xjc1, yjc1, cr);
            path.ArcTo(X, Y, Width, Height, (float)(a1 / ToRadians), sweepAngle - 2 * (float)(coa / ToRadians));
            path.ArcTo(xmc2, ymc2, xjc2, yjc2, cr);
            path.LineTo(xic3, yic3);

            if (cr < innerRadius)
            {
                path.ArcTo(px3, py3, xjc3, yjc3, cr);
                path.ArcTo(
                    innerRadius, innerRadius, 0,
                    sweepAngle - 2 * cia / ToRadians > 180, false,
                    xic4, yic4);
                path.ArcTo(px1, py1, xjc4, yjc4, cr);
            }
            else
            {
                path.ArcTo(cx, cy, xjc4, yjc4, innerRadius);
            }

            path.Close();
        });
    }
}
