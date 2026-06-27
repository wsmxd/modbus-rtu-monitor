using System.Globalization;
using System.Windows.Data;

namespace 温湿度检测系统.Converters;

public class FilterButtonTextConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is bool showActiveOnly)
        {
            return showActiveOnly ? "显示全部" : "仅显示未确认";
        }
        return "显示全部";
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}