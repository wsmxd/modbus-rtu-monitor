using System.Collections.ObjectModel;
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
    private ObservableCollection<AlarmInfoDto> _alarms = new();

    [ObservableProperty]
    private AlarmInfoDto? _selectedAlarm;

    [ObservableProperty]
    private bool _showActiveOnly = true;

    [ObservableProperty]
    private DateTime _startDate = DateTime.Now.AddDays(-7);

    [ObservableProperty]
    private DateTime _endDate = DateTime.Now;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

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
            List<AlarmInfoDto> alarmList;

            if (ShowActiveOnly)
            {
                alarmList = await _alarmService.GetActiveAlarmsAsync();
                StatusMessage = $"显示未确认报警: {alarmList.Count} 条";
            }
            else
            {
                alarmList = await _alarmService.GetAlarmHistoryAsync(StartDate, EndDate);
                StatusMessage = $"显示报警历史: {alarmList.Count} 条";
            }

            Alarms = new ObservableCollection<AlarmInfoDto>(alarmList);
        }
        catch (Exception ex)
        {
            LogHelper.Error("加载报警记录失败", ex);
            StatusMessage = $"加载失败: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task AcknowledgeAlarmAsync()
    {
        if (SelectedAlarm == null) return;

        try
        {
            await _alarmService.AcknowledgeAlarmAsync(SelectedAlarm.AlarmId, "操作员");
            StatusMessage = $"已确认报警 ID: {SelectedAlarm.AlarmId}";
            await LoadAlarmsAsync();
        }
        catch (Exception ex)
        {
            LogHelper.Error("确认报警失败", ex);
            StatusMessage = $"确认失败: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task ExportAlarmsAsync(string format)
    {
        try
        {
            if (Enum.TryParse<ExportFormat>(format, out var exportFormat))
            {
                var filePath = await _exportService.ExportAlarmHistoryAsync(Alarms.ToList(), exportFormat);
                StatusMessage = $"已导出: {filePath}";
            }
        }
        catch (Exception ex)
        {
            LogHelper.Error("导出报警记录失败", ex);
            StatusMessage = $"导出失败: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task ToggleFilterAsync()
    {
        ShowActiveOnly = !ShowActiveOnly;
        await LoadAlarmsAsync();
    }
}