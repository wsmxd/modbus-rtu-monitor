using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LiveChartsCore;
using LiveChartsCore.Defaults;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;
using 温湿度检测系统.Common;
using 温湿度检测系统.Helpers;
using 温湿度检测系统.Models.DTOs;
using 温湿度检测系统.Models.Entities;
using 温湿度检测系统.Services.Alarm;
using 温湿度检测系统.Services.Communication;
using 温湿度检测系统.Services.Database;
using 温湿度检测系统.Services.Export;

namespace 温湿度检测系统.ViewModels;

public partial class MainViewModel : ObservableObject, IDisposable
{
    private const int MaxTrendPoints = 60;

    private readonly IDatabaseService _databaseService;
    private readonly IModbusService _modbusService;
    private readonly IDataCollectionService _dataCollectionService;
    private readonly IAlarmService _alarmService;
    private readonly IExportService _exportService;
    private readonly Dictionary<int, DeviceTrendHistory> _trendHistories = new();
    private readonly ObservableCollection<ObservablePoint> _temperatureTrendPoints = new();
    private readonly ObservableCollection<ObservablePoint> _humidityTrendPoints = new();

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

    public ISeries[] TrendSeries { get; }

    public Axis[] TrendXAxes { get; }

    public Axis[] TrendYAxes { get; }

    public SolidColorPaint? TrendTooltipTextPaint { get; }

    public SolidColorPaint? TrendTooltipBackgroundPaint { get; }

    public SolidColorPaint? TrendLegendTextPaint { get; }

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

        TrendSeries = new ISeries[]
        {
            new LineSeries<ObservablePoint>
            {
                Name = "温度",
                Values = _temperatureTrendPoints,
                GeometrySize = 8,
                Stroke = CreateTrendPaint(SKColors.OrangeRed, 3),
                Fill = null,
                LineSmoothness = 0.2
            },
            new LineSeries<ObservablePoint>
            {
                Name = "湿度",
                Values = _humidityTrendPoints,
                GeometrySize = 8,
                Stroke = CreateTrendPaint(SKColors.DeepSkyBlue, 3),
                Fill = null,
                LineSmoothness = 0.2
            }
        };

        TrendXAxes = new Axis[]
        {
            new Axis
            {
                Name = "时间",
                Labeler = value => DateTimeOffset.FromUnixTimeSeconds((long)value).ToString("HH:mm:ss"),
                LabelsRotation = 0,
                TextSize = 12,
                LabelsPaint = CreateLabelPaint(SKColors.LightGray),
                NamePaint = CreateLabelPaint(SKColors.LightGray),
                SeparatorsPaint = new SolidColorPaint(SKColors.Gray.WithAlpha(80), 1)
            }
        };

        TrendYAxes = new Axis[]
        {
            new Axis
            {
                Name = "数值",
                TextSize = 12,
                LabelsPaint = CreateLabelPaint(SKColors.LightGray),
                NamePaint = CreateLabelPaint(SKColors.LightGray),
                SeparatorsPaint = new SolidColorPaint(SKColors.Gray.WithAlpha(80), 1)
            }
        };

        TrendTooltipTextPaint = CreateLabelPaint(SKColors.White);
        TrendTooltipBackgroundPaint = new SolidColorPaint(new SKColor(35, 38, 52), 1);
        TrendLegendTextPaint = CreateLabelPaint(SKColors.LightGray);

        _dataCollectionService.DataUpdated += OnDataUpdated;
        _dataCollectionService.StatusChanged += OnStatusChanged;
        _dataCollectionService.ConnectionStateChanged += OnConnectionStateChanged;
        _alarmService.AlarmTriggered += OnAlarmTriggered;
    }

    partial void OnSelectedDeviceChanged(DeviceStatusDto? value)
    {
        RefreshTrendChartForSelectedDevice();
    }

    public async Task InitializeAsync()
    {
        await LoadDashboardAsync();
        await LoadAlarmsAsync();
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
                var deviceLookup = DeviceStatusList.ToDictionary(d => d.DeviceId, d => d.DeviceName);
                var data = DeviceStatusList
                    .SelectMany(d => d.Sensors.Select(s => new DataRecordDto
                    {
                        DeviceName = deviceLookup.TryGetValue(d.DeviceId, out var deviceName) ? deviceName : d.DeviceName,
                        SensorName = s.SensorName,
                        SensorType = s.SensorType,
                        Value = s.CurrentValue,
                        Unit = s.Unit,
                        Timestamp = s.Timestamp
                    }))
                    .ToList();

                if (data.Count == 0)
                {
                    StatusMessage = "暂无可导出的数据";
                    return;
                }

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

        if (DeviceStatusList.Count == 0)
        {
            SelectedDevice = null;
            ClearTrendPoints();
            return;
        }

        SelectedDevice = DeviceStatusList.FirstOrDefault(d => d.DeviceId == SelectedDevice?.DeviceId)
            ?? DeviceStatusList.First();
        RefreshTrendChartForSelectedDevice();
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

            UpdateTrendHistory(status);

            if (SelectedDevice?.DeviceId == status.DeviceId)
            {
                SelectedDevice = status;
            }
            else if (SelectedDevice == null)
            {
                SelectedDevice = status;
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

    private void UpdateTrendHistory(DeviceStatusDto status)
    {
        var history = _trendHistories.GetValueOrDefault(status.DeviceId);
        if (history == null)
        {
            history = new DeviceTrendHistory();
            _trendHistories[status.DeviceId] = history;
        }

        var timestamp = DateTimeOffset.Now.ToUnixTimeSeconds();
        var temperatureValues = status.Sensors
            .Where(s => IsSensorType(s.SensorType, SensorType.Temperature))
            .Select(s => s.CurrentValue)
            .ToList();
        var humidityValues = status.Sensors
            .Where(s => IsSensorType(s.SensorType, SensorType.Humidity))
            .Select(s => s.CurrentValue)
            .ToList();

        if (temperatureValues.Count > 0)
        {
            history.TemperaturePoints.Add(new ObservablePoint(timestamp, temperatureValues.Average()));
            TrimHistory(history.TemperaturePoints);
        }

        if (humidityValues.Count > 0)
        {
            history.HumidityPoints.Add(new ObservablePoint(timestamp, humidityValues.Average()));
            TrimHistory(history.HumidityPoints);
        }

        if (SelectedDevice?.DeviceId == status.DeviceId)
        {
            RefreshTrendChart(history);
        }
    }

    private void RefreshTrendChartForSelectedDevice()
    {
        if (SelectedDevice == null || !_trendHistories.TryGetValue(SelectedDevice.DeviceId, out var history))
        {
            ClearTrendPoints();
            return;
        }

        RefreshTrendChart(history);
    }

    private void RefreshTrendChart(DeviceTrendHistory history)
    {
        _temperatureTrendPoints.Clear();
        foreach (var point in history.TemperaturePoints)
        {
            _temperatureTrendPoints.Add(point);
        }

        _humidityTrendPoints.Clear();
        foreach (var point in history.HumidityPoints)
        {
            _humidityTrendPoints.Add(point);
        }

        OnPropertyChanged(nameof(TrendSeries));
    }

    private void ClearTrendPoints()
    {
        _temperatureTrendPoints.Clear();
        _humidityTrendPoints.Clear();
        OnPropertyChanged(nameof(TrendSeries));
    }

    private static SolidColorPaint CreateTrendPaint(SKColor color, float strokeThickness)
    {
        return new SolidColorPaint(color, strokeThickness)
        {
            FontFamily = "Microsoft YaHei UI",
            SKTypeface = SKTypeface.FromFamilyName("Microsoft YaHei UI")
        };
    }

    private static SolidColorPaint CreateLabelPaint(SKColor color)
    {
        return new SolidColorPaint(color, 1)
        {
            FontFamily = "Microsoft YaHei UI",
            SKTypeface = SKTypeface.FromFamilyName("Microsoft YaHei UI")
        };
    }

    private static void TrimHistory(ObservableCollection<ObservablePoint> points)
    {
        while (points.Count > MaxTrendPoints)
        {
            points.RemoveAt(0);
        }
    }

    private static bool IsSensorType(string sensorType, SensorType targetType)
    {
        return Enum.TryParse<SensorType>(sensorType, true, out var parsedType)
            && parsedType == targetType;
    }

    public void Dispose()
    {
        _dataCollectionService.DataUpdated -= OnDataUpdated;
        _dataCollectionService.StatusChanged -= OnStatusChanged;
        _dataCollectionService.ConnectionStateChanged -= OnConnectionStateChanged;
        _alarmService.AlarmTriggered -= OnAlarmTriggered;
    }

    private sealed class DeviceTrendHistory
    {
        public ObservableCollection<ObservablePoint> TemperaturePoints { get; } = new();
        public ObservableCollection<ObservablePoint> HumidityPoints { get; } = new();
    }
}