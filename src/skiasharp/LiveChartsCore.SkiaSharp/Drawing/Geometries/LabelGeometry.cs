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
using LiveChartsCore.Drawing;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;
using static LiveChartsCore.SkiaSharpView.Drawing.DrawingTextExtensions;

namespace LiveChartsCore.SkiaSharpView.Drawing.Geometries;

/// <inheritdoc cref="BaseLabelGeometry" />
public class LabelGeometry : BaseLabelGeometry, IDrawnElement<SkiaSharpDrawingContext>
{
    private (string Text, float Size, Padding Padding, float MaxWidth) _previousKey = (string.Empty, 0, new(), 0);
    private SKPaint? _previousPaint;
    private BlobArray _activeBlobs = BlobArray.Empty();

    internal BlobArray BlobArray
    {
        get
        {
            // Only the paint identity matters for the cache check — building the SKFont
            // (PeekPaintInfo) on every access wasted an allocation on the cache-hit path,
            // and label getters are hit per-frame for every axis/legend/data label.
            //
            // Do NOT call UpdateSkiaPaint here — DrawingTextExtensions.DrawLabel calls
            // PeekPaintInfo earlier in the same frame to set up the SKPaint (including the
            // font-builder's text-specific properties like IsAntialias / LcdRenderText).
            // Calling UpdateSkiaPaint inside this getter would clobber those settings on
            // the cache-hit path (see PR #2256 review thread). Read the cached _skiaPaint
            // reference directly — the cache-miss path below runs AsBlobArray which calls
            // PeekPaintInfo and handles initial setup.
            var lvcPaint = PeekPaintCore();
            var skPaint = lvcPaint._skiaPaint;

            var changed =                                  // changed if:
                skPaint is null ||                         //   - never set up yet (first access; force cache miss)
                _previousKey != BuildBlobKey() ||          //   - the key changed, structural equality between previous and current
                _previousPaint != skPaint;                 //   - the paint changed, otherwise we will be using disposed resources

            if (!changed)
                return _activeBlobs;

            DisposeActiveBlobs();

            // an empty text is cached like any other text, so the blobs of the previous text are not drawn or measured
            _activeBlobs = string.IsNullOrEmpty(Text) ? BlobArray.Empty() : this.AsBlobArray();
            _previousKey = BuildBlobKey();
            _previousPaint = lvcPaint._skiaPaint;          // non-null after AsBlobArray ran (may stay null for an empty text)

            return _activeBlobs;
        }
    }

    /// <inheritdoc cref="IDrawnElement{TDrawingContext}.Draw(TDrawingContext)" />
    public virtual void Draw(SkiaSharpDrawingContext context) =>
        context.Canvas.DrawLabel(this, Opacity * context.ActiveOpacity);

    /// <inheritdoc cref="DrawnGeometry.Measure()" />
    public override LvcSize Measure()
    {
        return Paint is null
            ? throw new Exception(
                $"A paint is required to measure a label, please set the {nameof(Paint)} " +
                $"property with the paint that is drawing the label.")
            : IsMeasureOnly
                ? (string.IsNullOrEmpty(Text) ? new LvcSize() : this.MeasureText()).GetRotatedSize(RotateTransform)
                : BlobArray.Size.GetRotatedSize(RotateTransform);
    }

    internal void PeekPaintInfo(out SKPaint skPaint, out SKFont font)
    {
        var lvcSkiaPaint = PeekPaintCore();
        skPaint = lvcSkiaPaint.UpdateSkiaPaint(null, null);

        font = lvcSkiaPaint.GetFont(skPaint, TextSize);
    }

    // a font this label can change: the fallback typeface of a text is set on it
    internal SKFont GetOwnFont(SKPaint skPaint, SKFont font)
    {
        var lvcSkiaPaint = PeekPaintCore();
        return lvcSkiaPaint.IsSharedFont(font)
            ? lvcSkiaPaint._fontBuilder(skPaint, lvcSkiaPaint.GetSKTypeface(), TextSize)
            : font;
    }

    private SkiaPaint PeekPaintCore() =>
        (SkiaPaint?)Paint ?? throw new Exception("A paint is required to measure a label.");

    private (string Text, float Size, Padding Padding, float MaxWidth) BuildBlobKey() =>
        (Text, TextSize, Padding, MaxWidth);

    private void DisposeActiveBlobs()
    {
        foreach (var positionedBlob in _activeBlobs.Blobs)
        {
            if (positionedBlob == s_newLine)
                continue;

            positionedBlob.Blob.Dispose();
        }
    }

    internal override void OnDisposed()
    {
        DisposeActiveBlobs();

        // its not the job of the label geometry to dispose the paint,
        // but lets clean the reference to the paint.
        _previousPaint = null;

        base.OnDisposed();
    }
}
