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

using System.Numerics;
using System.Runtime.InteropServices;
using LiveChartsCore.Drawing;
using LiveChartsCore.DrawCommands.Painting;
using LiveChartsCore.DrawCommands.Painting.Effects;
using LiveChartsCore.DrawCommands.Painting.ImageFilters;

namespace LiveChartsCore.DrawCommands.Drawing;

/// <summary>
/// Writes the commands of a frame, see <see cref="DrawCommand"/>.
/// </summary>
public sealed class CommandsWriter
{
    /// <summary>The version of the format, it changes when a painter must change.</summary>
    public const int Version = 1;

    // what this frame already defined
    private readonly Dictionary<object, int> _ids = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<CommandsPath, (int Id, int Version)> _paths = [];
    private readonly Dictionary<LabelFont, int> _fonts = [];
    private readonly Stack<(Matrix3x2 Transform, LvcRectangle Clip)> _saved = [];
    private Matrix3x2 _transform;
    private LvcRectangle _clip;
    private float[] _data = new float[1024];
    private DrawStyle? _lastStyle;
    private int _nextId;
    private int _pathStart;

    /// <summary>Gets the count of numbers in the frame.</summary>
    public int Count { get; private set; }

    /// <summary>Gets the frame, it is valid until the next one starts.</summary>
    public ReadOnlySpan<float> Frame => _data.AsSpan(0, Count);

    /// <summary>Starts a new frame.</summary>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    public void Begin(float width, float height)
    {
        Count = 0;
        _ids.Clear();
        _paths.Clear();
        _fonts.Clear();
        _saved.Clear();
        _transform = Matrix3x2.Identity;
        _clip = new(new(0, 0), new(width, height));
        _lastStyle = null;
        _nextId = 0;
        Write(DrawCommand.Begin, Version, width, height);
    }

    /// <summary>Saves the transform and the clip.</summary>
    public void Save()
    {
        _saved.Push((_transform, _clip));
        Write(DrawCommand.Save);
    }

    /// <summary>Goes back to the last saved transform and clip.</summary>
    public void Restore()
    {
        (_transform, _clip) = _saved.Pop();
        Write(DrawCommand.Restore);
    }

    /// <summary>Transforms what follows.</summary>
    /// <param name="m">The matrix.</param>
    public void Transform(in Matrix3x2 m)
    {
        _transform = m * _transform;
        Write(DrawCommand.Transform, m.M11, m.M12, m.M21, m.M22, m.M31, m.M32);
    }

    /// <summary>Clips what follows.</summary>
    /// <param name="clip">The rectangle.</param>
    public void Clip(LvcRectangle clip)
    {
        // whole pixels, inside the current one
        var (l, t, r, b) = GetBounds(_transform, clip.X, clip.Y, clip.X + clip.Width, clip.Y + clip.Height);
        l = Math.Max(Round(l), _clip.X);
        t = Math.Max(Round(t), _clip.Y);
        r = Math.Min(Round(r), _clip.X + _clip.Width);
        b = Math.Min(Round(b), _clip.Y + _clip.Height);
        _clip = l < r && t < b ? new(new(l, t), new(r - l, b - t)) : LvcRectangle.Empty;

        Write(DrawCommand.Clip, clip.X, clip.Y, clip.X + clip.Width, clip.Y + clip.Height);

        static float Round(float x) => MathF.Floor(x + 0.5f);
    }

    /// <summary>
    /// Gets the area that can be drawn in the coordinates of the current transform, it is the area of a gradient.
    /// </summary>
    public LvcRectangle GetClip()
    {
        if (_clip.Width <= 0 || !Matrix3x2.Invert(_transform, out var inverse)) return LvcRectangle.Empty;

        // one pixel more, for the smooth edges
        var (l, t, r, b) = GetBounds(
            inverse, _clip.X - 1, _clip.Y - 1, _clip.X + _clip.Width + 1, _clip.Y + _clip.Height + 1);

        return new(new(l, t), new(r - l, b - t));
    }

    /// <summary>Clears the frame.</summary>
    /// <param name="color">The color.</param>
    public void Clear(LvcColor color) => Write(DrawCommand.Clear, color.R, color.G, color.B, color.A);

    /// <summary>Sets the paint of the next shapes, nothing is written when it is the current one.</summary>
    /// <param name="style">The paint.</param>
    public void UsePaint(in DrawStyle style)
    {
        if (_lastStyle == style) return;
        _lastStyle = style;

        var gradient = style.Gradient is null ? -1 : GetId(style.Gradient);
        var filter = style.ImageFilter is null ? -1 : GetId(style.ImageFilter);
        var effect = style.PathEffect is null ? -1 : GetId(style.PathEffect);

        var c = style.Color;
        Write(
            DrawCommand.Paint, style.IsStroke ? 1 : 0, c.R, c.G, c.B, c.A, style.StrokeThickness, (int)style.StrokeCap,
            (int)style.StrokeJoin, style.StrokeMiter, style.IsAntialias ? 1 : 0, gradient, filter, effect);
    }

    /// <summary>Gets the id of a filter in this frame.</summary>
    /// <param name="filter">The filter.</param>
    public int GetId(ImageFilter filter) => _ids.TryGetValue(filter, out var id) ? id : _ids[filter] = filter.Write(this);

    /// <summary>Gets the id of an effect in this frame.</summary>
    /// <param name="effect">The effect.</param>
    public int GetId(PathEffect effect) => _ids.TryGetValue(effect, out var id) ? id : _ids[effect] = effect.Write(this);

    /// <summary>Defines a shadow and returns its id.</summary>
    public int DropShadow(float x, float y, float blurX, float blurY, LvcColor color)
    {
        Write(DrawCommand.DropShadow, _nextId, x, y, blurX, blurY, color.R, color.G, color.B, color.A);
        return _nextId++;
    }

    /// <summary>Defines a blur and returns its id.</summary>
    public int Blur(float blurX, float blurY)
    {
        Write(DrawCommand.Blur, _nextId, blurX, blurY);
        return _nextId++;
    }

    /// <summary>Defines a filter made of others and returns its id.</summary>
    /// <param name="ids">The ids of the filters.</param>
    public int MergeFilters(params ReadOnlySpan<int> ids)
    {
        Write(DrawCommand.MergeFilters, _nextId, ids.Length);
        foreach (var id in ids) Write(id);
        return _nextId++;
    }

    /// <summary>Defines the dashes of an outline and returns its id.</summary>
    /// <param name="lengths">The lengths of the lines and the spaces.</param>
    /// <param name="phase">Where they start.</param>
    public int Dash(ReadOnlySpan<float> lengths, float phase)
    {
        Write(DrawCommand.Dash, _nextId, phase, lengths.Length);
        Write(lengths);
        return _nextId++;
    }

    /// <summary>Defines an effect that rounds the corners of a path, and returns its id.</summary>
    public int RoundCorners(float radius)
    {
        Write(DrawCommand.RoundCorners, _nextId, radius);
        return _nextId++;
    }

    /// <summary>Draws a rectangle.</summary>
    public void Rectangle(float x, float y, float width, float height) =>
        Write(DrawCommand.Rectangle, x, y, x + width, y + height);

    /// <summary>Draws a rounded rectangle.</summary>
    public void RoundedRectangle(float x, float y, float width, float height, LvcPoint radius) =>
        Write(DrawCommand.RoundedRectangle, x, y, x + width, y + height, radius.X, radius.Y);

    /// <summary>Draws an ellipse.</summary>
    public void Oval(float x, float y, float width, float height) =>
        Write(DrawCommand.Oval, x, y, x + width, y + height);

    /// <summary>Draws a circle.</summary>
    public void Circle(float centerX, float centerY, float radius) => Write(DrawCommand.Circle, centerX, centerY, radius);

    /// <summary>Draws a line.</summary>
    public void Line(float x0, float y0, float x1, float y1) => Write(DrawCommand.Line, x0, y0, x1, y1);

    /// <summary>Starts a path that lives in this frame, the next steps belong to it until <see cref="EndPath"/>.</summary>
    public void BeginPath()
    {
        _pathStart = Count;
        Write(DrawCommand.Path, _nextId++, 0);
    }

    /// <summary>Starts a shape of the path at a point.</summary>
    public void MoveTo(float x, float y) => Write(PathCommand.MoveTo, x, y);

    /// <summary>Adds a line to the path.</summary>
    public void LineTo(float x, float y) => Write(PathCommand.LineTo, x, y);

    /// <summary>Adds a cubic bezier to the path.</summary>
    public void CubicTo(float x1, float y1, float x2, float y2, float x, float y) =>
        Write(PathCommand.CubicTo, x1, y1, x2, y2, x, y);

    /// <summary>Adds an arc of an ellipse to the path, the angles are in degrees.</summary>
    public void Arc(float x, float y, float width, float height, float startAngle, float sweepAngle) =>
        Write(PathCommand.Arc, x, y, x + width, y + height, startAngle, sweepAngle);

    /// <summary>Adds a round corner to the path.</summary>
    /// <param name="cornerX">The x coordinate of the corner.</param>
    /// <param name="cornerY">The y coordinate of the corner.</param>
    /// <param name="x">The x coordinate of a point after the corner.</param>
    /// <param name="y">The y coordinate of a point after the corner.</param>
    /// <param name="radius">The radius.</param>
    public void ArcToTangent(float cornerX, float cornerY, float x, float y, float radius) =>
        Write(PathCommand.ArcToTangent, cornerX, cornerY, x, y, radius);

    /// <summary>Closes the shape of the path.</summary>
    public void Close() => Write(PathCommand.Close);

    /// <summary>Ends the path.</summary>
    public void EndPath() => _data[_pathStart + 2] = Count - _pathStart - 3;

    /// <summary>Draws the last path that ended.</summary>
    public void DrawPath() => Write(DrawCommand.DrawPath, _data[_pathStart + 1], 1, 1, 0, 0);

    /// <summary>
    /// Draws a path that is kept between frames, scaled and then moved, its outline keeps its thickness. Set the paint before.
    /// </summary>
    /// <param name="path">The path.</param>
    /// <param name="scaleX">The scale of its width.</param>
    /// <param name="scaleY">The scale of its height.</param>
    /// <param name="x">The movement in x.</param>
    /// <param name="y">The movement in y.</param>
    public void DrawPath(CommandsPath path, float scaleX = 1, float scaleY = 1, float x = 0, float y = 0) =>
        Write(DrawCommand.DrawPath, GetId(path), scaleX, scaleY, x, y);

    /// <summary>Draws a word, or a text in one line.</summary>
    /// <param name="text">The text.</param>
    /// <param name="x">The x coordinate of the left side.</param>
    /// <param name="y">The y coordinate of the baseline.</param>
    /// <param name="font">The font.</param>
    /// <param name="advances">The width of each character, see <see cref="ITextMeasurer.GetAdvances"/>.</param>
    /// <param name="isRightToLeft">Whether the text is written from right to left.</param>
    public void Text(string text, float x, float y, in LabelFont font, int[] advances, bool isRightToLeft = false)
    {
        var fontId = GetId(font);
        Write(DrawCommand.Text, fontId, x, y, isRightToLeft ? 1 : 0, advances.Length);

        var scale = font.Size / LabelFont.AdvancesSize;
        var i = 0;
        foreach (var rune in text.EnumerateRunes()) Write(rune.Value, advances[i++] * scale);
    }

    private int GetId(in LabelFont font)
    {
        if (_fonts.TryGetValue(font, out var id)) return id;

        Write(DrawCommand.Font, _nextId, font.Weight, font.Slant, font.Size, font.Family.Length);
        foreach (var character in font.Family) Write(character);
        return _fonts[font] = _nextId++;
    }

    private int GetId(CommandsPath path)
    {
        if (_paths.TryGetValue(path, out var known) && known.Version == path.Version) return known.Id;

        var numbers = CollectionsMarshal.AsSpan(path.Numbers);
        Write(DrawCommand.Path, _nextId, numbers.Length);
        Write(numbers);
        _paths[path] = (_nextId, path.Version);
        return _nextId++;
    }

    private int GetId(Gradient gradient)
    {
        if (_ids.TryGetValue(gradient, out var id)) return id;
        id = _ids[gradient] = _nextId++;

        var (start, end, colors, tile) = (gradient.Start, gradient.End, gradient.Colors, (int)gradient.TileMode);
        if (gradient.Radius is { } radius) Write(DrawCommand.RadialGradient, id, start.X, start.Y, radius, tile, colors.Length);
        else Write(DrawCommand.LinearGradient, id, start.X, start.Y, end.X, end.Y, tile, colors.Length);

        for (var i = 0; i < colors.Length; i++)
        {
            var (color, positions) = (colors[i], gradient.Positions);
            Write(color.R, color.G, color.B, color.A, positions is null ? i / (colors.Length - 1f) : positions[i]);
        }

        return id;
    }

    private static (float Left, float Top, float Right, float Bottom) GetBounds(
        in Matrix3x2 m, float left, float top, float right, float bottom)
    {
        var a = Vector2.Transform(new(left, top), m);
        var b = Vector2.Transform(new(right, top), m);
        var c = Vector2.Transform(new(right, bottom), m);
        var d = Vector2.Transform(new(left, bottom), m);
        var min = Vector2.Min(Vector2.Min(a, b), Vector2.Min(c, d));
        var max = Vector2.Max(Vector2.Max(a, b), Vector2.Max(c, d));

        return (min.X, min.Y, max.X, max.Y);
    }

    private void Write(DrawCommand command, params ReadOnlySpan<float> arguments)
    {
        Write((float)command);
        Write(arguments);
    }

    private void Write(PathCommand command, params ReadOnlySpan<float> arguments)
    {
        Write((float)command);
        Write(arguments);
    }

    private void Write(params ReadOnlySpan<float> numbers)
    {
        var count = Count + numbers.Length;
        if (count > _data.Length) Array.Resize(ref _data, Math.Max(_data.Length * 2, count));

        numbers.CopyTo(_data.AsSpan(Count));
        Count = count;
    }
}
