namespace 温湿度检测系统.Models.DTOs;

public class AlarmInfoDto
{
    public long AlarmId { get; set; }
    public string DeviceName { get; set; } = string.Empty;
    public string SensorName { get; set; } = string.Empty;
    public string AlarmType { get; set; } = string.Empty;
    public double TriggerValue { get; set; }
    public double ThresholdValue { get; set; }
    public string Unit { get; set; } = string.Empty;
    public DateTime AlarmTime { get; set; }
    public bool IsAcknowledged { get; set; }
    public string? AcknowledgedBy { get; set; }
    public DateTime? AcknowledgedTime { get; set; }
}