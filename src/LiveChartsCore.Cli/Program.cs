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


using System.Globalization;
using System.Text;
using LiveChartsCore.Cli;

const string help =
    """
    livecharts render <chart.json> [more.json ...] [options]

      -o, --output <file or folder>   the image, by default it is chart.png for chart.json, in the same folder; it is a folder
                                      when there are many charts; "-" writes the image to the standard output
      --size <width>x<height>         the size of the chart, 800x600 by default
      --scale <number>                the pixels of each unit, 1 by default, with 2 it has more detail
      --font <file or folder>         a font for the characters that Open Sans does not have, or for a "fontFamily" of the chart,
                                      it can be repeated; the fonts of the machine are also used

    "-" reads the JSON from the standard input:

      cat chart.json | livecharts render - -o chart.png
    """;

if (args.Length == 0 || args.Contains("--help") || args.Contains("-h"))
{
    Console.WriteLine(help);
    return 0;
}

try
{
    return Render(args);
}
catch (ArgumentException e)
{
    Console.Error.WriteLine($"{e.Message}\n\n{help}");
    return 2;
}

static int Render(string[] args)
{
    if (args[0] != "render") throw new ArgumentException($"\"{args[0]}\" is not a command, the only one is render");

    var inputs = new List<string>();
    string? output = null;
    var (width, height, scale) = (800, 600, 1f);

    for (var i = 1; i < args.Length; i++)
    {
        var option = args[i];

        switch (option)
        {
            case "-o" or "--output":
                output = GetValue();
                break;

            case "--font":
                ChartImage.Texts.Fonts.Add(GetValue());
                break;

            case "--size":
                var size = GetValue().Split('x');
                if (size.Length != 2 || !IsSize(size[0], out width) || !IsSize(size[1], out height))
                    throw new ArgumentException("--size is a width and a height, 800x600");
                break;

            case "--scale":
                if (!float.TryParse(GetValue(), NumberStyles.Float, CultureInfo.InvariantCulture, out scale) || scale is not (>= 0.1f and <= 10))
                    throw new ArgumentException("--scale is a number from 0.1 to 10");
                break;

            case ['-', _, ..]:
                throw new ArgumentException($"\"{option}\" is not an option");

            default:
                inputs.AddRange(GetFiles(option));
                break;
        }

        string GetValue() => ++i < args.Length ? args[i] : throw new ArgumentException($"{option} needs a value");
    }

    if (inputs.Count == 0) throw new ArgumentException("the file of the chart is missing, - is the standard input");
    if (inputs.Count > 1 && output == "-") throw new ArgumentException("the standard output is only for one image");

    var isFolder = output != "-" && (inputs.Count > 1 || Directory.Exists(output));
    if (isFolder && output is not null) _ = Directory.CreateDirectory(output);

    var failed = 0;

    foreach (var input in inputs)
    {
        try
        {
            using var png = ChartImage.GetPng(input == "-" ? ReadInput() : File.ReadAllText(input), width, height, scale);

            if (output == "-")
            {
                using var stream = Console.OpenStandardOutput();
                png.SaveTo(stream);
                continue;
            }

            var name = input == "-" ? "chart.png" : Path.ChangeExtension(input, ".png");
            var path = isFolder ? Path.Combine(output ?? string.Empty, output is null ? name : Path.GetFileName(name)) : output ?? name;

            using (var file = File.Create(path)) png.SaveTo(file);
            Console.WriteLine(path);
        }
        catch (Exception e)
        {
            // the other charts are still drawn
            failed++;
            Console.Error.WriteLine($"{input}: {e.Message}");
        }
    }

    var missing = ChartImage.Texts.Missing;
    if (missing.Count > 0)
        Console.Error.WriteLine(
            $"warning: no font has {string.Join(" ", missing.Take(20).Select(x => $"{new Rune(x)} (U+{x:X4})"))}, use --font");

    return failed == 0 ? 0 : 1;
}

static bool IsSize(string text, out int size) =>
    int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out size) && size is >= 1 and <= 10000;

// a JSON is UTF-8, the console of Windows can have other encoding
static string ReadInput()
{
    using var reader = new StreamReader(Console.OpenStandardInput(), Encoding.UTF8);
    return reader.ReadToEnd();
}

// "charts/*.json", the terminals of Windows do not replace it with the files
static string[] GetFiles(string input)
{
    var name = Path.GetFileName(input);
    if (!OperatingSystem.IsWindows() || name.AsSpan().IndexOfAny('*', '?') < 0) return [input];

    var folder = Path.GetDirectoryName(input) is { Length: > 0 } x ? x : ".";
    var files = Directory.Exists(folder) ? Directory.GetFiles(folder, name) : [];
    if (files.Length == 0) throw new ArgumentException($"there are no \"{input}\" files");
    Array.Sort(files, StringComparer.OrdinalIgnoreCase);

    return files;
}
