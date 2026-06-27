using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using 温湿度检测系统.Common;
using 温湿度检测系统.Helpers;
using 温湿度检测系统.Models.DTOs;
using 温湿度检测系统.Services.Alarm;
using 温湿度检测系统.Services.Communication;
using 温湿度检测系统.Services.Database;
using 温湿度检测系统.Services.Export;

namespace 温湿度检测系统.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly IDatabaseService _databaseService;
    private readonly IModbusService _modbusService;
    private readonly IDataCollectionService _dataCollectionService;
    private readonly IAlarmService _alarmService;
    private readonly IExportService _exportService;

    [ObservableProperty]
    private string _title = AppConstants.AppName;

    [ObservableProperty]
    private string _statusMessage = "就绪";

    [ObservableProperty]
    private bool _isConnected;

    [ObservableProperty]
    private bool _isCollecting;

    [ObservableProperty]
    private PageIndex _currentPage = PageIndex.Dashboard;

    [ObservableProperty]
    private ObservableCollection<DeviceStatusDto> _deviceStatusList = new();

    [ObservableProperty]
    private DeviceStatusDto? _selectedDevice;

    [ObservableProperty]
    private ObservableCollection<AlarmInfoDto> _activeAlarms = new();

    [ObservableProperty]
    private int _alarmCount;

    public MainViewModel(
        IDatabaseService databaseService,
        IModbusService modbusService,
        IDataCollectionService dataCollectionService,
        IAlarmService alarmService,
        IExportService exportService)
    {
        _databaseService = databaseService;
        _modbusService = modbusService;
        _dataCollectionService = dataCollectionService;
        _alarmService = alarmService;
        _exportService = exportService;

        _dataCollectionService.DataUpdated += OnDataUpdated;
        _dataCollectionService.StatusChanged += OnStatusChanged;
        _dataCollectionService.ConnectionStateChanged += OnConnectionStateChanged;
        _alarmService.AlarmTriggered += OnAlarmTriggered;
    }

    [RelayCommand]
    private async Task StartCollectionAsync()
    {
        try
        {
            await _dataCollectionService.StartAsync();
            IsCollecting = true;
            StatusMessage = "数据采集中...";
        }
        catch (Exception ex)
        {
            LogHelper.Error("启动采集失败", ex);
            StatusMessage = $"启动失败: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task StopCollectionAsync()
    {
        try
        {
            await _dataCollectionService.StopAsync();
            IsCollecting = false;
            StatusMessage = "采集已停止";
        }
        catch (Exception ex)
        {
            LogHelper.Error("停止采集失败", ex);
            StatusMessage = $"停止失败: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task NavigateToAsync(string pageName)
    {
        if (Enum.TryParse<PageIndex>(pageName, out var page))
        {
            CurrentPage = page;

            switch (page)
            {
                case PageIndex.Dashboard:
                    await LoadDashboardAsync();
                    break;
                case PageIndex.AlarmManager:
                    await LoadAlarmsAsync();
                    break;
            }
        }
    }

    [RelayCommand]
    private async Task ExportDataAsync(string format)
    {
        try
        {
            if (Enum.TryParse<ExportFormat>(format, out var exportFormat))
            {
                var data = DeviceStatusList
                    .SelectMany(d => d.Sensors)
                    .Select(s => new DataRecordDto
                    {
                        DeviceName = DeviceStatusList.First(d => d.Sensors.Contains(s)).DeviceName,
                        SensorName = s.SensorName,
                        SensorType = s.SensorType,
                        Value = s.CurrentValue,
                        Unit = s.Unit,
                        Timestamp = s.Timestamp
                    })
                    .ToList();

                var filePath = await _exportService.ExportDataAsync(data, exportFormat);
                StatusMessage = $"数据已导出: {filePath}";
            }
        }
        catch (Exception ex)
        {
            LogHelper.Error("导出数据失败", ex);
            StatusMessage = $"导出失败: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task AcknowledgeAlarmAsync(long alarmId)
    {
        try
        {
            await _alarmService.AcknowledgeAlarmAsync(alarmId, "操作员");
            await LoadAlarmsAsync();
            StatusMessage = "报警已确认";
        }
        catch (Exception ex)
        {
            LogHelper.Error("确认报警失败", ex);
            StatusMessage = $"确认失败: {ex.Message}";
        }
    }

    private async Task LoadDashboardAsync()
    {
        var data = await _dataCollectionService.GetCurrentDataAsync();
        DeviceStatusList = new ObservableCollection<DeviceStatusDto>(data);
    }

    private async Task LoadAlarmsAsync()
    {
        var alarms = await _alarmService.GetActiveAlarmsAsync();
        ActiveAlarms = new ObservableCollection<AlarmInfoDto>(alarms);
        AlarmCount = ActiveAlarms.Count;
    }

    private void OnDataUpdated(object? sender, DeviceStatusDto status)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            var existing = DeviceStatusList.FirstOrDefault(d => d.DeviceId == status.DeviceId);
            if (existing != null)
            {
                var index = DeviceStatusList.IndexOf(existing);
                DeviceStatusList[index] = status;
            }
            else
            {
                DeviceStatusList.Add(status);
            }
        });
    }

    private void OnStatusChanged(object? sender, string message)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            StatusMessage = message;
        });
    }

    private void OnConnectionStateChanged(object? sender, bool isConnected)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            IsConnected = isConnected;
        });
    }

    private void OnAlarmTriggered(object? sender, AlarmInfoDto alarm)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            ActiveAlarms.Insert(0, alarm);
            AlarmCount = ActiveAlarms.Count;
        });
    }
}