using System.Globalization;
using System.Windows.Data;

namespace 温湿度检测系统.Converters;

public class AlarmStatusConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is bool isAcknowledged)
        {
            return isAcknowledged ? "已确认" : "未确认";
        }
        return "未知";
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}