namespace 温湿度检测系统.Models.DTOs;

public class DataQueryDto
{
    public int? DeviceId { get; set; }
    public int? SensorId { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public int PageSize { get; set; } = 100;
    public int PageNumber { get; set; } = 1;
}

public class DataQueryResultDto
{
    public List<DataRecordDto> Records { get; set; } = new();
    public int TotalCount { get; set; }
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
}

public class DataRecordDto
{
    public long Id { get; set; }
    public string DeviceName { get; set; } = string.Empty;
    public string SensorName { get; set; } = string.Empty;
    public string SensorType { get; set; } = string.Empty;
    public double Value { get; set; }
    public string Unit { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public bool IsAlarm { get; set; }
}