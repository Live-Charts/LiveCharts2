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

using System;
using System.Numerics;
using LiveChartsCore.Drawing;

namespace LiveChartsCore.DrawCommands.Drawing.Geometries;

/// <inheritdoc cref="BaseDoughnutGeometry" />
public class DoughnutGeometry : BaseDoughnutGeometry, IDrawnElement<CommandsDrawingContext>
{
    /// <inheritdoc cref="IDrawnElement{TDrawingContext}.Draw(TDrawingContext)" />
    public virtual void Draw(CommandsDrawingContext context)
    {
        var pushOut = PushOut;

        if (pushOut > 0)
        {
            var angle = (StartAngle + 0.5f * SweepAngle) * (float)(Math.PI / 180);
            context.Commands.Save();
            context.Commands.Transform(Matrix3x2.CreateTranslation(pushOut * (float)Math.Cos(angle), pushOut * (float)Math.Sin(angle)));
        }

        if (CornerRadius == 0) DrawSlice(context);
        else DrawRoundedSlice(context);

        if (pushOut > 0) context.Commands.Restore();
    }

    private void DrawSlice(CommandsDrawingContext context)
    {
        var commands = context.Commands;
        commands.BeginPath();
        var cx = CenterX;
        var cy = CenterY;
        var wedge = InnerRadius;
        var r = Width * 0.5f;
        var startAngle = StartAngle;
        var sweepAngle = SweepAngle;
        const float toRadians = (float)(Math.PI / 180);

        commands.MoveTo(
            (float)(cx + Math.Cos(startAngle * toRadians) * wedge),
            (float)(cy + Math.Sin(startAngle * toRadians) * wedge));
        commands.LineTo(
            (float)(cx + Math.Cos(startAngle * toRadians) * r),
            (float)(cy + Math.Sin(startAngle * toRadians) * r));
        commands.Arc(X, Y, Width, Height, startAngle, sweepAngle);
        commands.LineTo(
            (float)(cx + Math.Cos((sweepAngle + startAngle) * toRadians) * wedge),
            (float)(cy + Math.Sin((sweepAngle + startAngle) * toRadians) * wedge));
        commands.Arc(cx - wedge, cy - wedge, wedge * 2, wedge * 2, startAngle + sweepAngle, -sweepAngle);

        commands.Close();

        commands.EndPath();
        context.Shape().DrawPath();
    }

    private void DrawRoundedSlice(CommandsDrawingContext context)
    {
        // nothing to see, and the corners need some space
        if (SweepAngle <= 0.01) return;

        var commands = context.Commands;
        commands.BeginPath();
        var cx = CenterX;
        var cy = CenterY;
        var innerRadius = InnerRadius;
        var r = Width * 0.5f;
        var startAngle = StartAngle;
        var sweepAngle = SweepAngle;
        const float toRadians = (float)(Math.PI / 180);
        var pushout = PushOut;

        var cr = CornerRadius;
        var crDir = InvertedCornerRadius ? -1 : 1;

        var ma = (startAngle + sweepAngle) * 0.6 * toRadians;
        var hiMax = (float)(Math.Sin(ma) * innerRadius);
        var hMax = (r + pushout - innerRadius) * 0.5f;
        if (cr > hMax) cr = hMax;

        var px1 = (float)(cx + Math.Cos(startAngle * toRadians) * innerRadius);
        var py1 = (float)(cy + Math.Sin(startAngle * toRadians) * innerRadius);
        var px2 = (float)(cx + Math.Cos(startAngle * toRadians) * r);
        var py2 = (float)(cy + Math.Sin(startAngle * toRadians) * r);

        var or = Math.Sqrt(Math.Pow(cx - px2, 2) + Math.Pow(cy - py2, 2));
        var coa = crDir * Math.Atan(cr / (or - cr));

        if (sweepAngle * toRadians < Math.Abs(2 * coa))
        {
            cr = 0.01f;
            coa = crDir * Math.Atan(cr / (or - cr));
            crDir = 1;
        }

        var a1 = startAngle * toRadians + coa;
        var xic1 = (float)(cx + Math.Cos(startAngle * toRadians) * (r - cr));
        var yic1 = (float)(cy + Math.Sin(startAngle * toRadians) * (r - cr));
        var xjc1 = (float)(cx + Math.Cos(a1) * r);
        var yjc1 = (float)(cy + Math.Sin(a1) * r);

        var a2 = (startAngle + sweepAngle) * toRadians - coa;
        var xmc2 = (float)(cx + Math.Cos((startAngle + sweepAngle) * toRadians) * r);
        var ymc2 = (float)(cy + Math.Sin((startAngle + sweepAngle) * toRadians) * r);
        var xjc2 = (float)(cx + Math.Cos((startAngle + sweepAngle) * toRadians) * (r - cr));
        var yjc2 = (float)(cy + Math.Sin((startAngle + sweepAngle) * toRadians) * (r - cr));

        var px3 = (float)(cx + Math.Cos((sweepAngle + startAngle) * toRadians) * innerRadius);
        var py3 = (float)(cy + Math.Sin((sweepAngle + startAngle) * toRadians) * innerRadius);
        var ir = Math.Sqrt(Math.Pow(cx - px3, 2) + Math.Pow(cy - py3, 2));
        var cia = crDir * Math.Atan(cr / (ir + cr));

        var a3 = (startAngle + sweepAngle) * toRadians - cia;
        var xic3 = (float)(cx + Math.Cos((startAngle + sweepAngle) * toRadians) * (innerRadius + cr));
        var yic3 = (float)(cy + Math.Sin((startAngle + sweepAngle) * toRadians) * (innerRadius + cr));
        var xjc3 = (float)(cx + Math.Cos(a3) * innerRadius);
        var yjc3 = (float)(cy + Math.Sin(a3) * innerRadius);

        var a4 = startAngle * toRadians + cia;
        var xic4 = (float)(cx + Math.Cos(a4) * innerRadius);
        var yic4 = (float)(cy + Math.Sin(a4) * innerRadius);
        var xjc4 = (float)(cx + Math.Cos(startAngle * toRadians) * (innerRadius + cr));
        var yjc4 = (float)(cy + Math.Sin(startAngle * toRadians) * (innerRadius + cr));

        commands.MoveTo(xjc4, yjc4);

        commands.LineTo(xic1, yic1);
        commands.ArcToTangent(px2, py2, xjc1, yjc1, cr);

        commands.Arc(X, Y, Width, Height, (float)(a1 / toRadians), sweepAngle - 2 * (float)(coa / toRadians));

        commands.ArcToTangent(xmc2, ymc2, xjc2, yjc2, cr);

        commands.LineTo(xic3, yic3);

        if (cr < innerRadius)
        {
            commands.ArcToTangent(px3, py3, xjc3, yjc3, cr);

            commands.Arc(
                cx - innerRadius, cy - innerRadius, innerRadius * 2, innerRadius * 2,
                (float)(a3 / toRadians), (float)((a4 - a3) / toRadians));

            commands.ArcToTangent(px1, py1, xjc4, yjc4, cr);
        }
        else
        {
            commands.ArcToTangent(cx, cy, xjc4, yjc4, innerRadius);
        }

        commands.Close();

        commands.EndPath();
        context.Shape().DrawPath();
    }
}
