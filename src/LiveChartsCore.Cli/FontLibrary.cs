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


using SkiaSharp;

namespace LiveChartsCore.Cli;

/// <summary>
/// The fonts that are not inside the tool: the files of the option --font, and then the ones of the machine. On Linux this class
/// finds the files, because the SkiaSharp of the tool does not use fontconfig, a server can be without it.
/// </summary>
public sealed class FontLibrary
{
    private readonly Dictionary<string, SKTypeface?> _open = [];
    private readonly List<string> _given = [];
    private string[]? _ofTheMachine;

    private string[] OfTheMachine => _ofTheMachine ??= FindFilesOfTheMachine();

    /// <summary>Adds a font.</summary>
    /// <param name="path">A file, or a folder with files.</param>
    public void Add(string path)
    {
        if (Directory.Exists(path)) _given.AddRange(GetFiles(path));
        else if (File.Exists(path)) _given.Add(path);
        else throw new ArgumentException($"there is no \"{path}\" font");
    }

    /// <summary>Finds the font of a family with the nearest weight and slant, null when there is no such family.</summary>
    /// <param name="family">The family.</param>
    /// <param name="weight">The weight.</param>
    /// <param name="slant">The slant.</param>
    public SKTypeface? Find(string family, int weight, int slant)
    {
        if (GetNearest(_given) is { } given) return given;

        if (!OperatingSystem.IsLinux())
        {
            var found = SKTypeface.FromFamilyName(family, weight, (int)SKFontStyleWidth.Normal, (SKFontStyleSlant)slant);
            return found is not null && IsFamily(found) ? found : null;
        }

        // most of the files have the name of their family, the others are opened only when there is none
        var name = family.Replace(" ", string.Empty);
        return GetNearest(OfTheMachine.Where(x => Path.GetFileName(x).Contains(name, StringComparison.OrdinalIgnoreCase)))
            ?? GetNearest(OfTheMachine);

        SKTypeface? GetNearest(IEnumerable<string> files) => files
            .Select(Open)
            .Where(x => x is not null && IsFamily(x))
            .MinBy(x =>
                Math.Abs(x!.FontWeight - weight) +
                Math.Abs(x.FontWidth - (int)SKFontStyleWidth.Normal) * 100 +
                (x.IsItalic == (slant != 0) ? 0 : 1000));

        bool IsFamily(SKTypeface x) => string.Equals(x.FamilyName, family, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Finds a family that has a character, null when there is none.</summary>
    /// <param name="character">The character, a unicode code point.</param>
    public string? FindFamily(int character)
    {
        return FindIn(_given) ??
            (OperatingSystem.IsLinux() ? FindIn(OfTheMachine) : FindInTheSystem());

        // macOS has a font with a box for each character
        string? FindInTheSystem() =>
            SKFontManager.Default.MatchCharacter(character) is { FamilyName: not ".LastResort" } x ? x.FamilyName : null;

        string? FindIn(IEnumerable<string> files) =>
            files.Select(Open).FirstOrDefault(x => x is not null && x.ContainsGlyph(character))?.FamilyName;
    }

    // null when it is not a font
    private SKTypeface? Open(string file)
    {
        if (!_open.TryGetValue(file, out var typeface)) _open[file] = typeface = SKTypeface.FromFile(file);
        return typeface;
    }

    private static string[] FindFilesOfTheMachine()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        string[] folders =
            ["/usr/share/fonts", "/usr/local/share/fonts", Path.Combine(home, ".fonts"), Path.Combine(home, ".local/share/fonts")];

        return [.. folders.Where(Directory.Exists).SelectMany(GetFiles).OrderBy(GetOrder).ThenBy(x => x, StringComparer.Ordinal)];
    }

    private static IEnumerable<string> GetFiles(string folder) => Directory
        .EnumerateFiles(folder, "*", new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true })
        .Where(x => Path.GetExtension(x).ToLowerInvariant() is ".ttf" or ".otf" or ".ttc")
        .Order(StringComparer.Ordinal);

    // the ones that look like Open Sans go first
    private static int GetOrder(string file)
    {
        var name = Path.GetFileName(file);

        return Has("emoji") || Has("symbol") ? 4 : Has("mono") ? 3 : Has("NotoSans") ? 0 : Has("sans") ? 1 : 2;

        bool Has(string text) => name.Contains(text, StringComparison.OrdinalIgnoreCase);
    }
}
