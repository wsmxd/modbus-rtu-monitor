using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using 温湿度检测系统.Common;
using 温湿度检测系统.Helpers;
using 温湿度检测系统.Models.DTOs;
using 温湿度检测系统.Models.Entities;
using 温湿度检测系统.Services.Database;
using 温湿度检测系统.Services.Export;

namespace 温湿度检测系统.ViewModels;

public partial class ReportViewModel : ObservableObject
{
    private readonly IDatabaseService _databaseService;
    private readonly IExportService _exportService;

    [ObservableProperty]
    private List<Device> _devices = new();

    [ObservableProperty]
    private Device? _selectedDevice;

    [ObservableProperty]
    private DateTime _reportDate = DateTime.Now;

    [ObservableProperty]
    private string _reportType = "日报";

    [ObservableProperty]
    private List<string> _reportTypes = new() { "日报", "周报", "月报" };

    [ObservableProperty]
    private List<DataRecordDto> _reportData = new();

    [ObservableProperty]
    private double _avgTemperature;

    [ObservableProperty]
    private double _maxTemperature;

    [ObservableProperty]
    private double _minTemperature;

    [ObservableProperty]
    private double _avgHumidity;

    [ObservableProperty]
    private double _maxHumidity;

    [ObservableProperty]
    private double _minHumidity;

    [ObservableProperty]
    private int _alarmCount;

    public ReportViewModel(IDatabaseService databaseService, IExportService exportService)
    {
        _databaseService = databaseService;
        _exportService = exportService;
    }

    [RelayCommand]
    private async Task LoadDevicesAsync()
    {
        try
        {
            Devices = await _databaseService.GetDevicesAsync();
            SelectedDevice = Devices.FirstOrDefault();
        }
        catch (Exception ex)
        {
            LogHelper.Error("加载设备列表失败", ex);
        }
    }

    [RelayCommand]
    private async Task GenerateReportAsync()
    {
        if (SelectedDevice == null) return;

        try
        {
            var (startDate, endDate) = GetReportDateRange();

            var allRecords = new List<DataRecordDto>();

            foreach (var sensor in SelectedDevice.Sensors)
            {
                var records = await _databaseService.GetDataRecordsAsync(
                    sensor.Id, startDate, endDate, 10000, 1);

                allRecords.AddRange(records.Select(r => new DataRecordDto
                {
                    DeviceName = SelectedDevice.Name,
                    SensorName = sensor.Name,
                    SensorType = sensor.Type.ToString(),
                    Value = r.Value,
                    Unit = sensor.Unit,
                    Timestamp = r.Timestamp,
                    IsAlarm = r.IsAlarm
                }));
            }

            ReportData = allRecords;

            CalculateStatistics(allRecords);
        }
        catch (Exception ex)
        {
            LogHelper.Error("生成报表失败", ex);
        }
    }

    [RelayCommand]
    private async Task ExportReportAsync(string format)
    {
        try
        {
            if (Enum.TryParse<ExportFormat>(format, out var exportFormat))
            {
                var fileName = $"{SelectedDevice?.Name}_{ReportType}_{ReportDate:yyyyMMdd}";
                var filePath = await _exportService.ExportDataAsync(ReportData, exportFormat, fileName);
                LogHelper.Info($"报表已导出: {filePath}");
            }
        }
        catch (Exception ex)
        {
            LogHelper.Error("导出报表失败", ex);
        }
    }

    private (DateTime startDate, DateTime endDate) GetReportDateRange()
    {
        return ReportType switch
        {
            "日报" => (ReportDate.Date, ReportDate.Date.AddDays(1).AddSeconds(-1)),
            "周报" => (ReportDate.Date.AddDays(-(int)ReportDate.DayOfWeek), ReportDate.Date.AddDays(7 - (int)ReportDate.DayOfWeek).AddSeconds(-1)),
            "月报" => (new DateTime(ReportDate.Year, ReportDate.Month, 1), new DateTime(ReportDate.Year, ReportDate.Month, 1).AddMonths(1).AddSeconds(-1)),
            _ => (ReportDate.Date, ReportDate.Date.AddDays(1).AddSeconds(-1))
        };
    }

    private void CalculateStatistics(List<DataRecordDto> records)
    {
        var temperatureRecords = records.Where(r => r.SensorType == "Temperature").ToList();
        var humidityRecords = records.Where(r => r.SensorType == "Humidity").ToList();

        if (temperatureRecords.Any())
        {
            AvgTemperature = temperatureRecords.Average(r => r.Value);
            MaxTemperature = temperatureRecords.Max(r => r.Value);
            MinTemperature = temperatureRecords.Min(r => r.Value);
        }

        if (humidityRecords.Any())
        {
            AvgHumidity = humidityRecords.Average(r => r.Value);
            MaxHumidity = humidityRecords.Max(r => r.Value);
            MinHumidity = humidityRecords.Min(r => r.Value);
        }

        AlarmCount = records.Count(r => r.IsAlarm);
    }
}