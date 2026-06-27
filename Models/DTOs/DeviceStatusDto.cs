namespace 温湿度检测系统.Models.DTOs;

public class DeviceStatusDto
{
    public int DeviceId { get; set; }
    public string DeviceName { get; set; } = string.Empty;
    public byte SlaveAddress { get; set; }
    public bool IsOnline { get; set; }
    public DateTime? LastCommunicationTime { get; set; }
    public List<SensorDataDto> Sensors { get; set; } = new();
}

public class SensorDataDto
{
    public int SensorId { get; set; }
    public string SensorName { get; set; } = string.Empty;
    public string SensorType { get; set; } = string.Empty;
    public double CurrentValue { get; set; }
    public string Unit { get; set; } = string.Empty;
    public bool IsAlarm { get; set; }
    public DateTime Timestamp { get; set; }
}