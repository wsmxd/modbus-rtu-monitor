using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace 温湿度检测系统.Converters;

public class AlarmStatusBackgroundConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is bool isAcknowledged)
        {
            return isAcknowledged
                ? new SolidColorBrush(Color.FromRgb(0xA6, 0xE3, 0xA1))
                : new SolidColorBrush(Color.FromRgb(0xF3, 0x8B, 0xA8));
        }
        return new SolidColorBrush(Colors.Gray);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}