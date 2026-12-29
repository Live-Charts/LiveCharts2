using LiveChartsCore.DrawCommands.Drawing;
using SkiaSharp;

namespace DrawCommandsTests;

/// <summary>
/// Paints a frame with SkiaSharp. It is an example of what a platform needs to draw the charts: it reads the numbers of
/// <see cref="DrawCommand"/> in order, and knows nothing about series or axes.
/// </summary>
public sealed class SkiaPainter : IDisposable
{
    private readonly SKPaint _paint = new();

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

                case DrawCommand.Paint:
                    _paint.Style = reader.Next() == 1 ? SKPaintStyle.Stroke : SKPaintStyle.Fill;
                    _paint.Color = reader.NextColor();
                    _paint.StrokeWidth = reader.Next();
                    _paint.StrokeCap = (SKStrokeCap)reader.Next();
                    _paint.StrokeJoin = (SKStrokeJoin)reader.Next();
                    _paint.StrokeMiter = reader.Next();
                    _paint.IsAntialias = reader.Next() == 1;
                    break;

                case DrawCommand.Rectangle:
                    canvas.DrawRect(reader.NextRectangle(), _paint);
                    break;

                case DrawCommand.RoundedRectangle:
                    canvas.DrawRoundRect(reader.NextRectangle(), reader.Next(), reader.Next(), _paint);
                    break;

                case DrawCommand.Circle:
                    canvas.DrawCircle(reader.Next(), reader.Next(), reader.Next(), _paint);
                    break;

                case DrawCommand.Line:
                    canvas.DrawLine(reader.Next(), reader.Next(), reader.Next(), reader.Next(), _paint);
                    break;

                default:
                    throw new NotSupportedException($"Unknown command {command}.");
            }
        }
    }

    public void Dispose() => _paint.Dispose();

    private ref struct Reader(ReadOnlySpan<float> frame)
    {
        private readonly ReadOnlySpan<float> _frame = frame;
        private int _position;

        public readonly bool IsEnd => _position >= _frame.Length;

        public float Next() => _frame[_position++];

        public SKRect NextRectangle() => new(Next(), Next(), Next(), Next());

        public SKColor NextColor() => new((byte)Next(), (byte)Next(), (byte)Next(), (byte)Next());
    }
}
