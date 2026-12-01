using LiveChartsCore.Drawing;

// Test-only: the SkiaSharp snapshot tests are compiled again against the Win2D backend (see the
// project file), they build their colors with SKColor and SKColors. These two types give those
// colors to the Win2D paints, which take an LvcColor. This is not part of the Win2D backend.

#pragma warning disable IDE0130 // Namespace does not match folder structure
namespace SkiaSharp;

public readonly struct SKColor(byte red, byte green, byte blue, byte alpha = 255)
{
    public byte Red { get; } = red;
    public byte Green { get; } = green;
    public byte Blue { get; } = blue;
    public byte Alpha { get; } = alpha;

    public SKColor(uint argb)
        : this((byte)(argb >> 16), (byte)(argb >> 8), (byte)argb, (byte)(argb >> 24)) { }

    public static SKColor Empty => new(0, 0, 0, 0);

    // an extension method in SkiaSharp (LiveChartsCore.SkiaSharpView), the tests call it on SKColor.
    public LvcColor AsLvcColor() => this;

    public SKColor WithAlpha(byte alpha) => new(Red, Green, Blue, alpha);

    public static SKColor Parse(string hex)
    {
        var c = LvcColor.Parse(hex);
        return new SKColor(c.R, c.G, c.B, c.A);
    }

    public static implicit operator LvcColor(SKColor c) => new(c.Red, c.Green, c.Blue, c.Alpha);
}

public static class SKColors
{
    public static SKColor Empty => new(0, 0, 0, 0);
    public static SKColor Transparent => new(255, 255, 255, 0);
    public static SKColor Black => new(0, 0, 0);
    public static SKColor White => new(255, 255, 255);
    public static SKColor Red => new(255, 0, 0);
    public static SKColor Green => new(0, 128, 0);
    public static SKColor Blue => new(0, 0, 255);
    public static SKColor Yellow => new(255, 255, 0);
    public static SKColor Gray => new(128, 128, 128);
    public static SKColor LightGray => new(211, 211, 211);
    public static SKColor DarkGray => new(169, 169, 169);
    public static SKColor Crimson => new(220, 20, 60);
    public static SKColor DarkRed => new(139, 0, 0);
    public static SKColor SeaGreen => new(46, 139, 87);
    public static SKColor RoyalBlue => new(65, 105, 225);
    public static SKColor LightSlateGray => new(119, 136, 153);
    public static SKColor SlateGray => new(112, 128, 144);
    public static SKColor Orange => new(255, 165, 0);
    public static SKColor Purple => new(128, 0, 128);
    public static SKColor CornflowerBlue => new(100, 149, 237);
    public static SKColor DodgerBlue => new(30, 144, 255);
    public static SKColor SkyBlue => new(135, 206, 235);
    public static SKColor Gold => new(255, 215, 0);
    public static SKColor Tomato => new(255, 99, 71);
    public static SKColor ForestGreen => new(34, 139, 34);
    public static SKColor LimeGreen => new(50, 205, 50);
    public static SKColor Navy => new(0, 0, 128);
    public static SKColor Teal => new(0, 128, 128);
    public static SKColor Violet => new(238, 130, 238);
    public static SKColor Pink => new(255, 192, 203);
    public static SKColor Brown => new(165, 42, 42);
    public static SKColor Silver => new(192, 192, 192);
    public static SKColor WhiteSmoke => new(245, 245, 245);
    public static SKColor Gainsboro => new(220, 220, 220);
}
