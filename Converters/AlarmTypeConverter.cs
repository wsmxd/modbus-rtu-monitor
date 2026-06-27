using System.Globalization;
using System.Windows.Data;

namespace 温湿度检测系统.Converters;

public class AlarmTypeConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is string alarmType)
        {
            return alarmType switch
            {
                "TemperatureHigh" => "温度过高",
                "TemperatureLow" => "温度过低",
                "HumidityHigh" => "湿度过高",
                "HumidityLow" => "湿度过低",
                _ => alarmType
            };
        }
        return value?.ToString() ?? string.Empty;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}