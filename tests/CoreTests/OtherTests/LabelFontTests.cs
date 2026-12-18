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
}
