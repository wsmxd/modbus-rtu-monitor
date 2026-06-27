using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using 温湿度检测系统.Common;
using 温湿度检测系统.Helpers;
using 温湿度检测系统.Models.DTOs;
using 温湿度检测系统.Services.Alarm;
using 温湿度检测系统.Services.Export;

namespace 温湿度检测系统.ViewModels;

public partial class AlarmManagerViewModel : ObservableObject
{
    private readonly IAlarmService _alarmService;
    private readonly IExportService _exportService;

    [ObservableProperty]
    private List<AlarmInfoDto> _alarms = new();

    [ObservableProperty]
    private List<AlarmInfoDto> _activeAlarms = new();

    [ObservableProperty]
    private AlarmInfoDto? _selectedAlarm;

    [ObservableProperty]
    private bool _showActiveOnly = true;

    [ObservableProperty]
    private DateTime _startDate = DateTime.Now.AddDays(-7);

    [ObservableProperty]
    private DateTime _endDate = DateTime.Now;

    public AlarmManagerViewModel(IAlarmService alarmService, IExportService exportService)
    {
        _alarmService = alarmService;
        _exportService = exportService;
    }

    [RelayCommand]
    private async Task LoadAlarmsAsync()
    {
        try
        {
            ActiveAlarms = await _alarmService.GetActiveAlarmsAsync();

            if (ShowActiveOnly)
            {
                Alarms = ActiveAlarms;
            }
            else
            {
                Alarms = await _alarmService.GetAlarmHistoryAsync(StartDate, EndDate);
            }
        }
        catch (Exception ex)
        {
            LogHelper.Error("加载报警记录失败", ex);
        }
    }

    [RelayCommand]
    private async Task AcknowledgeAlarmAsync()
    {
        if (SelectedAlarm == null) return;

        try
        {
            await _alarmService.AcknowledgeAlarmAsync(SelectedAlarm.AlarmId, "操作员");
            await LoadAlarmsAsync();
        }
        catch (Exception ex)
        {
            LogHelper.Error("确认报警失败", ex);
        }
    }

    [RelayCommand]
    private async Task ExportAlarmsAsync(string format)
    {
        try
        {
            if (Enum.TryParse<ExportFormat>(format, out var exportFormat))
            {
                var filePath = await _exportService.ExportAlarmHistoryAsync(Alarms, exportFormat);
                LogHelper.Info($"报警记录已导出: {filePath}");
            }
        }
        catch (Exception ex)
        {
            LogHelper.Error("导出报警记录失败", ex);
        }
    }

    [RelayCommand]
    private void ToggleFilter()
    {
        ShowActiveOnly = !ShowActiveOnly;
        LoadAlarmsCommand.Execute(null);
    }
}