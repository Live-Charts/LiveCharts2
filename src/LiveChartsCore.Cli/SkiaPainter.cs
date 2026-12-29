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


using System.Text;
using LiveChartsCore.DrawCommands.Drawing;
using SkiaSharp;

namespace LiveChartsCore.Cli;

/// <summary>
/// Paints a frame with SkiaSharp. It is an example of what a platform needs to draw the charts: it reads the numbers of
/// <see cref="DrawCommand"/> in order, and knows nothing about series or axes.
/// </summary>
/// <param name="texts">Draws the texts, it must be the one that measures them.</param>
public sealed class SkiaPainter(SkiaTexts texts) : IDisposable
{
    private readonly SKPaint _paint = new();

    // what the frame defines, by id
    private readonly Dictionary<int, SKObject> _resources = [];

    /// <summary>Paints a frame.</summary>
    /// <param name="canvas">The canvas.</param>
    /// <param name="frame">The frame.</param>
    public void Paint(SKCanvas canvas, ReadOnlySpan<float> frame)
    {
        var reader = new Reader(frame);

        while (!reader.IsEnd)
        {
            var command = (DrawCommand)reader.Next();

            switch (command)
            {
                case DrawCommand.Begin:
                    var version = reader.Next();
                    if (version != CommandsWriter.Version) throw new NotSupportedException($"Unknown version {version}.");
                    _ = (reader.Next(), reader.Next()); // the size, the canvas already has it
                    break;

                case DrawCommand.Save:
                    _ = canvas.Save();
                    break;

                case DrawCommand.Restore:
                    canvas.Restore();
                    break;

                case DrawCommand.Transform:
                    var (m11, m12, m21, m22) = (reader.Next(), reader.Next(), reader.Next(), reader.Next());
                    var matrix = new SKMatrix(m11, m21, reader.Next(), m12, m22, reader.Next(), 0, 0, 1);
                    canvas.Concat(ref matrix);
                    break;

                case DrawCommand.Clip:
                    canvas.ClipRect(reader.NextRectangle());
                    break;

                case DrawCommand.Clear:
                    canvas.Clear(reader.NextColor());
                    break;

                case DrawCommand.LinearGradient:
                    var linearId = (int)reader.Next();
                    var (start, end) = (reader.NextPoint(), reader.NextPoint());
                    var linearMode = (SKShaderTileMode)reader.Next();
                    var linear = reader.NextStops();
                    _resources[linearId] = SKShader.CreateLinearGradient(start, end, linear.Colors, linear.Positions, linearMode);
                    break;

                case DrawCommand.RadialGradient:
                    var radialId = (int)reader.Next();
                    var (center, radius) = (reader.NextPoint(), reader.Next());
                    var radialMode = (SKShaderTileMode)reader.Next();
                    var radial = reader.NextStops();
                    _resources[radialId] = SKShader.CreateRadialGradient(center, radius, radial.Colors, radial.Positions, radialMode);
                    break;

                case DrawCommand.DropShadow:
                    _resources[(int)reader.Next()] = SKImageFilter.CreateDropShadow(
                        reader.Next(), reader.Next(), reader.Next(), reader.Next(), reader.NextColor());
                    break;

                case DrawCommand.Blur:
                    _resources[(int)reader.Next()] = SKImageFilter.CreateBlur(reader.Next(), reader.Next());
                    break;

                case DrawCommand.MergeFilters:
                    var mergeId = (int)reader.Next();
                    var filters = new SKImageFilter[(int)reader.Next()];
                    for (var i = 0; i < filters.Length; i++) filters[i] = GetResource<SKImageFilter>(reader.Next())!;
                    _resources[mergeId] = SKImageFilter.CreateMerge(filters);
                    break;

                case DrawCommand.Dash:
                    var (dashId, phase) = ((int)reader.Next(), reader.Next());
                    _resources[dashId] = SKPathEffect.CreateDash(reader.Next((int)reader.Next()).ToArray(), phase);
                    break;

                case DrawCommand.RoundCorners:
                    _resources[(int)reader.Next()] = SKPathEffect.CreateCorner(reader.Next());
                    break;

                case DrawCommand.Path:
                    _resources[(int)reader.Next()] = GetPath(reader.Next((int)reader.Next()));
                    break;

                case DrawCommand.Font:
                    var (fontId, weight, slant, size) = ((int)reader.Next(), (int)reader.Next(), (int)reader.Next(), reader.Next());
                    var family = string.Concat(reader.Next((int)reader.Next()).ToArray().Select(x => (char)x));
                    _resources[fontId] = texts.GetFont(family, weight, slant, size);
                    break;

                case DrawCommand.Paint:
                    _paint.Style = reader.Next() == 1 ? SKPaintStyle.Stroke : SKPaintStyle.Fill;
                    _paint.Color = reader.NextColor();
                    _paint.StrokeWidth = reader.Next();
                    _paint.StrokeCap = (SKStrokeCap)reader.Next();
                    _paint.StrokeJoin = (SKStrokeJoin)reader.Next();
                    _paint.StrokeMiter = reader.Next();
                    _paint.IsAntialias = reader.Next() == 1;
                    _paint.Shader = GetResource<SKShader>(reader.Next());
                    _paint.ImageFilter = GetResource<SKImageFilter>(reader.Next());
                    _paint.PathEffect = GetResource<SKPathEffect>(reader.Next());

                    // the opacity of a gradient is the alpha of the color. Skia can do it with the color alone, but this is
                    // what the SkiaSharp backend does, and the tests compare each pixel.
                    _paint.ColorFilter?.Dispose();
                    _paint.ColorFilter = _paint.Shader is null || _paint.Color.Alpha == 255
                        ? null
                        : SKColorFilter.CreateBlendMode(SKColors.White.WithAlpha(_paint.Color.Alpha), SKBlendMode.DstIn);
                    if (_paint.Shader is not null) _paint.Color = SKColors.Black;
                    break;

                case DrawCommand.Rectangle:
                    canvas.DrawRect(reader.NextRectangle(), _paint);
                    break;

                case DrawCommand.RoundedRectangle:
                    canvas.DrawRoundRect(reader.NextRectangle(), reader.Next(), reader.Next(), _paint);
                    break;

                case DrawCommand.Oval:
                    canvas.DrawOval(reader.NextRectangle(), _paint);
                    break;

                case DrawCommand.Circle:
                    canvas.DrawCircle(reader.Next(), reader.Next(), reader.Next(), _paint);
                    break;

                case DrawCommand.Line:
                    canvas.DrawLine(reader.Next(), reader.Next(), reader.Next(), reader.Next(), _paint);
                    break;

                case DrawCommand.DrawPath:
                    var path = GetResource<SKPath>(reader.Next())!;
                    var scale = SKMatrix.CreateScaleTranslation(reader.Next(), reader.Next(), reader.Next(), reader.Next());
                    if (scale.IsIdentity)
                    {
                        canvas.DrawPath(path, _paint);
                        break;
                    }

                    using (var scaled = new SKPath())
                    {
                        path.Transform(scale, scaled);
                        canvas.DrawPath(scaled, _paint);
                    }
                    break;

                case DrawCommand.Text:
                    var font = GetResource<SKFont>(reader.Next())!;
                    var (position, isRightToLeft) = (reader.NextPoint(), reader.Next() == 1);
                    var text = new StringBuilder();
                    for (var i = (int)reader.Next(); i > 0; i--)
                    {
                        _ = text.Append(new Rune((int)reader.Next()));
                        _ = reader.Next(); // its width, HarfBuzz places the characters here
                    }
                    texts.Draw(canvas, text.ToString(), position, font, isRightToLeft, _paint);
                    break;

                default:
                    throw new NotSupportedException($"Unknown command {command}.");
            }
        }

        // the ids are only valid in this frame
        (_paint.Shader, _paint.ImageFilter, _paint.PathEffect) = (null, null, null);
        foreach (var resource in _resources.Values) resource.Dispose();
        _resources.Clear();
    }

    /// <inheritdoc/>
    public void Dispose() => _paint.Dispose();

    private T? GetResource<T>(float id) where T : SKObject => id < 0 ? null : (T)_resources[(int)id];

    private static SKPath GetPath(ReadOnlySpan<float> numbers)
    {
        var path = new SKPath();
        var reader = new Reader(numbers);

        while (!reader.IsEnd)
        {
            var step = (PathCommand)reader.Next();

            switch (step)
            {
                case PathCommand.MoveTo: path.MoveTo(reader.NextPoint()); break;
                case PathCommand.LineTo: path.LineTo(reader.NextPoint()); break;
                case PathCommand.QuadTo: path.QuadTo(reader.NextPoint(), reader.NextPoint()); break;
                case PathCommand.CubicTo: path.CubicTo(reader.NextPoint(), reader.NextPoint(), reader.NextPoint()); break;
                case PathCommand.Arc: path.ArcTo(reader.NextRectangle(), reader.Next(), reader.Next(), false); break;
                case PathCommand.ArcToTangent: path.ArcTo(reader.NextPoint(), reader.NextPoint(), reader.Next()); break;
                case PathCommand.Close: path.Close(); break;
                default: throw new NotSupportedException($"Unknown step {step}.");
            }
        }

        return path;
    }

    private ref struct Reader(ReadOnlySpan<float> frame)
    {
        private readonly ReadOnlySpan<float> _frame = frame;
        private int _position;

        public readonly bool IsEnd => _position >= _frame.Length;

        public float Next() => _frame[_position++];

        public ReadOnlySpan<float> Next(int count) => _frame[_position..(_position += count)];

        public SKPoint NextPoint() => new(Next(), Next());

        public (SKColor[] Colors, float[] Positions) NextStops()
        {
            var count = (int)Next();
            var (colors, positions) = (new SKColor[count], new float[count]);
            for (var i = 0; i < count; i++) (colors[i], positions[i]) = (NextColor(), Next());
            return (colors, positions);
        }

        public SKRect NextRectangle() => new(Next(), Next(), Next(), Next());

        public SKColor NextColor() => new((byte)Next(), (byte)Next(), (byte)Next(), (byte)Next());
    }
}
