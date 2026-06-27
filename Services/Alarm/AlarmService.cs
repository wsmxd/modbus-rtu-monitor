using System.IO;
using System.Media;
using 温湿度检测系统.Common;
using 温湿度检测系统.Helpers;
using 温湿度检测系统.Models.DTOs;
using 温湿度检测系统.Models.Entities;
using 温湿度检测系统.Services.Database;

namespace 温湿度检测系统.Services.Alarm;

public class AlarmService : IAlarmService
{
    private readonly IDatabaseService _databaseService;
    private readonly Dictionary<int, DateTime> _alarmDelays = new();
    private SoundPlayer? _soundPlayer;
    private bool _disposed;

    public event EventHandler<AlarmInfoDto>? AlarmTriggered;
    public event EventHandler<AlarmInfoDto>? AlarmAcknowledged;

    public AlarmService(IDatabaseService databaseService)
    {
        _databaseService = databaseService;
    }

    public async Task CheckAlarmAsync(int sensorId, double value)
    {
        try
        {
            var config = await _databaseService.GetAlarmConfigAsync(sensorId);
            if (config == null) return;

            var sensor = await GetSensorAsync(sensorId);
            if (sensor == null) return;

            AlarmInfoDto? alarmInfo = null;

            if (config.EnableHighAlarm && config.HighLimit.HasValue && value > config.HighLimit.Value)
            {
                if (ShouldTriggerAlarm(sensorId, config.AlarmDelaySeconds))
                {
                    alarmInfo = new AlarmInfoDto
                    {
                        SensorName = sensor.Name,
                        DeviceName = sensor.Device?.Name ?? string.Empty,
                        AlarmType = sensor.Type == SensorType.Temperature ? "温度过高" : "湿度过高",
                        TriggerValue = value,
                        ThresholdValue = config.HighLimit.Value,
                        Unit = sensor.Unit,
                        AlarmTime = DateTime.Now
                    };
                }
            }
            else if (config.EnableLowAlarm && config.LowLimit.HasValue && value < config.LowLimit.Value)
            {
                if (ShouldTriggerAlarm(sensorId, config.AlarmDelaySeconds))
                {
                    alarmInfo = new AlarmInfoDto
                    {
                        SensorName = sensor.Name,
                        DeviceName = sensor.Device?.Name ?? string.Empty,
                        AlarmType = sensor.Type == SensorType.Temperature ? "温度过低" : "湿度过低",
                        TriggerValue = value,
                        ThresholdValue = config.LowLimit.Value,
                        Unit = sensor.Unit,
                        AlarmTime = DateTime.Now
                    };
                }
            }
            else
            {
                _alarmDelays.Remove(sensorId);
            }

            if (alarmInfo != null)
            {
                var alarmRecord = new AlarmRecord
                {
                    SensorId = sensorId,
                    AlarmType = GetAlarmType(alarmInfo.AlarmType),
                    TriggerValue = alarmInfo.TriggerValue,
                    ThresholdValue = alarmInfo.ThresholdValue
                };

                await _databaseService.AddAlarmRecordAsync(alarmRecord);
                alarmInfo.AlarmId = alarmRecord.Id;

                if (config.EnableSoundAlarm)
                {
                    PlayAlarmSound();
                }

                AlarmTriggered?.Invoke(this, alarmInfo);
                LogHelper.Info($"报警触发: {alarmInfo.DeviceName} - {alarmInfo.SensorName}, {alarmInfo.AlarmType}");
            }
        }
        catch (Exception ex)
        {
            LogHelper.Error($"检查报警失败: SensorId={sensorId}", ex);
        }
    }

    public async Task<List<AlarmInfoDto>> GetActiveAlarmsAsync()
    {
        var records = await _databaseService.GetAlarmRecordsAsync(isAcknowledged: false);
        return records.Select(MapToAlarmInfo).ToList();
    }

    public async Task<List<AlarmInfoDto>> GetAlarmHistoryAsync(DateTime? startTime = null, DateTime? endTime = null)
    {
        var records = await _databaseService.GetAlarmRecordsAsync(startTime, endTime);
        return records.Select(MapToAlarmInfo).ToList();
    }

    public async Task AcknowledgeAlarmAsync(long alarmId, string acknowledgedBy)
    {
        await _databaseService.AcknowledgeAlarmAsync(alarmId, acknowledgedBy);

        var alarm = new AlarmInfoDto
        {
            AlarmId = alarmId,
            IsAcknowledged = true,
            AcknowledgedBy = acknowledgedBy,
            AcknowledgedTime = DateTime.Now
        };

        AlarmAcknowledged?.Invoke(this, alarm);
        LogHelper.Info($"报警已确认: ID={alarmId}, 操作人={acknowledgedBy}");
    }

    public void PlayAlarmSound()
    {
        try
        {
            var soundFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "Sounds", AppConstants.AlarmSoundFile);
            if (File.Exists(soundFile))
            {
                _soundPlayer?.Dispose();
                _soundPlayer = new SoundPlayer(soundFile);
                _soundPlayer.Play();
            }
        }
        catch (Exception ex)
        {
            LogHelper.Error("播放报警声音失败", ex);
        }
    }

    public void StopAlarmSound()
    {
        _soundPlayer?.Stop();
    }

    private bool ShouldTriggerAlarm(int sensorId, int delaySeconds)
    {
        if (delaySeconds <= 0) return true;

        if (_alarmDelays.TryGetValue(sensorId, out var lastAlarmTime))
        {
            if ((DateTime.Now - lastAlarmTime).TotalSeconds < delaySeconds)
            {
                return false;
            }
        }

        _alarmDelays[sensorId] = DateTime.Now;
        return true;
    }

    private AlarmType GetAlarmType(string alarmType)
    {
        return alarmType switch
        {
            "温度过高" => AlarmType.TemperatureHigh,
            "温度过低" => AlarmType.TemperatureLow,
            "湿度过高" => AlarmType.HumidityHigh,
            "湿度过低" => AlarmType.HumidityLow,
            _ => AlarmType.TemperatureHigh
        };
    }

    private AlarmInfoDto MapToAlarmInfo(AlarmRecord record)
    {
        return new AlarmInfoDto
        {
            AlarmId = record.Id,
            SensorName = record.Sensor?.Name ?? string.Empty,
            DeviceName = record.Sensor?.Device?.Name ?? string.Empty,
            AlarmType = record.AlarmType.ToString(),
            TriggerValue = record.TriggerValue,
            ThresholdValue = record.ThresholdValue,
            AlarmTime = record.AlarmTime,
            IsAcknowledged = record.IsAcknowledged,
            AcknowledgedBy = record.AcknowledgedBy,
            AcknowledgedTime = record.AcknowledgedTime
        };
    }

    private async Task<Sensor?> GetSensorAsync(int sensorId)
    {
        var devices = await _databaseService.GetDevicesAsync();
        return devices.SelectMany(d => d.Sensors).FirstOrDefault(s => s.Id == sensorId);
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _soundPlayer?.Dispose();
            _disposed = true;
        }
        GC.SuppressFinalize(this);
    }
}