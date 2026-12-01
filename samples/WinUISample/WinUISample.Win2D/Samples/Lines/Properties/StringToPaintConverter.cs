using System;
using System.Globalization;
using Microsoft.UI.Xaml.Data;
using LiveChartsCore.Drawing;
using LiveChartsCore.Win2D.Painting;

namespace WinUISample.Lines.Properties;

public class StringToPaintConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
    {
        if (value is string colorString)
        {
            return new SolidColorPaint(LvcColor.Parse(colorString), 3);
        }
        return null;
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language)
    {
        if (value is SolidColorPaint paint)
        {
            return paint.Color.R.ToString("X2") +
                   paint.Color.G.ToString("X2") +
                   paint.Color.B.ToString("X2");
        }
        return null;
    }
}
