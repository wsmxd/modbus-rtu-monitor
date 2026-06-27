using 温湿度检测系统.Models.DTOs;
using 温湿度检测系统.Models.Entities;

namespace 温湿度检测系统.Services.Alarm;

public interface IAlarmService : IDisposable
{
    event EventHandler<AlarmInfoDto>? AlarmTriggered;
    event EventHandler<AlarmInfoDto>? AlarmAcknowledged;

    Task CheckAlarmAsync(int sensorId, double value);
    Task<List<AlarmInfoDto>> GetActiveAlarmsAsync();
    Task<List<AlarmInfoDto>> GetAlarmHistoryAsync(DateTime? startTime = null, DateTime? endTime = null);
    Task AcknowledgeAlarmAsync(long alarmId, string acknowledgedBy);
    void PlayAlarmSound();
    void StopAlarmSound();
}