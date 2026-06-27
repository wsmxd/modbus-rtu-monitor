using System.Globalization;
using System.Windows.Data;

namespace 温湿度检测系统.Converters;

public class PaginationInfoConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length >= 3 &&
            values[0] is int totalCount &&
            values[1] is int currentPage &&
            values[2] is int totalPages)
        {
            return $"共 {totalCount} 条记录，第 {currentPage}/{totalPages} 页";
        }
        return "暂无数据";
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}