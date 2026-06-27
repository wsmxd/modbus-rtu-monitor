using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace 温湿度检测系统.Converters;

public class AlarmBackgroundConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is bool isAlarm && isAlarm)
        {
            return new SolidColorBrush(Color.FromRgb(0xF3, 0x8B, 0xA8));
        }
        return Brushes.Transparent;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}