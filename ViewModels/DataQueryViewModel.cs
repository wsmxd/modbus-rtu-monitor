using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using 温湿度检测系统.Common;
using 温湿度检测系统.Helpers;
using 温湿度检测系统.Models.DTOs;
using 温湿度检测系统.Models.Entities;
using 温湿度检测系统.Services.Database;
using 温湿度检测系统.Services.Export;

namespace 温湿度检测系统.ViewModels;

public partial class DataQueryViewModel : ObservableObject
{
    private readonly IDatabaseService _databaseService;
    private readonly IExportService _exportService;

    [ObservableProperty]
    private List<Device> _devices = new();

    [ObservableProperty]
    private Device? _selectedDevice;

    [ObservableProperty]
    private List<Sensor> _sensors = new();

    [ObservableProperty]
    private Sensor? _selectedSensor;

    [ObservableProperty]
    private DateTime _startDate = DateTime.Now.AddDays(-1);

    [ObservableProperty]
    private DateTime _endDate = DateTime.Now;

    [ObservableProperty]
    private List<DataRecordDto> _records = new();

    [ObservableProperty]
    private int _totalCount;

    [ObservableProperty]
    private int _currentPage = 1;

    [ObservableProperty]
    private int _totalPages;

    [ObservableProperty]
    private int _pageSize = 100;

    public DataQueryViewModel(IDatabaseService databaseService, IExportService exportService)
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
        }
        catch (Exception ex)
        {
            LogHelper.Error("加载设备列表失败", ex);
        }
    }

    [RelayCommand]
    private async Task DeviceSelectionChangedAsync()
    {
        if (SelectedDevice != null)
        {
            Sensors = await _databaseService.GetSensorsAsync(SelectedDevice.Id);
            SelectedSensor = Sensors.FirstOrDefault();
        }
    }

    [RelayCommand]
    private async Task QueryDataAsync()
    {
        if (SelectedSensor == null) return;

        try
        {
            var records = await _databaseService.GetDataRecordsAsync(
                SelectedSensor.Id, StartDate, EndDate, PageSize, CurrentPage);

            var totalCount = await _databaseService.GetDataRecordsCountAsync(
                SelectedSensor.Id, StartDate, EndDate);

            Records = records.Select(r => new DataRecordDto
            {
                Id = r.Id,
                DeviceName = SelectedDevice?.Name ?? string.Empty,
                SensorName = SelectedSensor.Name,
                SensorType = SelectedSensor.Type.ToString(),
                Value = r.Value,
                Unit = SelectedSensor.Unit,
                Timestamp = r.Timestamp,
                IsAlarm = r.IsAlarm
            }).ToList();

            TotalCount = totalCount;
            TotalPages = (int)Math.Ceiling(totalCount / (double)PageSize);
        }
        catch (Exception ex)
        {
            LogHelper.Error("查询数据失败", ex);
        }
    }

    [RelayCommand]
    private void FirstPage()
    {
        CurrentPage = 1;
        QueryDataCommand.Execute(null);
    }

    [RelayCommand]
    private void PreviousPage()
    {
        if (CurrentPage > 1)
        {
            CurrentPage--;
            QueryDataCommand.Execute(null);
        }
    }

    [RelayCommand]
    private void NextPage()
    {
        if (CurrentPage < TotalPages)
        {
            CurrentPage++;
            QueryDataCommand.Execute(null);
        }
    }

    [RelayCommand]
    private void LastPage()
    {
        CurrentPage = TotalPages;
        QueryDataCommand.Execute(null);
    }

    [RelayCommand]
    private async Task ExportDataAsync(string format)
    {
        try
        {
            if (Enum.TryParse<ExportFormat>(format, out var exportFormat))
            {
                var filePath = await _exportService.ExportDataAsync(Records, exportFormat);
                LogHelper.Info($"数据已导出: {filePath}");
            }
        }
        catch (Exception ex)
        {
            LogHelper.Error("导出数据失败", ex);
        }
    }
}