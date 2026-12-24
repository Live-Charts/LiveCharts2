using System;
using LiveChartsCore.Drawing;
using LiveChartsCore.Win2D.Painting;
using Microsoft.UI.Xaml.Data;

namespace WinUISample.Pies.Nested;

public class StringToPaintConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
    {
        if (value is string colorString)
            return new SolidColorPaint(LvcColor.Parse(colorString));
        return null;
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language)
    {
        if (value is SolidColorPaint paint)
        {
            var c = paint.Color;
            return $"#{c.R:X2}{c.G:X2}{c.B:X2}";
        }
        return null;
    }
}
