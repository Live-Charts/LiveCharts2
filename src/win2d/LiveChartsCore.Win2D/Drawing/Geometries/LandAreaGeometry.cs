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
using LiveChartsCore.Drawing.Segments;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Geometry;

namespace LiveChartsCore.Win2D.Drawing.Geometries;

/// <summary>
/// Defines a land area geometry with cached path rendering for smooth zoom/pan.
/// Re-implements the draw interface to bypass per-frame path rebuilding: the outline is a
/// <see cref="LandPath"/>, turned into a Direct2D geometry only when it changes, zoom and pan
/// are a transform of the drawing session.
/// </summary>
public class LandAreaGeometry : VectorGeometry, IDrawnElement<Win2DDrawingContext>
{
    private LandPath? _basePath;
    private bool _pathDirty = true;
    private CanvasGeometry? _geometry;
    private CanvasDevice? _geometryDevice;
    private int _geometryVersion;

    /// <summary>
    /// Gets or sets the shared viewport transform applied during rendering.
    /// </summary>
    public MapViewportTransform? ViewportTransform { get; set; }

    /// <summary>
    /// Marks the cached path as dirty, forcing a rebuild on the next draw.
    /// Call this after modifying the Commands collection.
    /// </summary>
    public void MarkPathDirty()
    {
        _pathDirty = true;
    }

    /// <summary>
    /// Sets a pre-built base path directly, bypassing the Commands-based path building.
    /// Used for combined geometries where multiple sub-paths need proper MoveTo calls.
    /// </summary>
    /// <param name="path">The pre-built path.</param>
    public void SetBasePath(LandPath path)
    {
        _basePath = path;
        _pathDirty = false;
    }

    /// <summary>
    /// Returns the cached base path, reset and ready for in-place rebuild.
    /// Caller populates with MoveTo/LineTo. Hot path for animated projections
    /// (orthographic rotation).
    /// </summary>
    public LandPath GetOrResetBasePath()
    {
        _basePath ??= new LandPath();
        _basePath.Reset();
        _pathDirty = false;
        return _basePath;
    }

    /// <summary>
    /// Draws the land area using the cached geometry, zoom and pan transform the drawing session.
    /// </summary>
    void IDrawnElement<Win2DDrawingContext>.Draw(Win2DDrawingContext context)
    {
        if (_basePath is null && Commands.Count == 0) return;

        // Rebuild base path only when geometry data changes (map load, resize)
        if (_pathDirty || _basePath is null)
        {
            _basePath ??= new LandPath();
            _basePath.Reset();

            var isFirst = true;
            foreach (var segment in Commands)
            {
                if (isFirst)
                {
                    _basePath.MoveTo(segment.Xi, segment.Yi);
                    isFirst = false;
                }
                _basePath.LineTo(segment.Xi, segment.Yi);
            }

            _pathDirty = false;
        }

        if (_basePath.IsEmpty) return;

        var session = context.DrawingSession;
        var device = session.Device;

        if (_geometry is null || _geometryVersion != _basePath.Version || !ReferenceEquals(_geometryDevice, device))
        {
            _geometry?.Dispose();
            _geometry = _basePath.ToGeometry(device);
            _geometryDevice = device;
            _geometryVersion = _basePath.Version;
        }

        var vt = ViewportTransform;
        if (vt is not null && vt.IsActive)
        {
            var original = session.Transform;
            session.Transform = vt.GetMatrix() * original;
            context.DrawGeometry(_geometry);
            session.Transform = original;
        }
        else
        {
            context.DrawGeometry(_geometry);
        }
    }

    /// <inheritdoc cref="VectorGeometry.OnDrawSegment(Win2DDrawingContext, PathWriter, Segment)"/>
    protected override void OnDrawSegment(Win2DDrawingContext context, PathWriter path, Segment segment) =>
        path.LineTo(segment.Xi, segment.Yi);

    /// <inheritdoc cref="VectorGeometry.OnOpen(Win2DDrawingContext, PathWriter, Segment)"/>
    protected override void OnOpen(Win2DDrawingContext context, PathWriter path, Segment segment) =>
        path.MoveTo(segment.Xi, segment.Yi);

    /// <inheritdoc cref="VectorGeometry.OnClose(Win2DDrawingContext, PathWriter, Segment)"/>
    protected override void OnClose(Win2DDrawingContext context, PathWriter path, Segment segment)
    { }

    /// <summary>
    /// Determines whether the specified point is inside this land polygon.
    /// </summary>
    public override bool ContainsPoint(float x, float y)
    {
        var vt = ViewportTransform;
        if (vt is not null && vt.IsActive)
            (x, y) = vt.InverseTransform(x, y);

        if (_basePath is not null && !_pathDirty)
            return _basePath.Contains(x, y);

        if (Commands.Count == 0) return false;

        var path = new LandPath();
        var isFirst = true;

        foreach (var segment in Commands)
        {
            if (isFirst)
            {
                path.MoveTo(segment.Xi, segment.Yi);
                isFirst = false;
            }
            path.LineTo(segment.Xi, segment.Yi);
        }

        path.Close();
        return path.Contains(x, y);
    }
}
