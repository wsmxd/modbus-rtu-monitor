using 温湿度检测系统.Common;
using 温湿度检测系统.Models.DTOs;

namespace 温湿度检测系统.Services.Export;

public interface IExportService
{
    Task<string> ExportDataAsync(List<DataRecordDto> data, ExportFormat format, string? fileName = null);
    Task<string> ExportAlarmHistoryAsync(List<AlarmInfoDto> alarms, ExportFormat format, string? fileName = null);
}