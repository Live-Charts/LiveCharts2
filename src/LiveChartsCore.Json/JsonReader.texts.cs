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
using System.Text.Json;
using LiveChartsCore.Geo;
using LiveChartsCore.Kernel;

namespace LiveChartsCore.Json;

// how the numbers and the dates are written
internal sealed partial class JsonReader
{
    private CultureInfo _culture = Neutral;

    /// <summary>Without a "culture" the texts are the same in every machine, and the money has no symbol.</summary>
    internal static CultureInfo Neutral { get; } = CreateNeutral();

    private static CultureInfo CreateNeutral()
    {
        var culture = (CultureInfo)CultureInfo.InvariantCulture.Clone();
        culture.NumberFormat.CurrencySymbol = string.Empty;
        culture.NumberFormat.CurrencyNegativePattern = 1; // -5

        return culture;
    }

    /// <summary>
    /// A text with the values of a point, or of an axis, "{series}: {value:N2}". Null when the function does not write a text.
    /// </summary>
    private Delegate? ReadText(string text, Type function)
    {
        if (function == typeof(Func<double, string>)) return new Func<double, string>(Read<double>());
        if (function == typeof(Func<DateTime, string>)) return new Func<DateTime, string>(Read<DateTime>());
        if (function == typeof(Func<TimeSpan, string>)) return new Func<TimeSpan, string>(Read<TimeSpan>());
        if (function == typeof(Func<GeoTooltipValue, string>)) return new Func<GeoTooltipValue, string>(Read<GeoTooltipValue>());

        // a function of a point is also a function of any of its generic types
        return function.IsAssignableFrom(typeof(Func<ChartPoint, string>)) ? new Func<ChartPoint, string>(Read<ChartPoint>()) : null;

        Func<T, string> Read<T>()
        {
            var template = new TextTemplate(text, typeof(T), _path[^1].Name ?? string.Empty, this);
            return value => template.Write(value!, _culture);
        }
    }

    /// <summary>
    /// The name of a culture of .NET, "es-ES", or its texts: { "decimal": ",", "group": ".", "months": [...] }, what it leaves out
    /// is written as without a culture. The second value is the side where the tooltips start, null when the culture has it.
    /// </summary>
    private (CultureInfo Culture, bool? StartsAtTheRight) ReadCulture(JsonElement v)
    {
        if (IsNull(v)) return (Neutral, null);

        if (v.ValueKind == JsonValueKind.String)
        {
            var name = v.GetString()!;

            try
            {
                return (GetCulture(name), null);
            }
            catch (Exception e) when (e is CultureNotFoundException or MissingMethodException)
            {
                throw Error($"there is no \"{name}\" culture here, its texts can be written: {{ \"decimal\": \",\", \"group\": \".\" }}");
            }
        }

        if (v.ValueKind != JsonValueKind.Object) throw NotA("the name of a culture (\"es-ES\"), or its texts ({ \"decimal\": \",\" })", v);

        CheckNames(
            v, "decimal", "group", "groupSizes", "months", "shortMonths", "monthsWithDay", "shortMonthsWithDay", "days", "shortDays",
            "rightToLeft");

        var culture = CreateNeutral();
        var numbers = culture.NumberFormat;
        var dates = culture.DateTimeFormat;

        numbers.NumberDecimalSeparator = numbers.PercentDecimalSeparator = numbers.CurrencyDecimalSeparator =
            Read(v, "decimal", ReadString, numbers.NumberDecimalSeparator);
        numbers.NumberGroupSeparator = numbers.PercentGroupSeparator = numbers.CurrencyGroupSeparator =
            Read(v, "group", ReadString, numbers.NumberGroupSeparator);
        numbers.NumberGroupSizes = numbers.PercentGroupSizes = numbers.CurrencyGroupSizes =
            Read(v, "groupSizes", ReadIntegers, numbers.NumberGroupSizes);

        dates.MonthNames = Read(v, "months", ReadMonths, dates.MonthNames);
        dates.AbbreviatedMonthNames = Read(v, "shortMonths", ReadMonths, dates.AbbreviatedMonthNames);
        dates.DayNames = Read(v, "days", ReadDays, dates.DayNames);
        dates.AbbreviatedDayNames = Read(v, "shortDays", ReadDays, dates.AbbreviatedDayNames);

        // in some languages a month changes next to its day, "marzec" and "5 marca"
        dates.MonthGenitiveNames = Read(v, "monthsWithDay", ReadMonths, dates.MonthNames);
        dates.AbbreviatedMonthGenitiveNames = Read(v, "shortMonthsWithDay", ReadMonths, dates.AbbreviatedMonthNames);

        return (culture, Read(v, "rightToLeft", ReadBool, false));

        int[] ReadIntegers(JsonElement x) => ReadArray(static (r, y) => r.ReadInt(y), x);

        // .NET has 13 months, some calendars use them
        string[] ReadMonths(JsonElement x) => [.. ReadNames(x, 12, "the 12 months"), string.Empty];

        string[] ReadDays(JsonElement x) => ReadNames(x, 7, "the 7 days, the first one is Sunday");
    }

    // in its own method: a .wasm can have no cultures, then a call to this method fails, and the written ones still work
    private static CultureInfo GetCulture(string name) => CultureInfo.GetCultureInfo(name, predefinedOnly: true);

    private string[] ReadNames(JsonElement v, int count, string expected) =>
        v.ValueKind == JsonValueKind.Array && v.GetArrayLength() == count
            ? ReadArray(static (r, x) => r.ReadString(x), v)
            : throw NotA(expected, v);
}
