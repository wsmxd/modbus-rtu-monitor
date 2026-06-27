using System.Globalization;
using System.IO;
using CsvHelper;
using CsvHelper.Configuration;
using OfficeOpenXml;
using 温湿度检测系统.Common;
using 温湿度检测系统.Helpers;
using 温湿度检测系统.Models.DTOs;

namespace 温湿度检测系统.Services.Export;

public class ExportService : IExportService
{
    public async Task<string> ExportDataAsync(List<DataRecordDto> data, ExportFormat format, string? fileName = null)
    {
        try
        {
            var exportDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, AppConstants.ExportFolder);
            if (!Directory.Exists(exportDir))
            {
                Directory.CreateDirectory(exportDir);
            }

            fileName ??= $"Data_{DateTime.Now:yyyyMMdd_HHmmss}";
            var filePath = format == ExportFormat.Excel
                ? Path.Combine(exportDir, $"{fileName}.xlsx")
                : Path.Combine(exportDir, $"{fileName}.csv");

            if (format == ExportFormat.Excel)
            {
                await ExportToExcelAsync(data, filePath);
            }
            else
            {
                await ExportToCsvAsync(data, filePath);
            }

            LogHelper.Info($"数据导出成功: {filePath}");
            return filePath;
        }
        catch (Exception ex)
        {
            LogHelper.Error("数据导出失败", ex);
            throw;
        }
    }

    public async Task<string> ExportAlarmHistoryAsync(List<AlarmInfoDto> alarms, ExportFormat format, string? fileName = null)
    {
        try
        {
            var exportDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, AppConstants.ExportFolder);
            if (!Directory.Exists(exportDir))
            {
                Directory.CreateDirectory(exportDir);
            }

            fileName ??= $"Alarms_{DateTime.Now:yyyyMMdd_HHmmss}";
            var filePath = format == ExportFormat.Excel
                ? Path.Combine(exportDir, $"{fileName}.xlsx")
                : Path.Combine(exportDir, $"{fileName}.csv");

            if (format == ExportFormat.Excel)
            {
                await ExportAlarmsToExcelAsync(alarms, filePath);
            }
            else
            {
                await ExportAlarmsToCsvAsync(alarms, filePath);
            }

            LogHelper.Info($"报警历史导出成功: {filePath}");
            return filePath;
        }
        catch (Exception ex)
        {
            LogHelper.Error("报警历史导出失败", ex);
            throw;
        }
    }

    private Task ExportToExcelAsync(List<DataRecordDto> data, string filePath)
    {
        return Task.Run(() =>
        {
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            using var package = new ExcelPackage();
            var worksheet = package.Workbook.Worksheets.Add("数据记录");

            worksheet.Cells[1, 1].Value = "设备名称";
            worksheet.Cells[1, 2].Value = "传感器名称";
            worksheet.Cells[1, 3].Value = "类型";
            worksheet.Cells[1, 4].Value = "数值";
            worksheet.Cells[1, 5].Value = "单位";
            worksheet.Cells[1, 6].Value = "时间";
            worksheet.Cells[1, 7].Value = "是否报警";

            using (var range = worksheet.Cells[1, 1, 1, 7])
            {
                range.Style.Font.Bold = true;
                range.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                range.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightGray);
            }

            for (int i = 0; i < data.Count; i++)
            {
                var record = data[i];
                worksheet.Cells[i + 2, 1].Value = record.DeviceName;
                worksheet.Cells[i + 2, 2].Value = record.SensorName;
                worksheet.Cells[i + 2, 3].Value = record.SensorType;
                worksheet.Cells[i + 2, 4].Value = record.Value;
                worksheet.Cells[i + 2, 5].Value = record.Unit;
                worksheet.Cells[i + 2, 6].Value = record.Timestamp.ToString("yyyy-MM-dd HH:mm:ss");
                worksheet.Cells[i + 2, 7].Value = record.IsAlarm ? "是" : "否";
            }

            worksheet.Cells.AutoFitColumns();
            package.SaveAs(new FileInfo(filePath));
        });
    }

    private Task ExportToCsvAsync(List<DataRecordDto> data, string filePath)
    {
        return Task.Run(() =>
        {
            using var writer = new StreamWriter(filePath, false, System.Text.Encoding.UTF8);
            using var csv = new CsvWriter(writer, new CsvConfiguration(CultureInfo.InvariantCulture));

            csv.WriteField("设备名称");
            csv.WriteField("传感器名称");
            csv.WriteField("类型");
            csv.WriteField("数值");
            csv.WriteField("单位");
            csv.WriteField("时间");
            csv.WriteField("是否报警");
            csv.NextRecord();

            foreach (var record in data)
            {
                csv.WriteField(record.DeviceName);
                csv.WriteField(record.SensorName);
                csv.WriteField(record.SensorType);
                csv.WriteField(record.Value);
                csv.WriteField(record.Unit);
                csv.WriteField(record.Timestamp.ToString("yyyy-MM-dd HH:mm:ss"));
                csv.WriteField(record.IsAlarm ? "是" : "否");
                csv.NextRecord();
            }
        });
    }

    private Task ExportAlarmsToExcelAsync(List<AlarmInfoDto> alarms, string filePath)
    {
        return Task.Run(() =>
        {
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            using var package = new ExcelPackage();
            var worksheet = package.Workbook.Worksheets.Add("报警记录");

            worksheet.Cells[1, 1].Value = "设备名称";
            worksheet.Cells[1, 2].Value = "传感器名称";
            worksheet.Cells[1, 3].Value = "报警类型";
            worksheet.Cells[1, 4].Value = "触发值";
            worksheet.Cells[1, 5].Value = "阈值";
            worksheet.Cells[1, 6].Value = "报警时间";
            worksheet.Cells[1, 7].Value = "是否确认";
            worksheet.Cells[1, 8].Value = "确认人";
            worksheet.Cells[1, 9].Value = "确认时间";

            using (var range = worksheet.Cells[1, 1, 1, 9])
            {
                range.Style.Font.Bold = true;
                range.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                range.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightGray);
            }

            for (int i = 0; i < alarms.Count; i++)
            {
                var alarm = alarms[i];
                worksheet.Cells[i + 2, 1].Value = alarm.DeviceName;
                worksheet.Cells[i + 2, 2].Value = alarm.SensorName;
                worksheet.Cells[i + 2, 3].Value = alarm.AlarmType;
                worksheet.Cells[i + 2, 4].Value = alarm.TriggerValue;
                worksheet.Cells[i + 2, 5].Value = alarm.ThresholdValue;
                worksheet.Cells[i + 2, 6].Value = alarm.AlarmTime.ToString("yyyy-MM-dd HH:mm:ss");
                worksheet.Cells[i + 2, 7].Value = alarm.IsAcknowledged ? "是" : "否";
                worksheet.Cells[i + 2, 8].Value = alarm.AcknowledgedBy;
                worksheet.Cells[i + 2, 9].Value = alarm.AcknowledgedTime?.ToString("yyyy-MM-dd HH:mm:ss");
            }

            worksheet.Cells.AutoFitColumns();
            package.SaveAs(new FileInfo(filePath));
        });
    }

    private Task ExportAlarmsToCsvAsync(List<AlarmInfoDto> alarms, string filePath)
    {
        return Task.Run(() =>
        {
            using var writer = new StreamWriter(filePath, false, System.Text.Encoding.UTF8);
            using var csv = new CsvWriter(writer, new CsvConfiguration(CultureInfo.InvariantCulture));

            csv.WriteField("设备名称");
            csv.WriteField("传感器名称");
            csv.WriteField("报警类型");
            csv.WriteField("触发值");
            csv.WriteField("阈值");
            csv.WriteField("报警时间");
            csv.WriteField("是否确认");
            csv.WriteField("确认人");
            csv.WriteField("确认时间");
            csv.NextRecord();

            foreach (var alarm in alarms)
            {
                csv.WriteField(alarm.DeviceName);
                csv.WriteField(alarm.SensorName);
                csv.WriteField(alarm.AlarmType);
                csv.WriteField(alarm.TriggerValue);
                csv.WriteField(alarm.ThresholdValue);
                csv.WriteField(alarm.AlarmTime.ToString("yyyy-MM-dd HH:mm:ss"));
                csv.WriteField(alarm.IsAcknowledged ? "是" : "否");
                csv.WriteField(alarm.AcknowledgedBy);
                csv.WriteField(alarm.AcknowledgedTime?.ToString("yyyy-MM-dd HH:mm:ss"));
                csv.NextRecord();
            }
        });
    }
}