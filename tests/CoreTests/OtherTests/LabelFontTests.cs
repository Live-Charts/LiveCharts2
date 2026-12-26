using LiveChartsCore.SkiaSharpView.Drawing.Geometries;
using LiveChartsCore.SkiaSharpView.Painting;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SkiaSharp;

namespace CoreTests.OtherTests;

[TestClass]
public class LabelFontTests
{
    // A paint keeps one font and every label drawn with it shares that font. A text the
    // typeface cannot draw needs a fallback typeface, set on a copy of the font. A font the
    // paint already replaced (another label asked for another size) can still be in use by a
    // label in another thread, so it must be copied too, never changed.
    [TestMethod]
    public void FallbackCopiesAFontThePaintReplaced()
    {
        var paint = new SolidColorPaint(SKColors.Black);
        var small = new LabelGeometry { Text = "a", Paint = paint, TextSize = 12 };
        var large = new LabelGeometry { Text = "a", Paint = paint, TextSize = 20 };

        small.PeekPaintInfo(out var skPaint, out var smallFont); // the paint keeps a 12px font
        large.PeekPaintInfo(out _, out var largeFont);           // and replaces it with a 20px one

        Assert.AreNotSame(smallFont, largeFont, "sanity: a new size makes the paint keep a new font.");
        Assert.AreNotSame(smallFont, small.GetOwnFont(skPaint, smallFont));
        Assert.AreNotSame(largeFont, large.GetOwnFont(skPaint, largeFont));
    }

    // The shapers were kept by family name only, so every weight of a family was measured, and its glyphs placed,
    // with the first weight the application used: a bold text was too tight, or a normal one too wide.
    [TestMethod]
    public void EachWeightOfAFamilyHasItsOwnWidth()
    {
        const string family = "Arial";
        const string text = "Chrome and Edge";

        var normal = SKTypeface.FromFamilyName(family, SKFontStyle.Normal);
        var bold = SKTypeface.FromFamilyName(family, SKFontStyle.Bold);

        var normalWidth = ShapedWidth(normal);
        var boldWidth = ShapedWidth(bold);
        if (normal.FamilyName != bold.FamilyName || boldWidth - normalWidth < 1)
            Assert.Inconclusive($"this machine has no bold typeface for {family}.");

        // in both orders: the first typeface is not special
        Assert.AreEqual(normalWidth, LabelWidth(normal), 0.5f);
        Assert.AreEqual(boldWidth, LabelWidth(bold), 0.5f);
        Assert.AreEqual(normalWidth, LabelWidth(normal), 0.5f);

        static float LabelWidth(SKTypeface typeface) =>
            new LabelGeometry
            {
                Text = text,
                TextSize = 40,
                Paint = new SolidColorPaint(SKColors.Black) { SKTypeface = typeface }
            }
            .Measure().Width;

        static float ShapedWidth(SKTypeface typeface)
        {
            using var paint = new SKPaint();
#pragma warning disable CS0618 // Type or member is obsolete, this is the api that exists in all the supported versions
            paint.Typeface = typeface;
            paint.TextSize = 40;
            return paint.MeasureText(text);
#pragma warning restore CS0618
        }
    }
}
