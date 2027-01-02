using System.ComponentModel;
using System.Globalization;
using LiveChartsCore.SkiaSharpView.TypeConverters;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CoreTests.OtherTests;

[TestClass]
public class NumericConverterTests
{
    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void InvariantValuesIgnoreCurrentCulture(bool series)
    {
        TypeConverter converter = series ? new ValuesTypeConverter() : new StringToDoubleArrayTypeConverter();
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
            var values = (double[])converter.ConvertFromInvariantString("0.5, 1.5, invalid")!;
            CollectionAssert.AreEqual(new[] { 0.5, 1.5, 0d }, values);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }
}
