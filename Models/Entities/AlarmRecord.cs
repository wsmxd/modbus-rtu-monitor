using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace 温湿度检测系统.Models.Entities;

public class AlarmRecord
{
    [Key]
    public long Id { get; set; }

    [Required]
    public int SensorId { get; set; }

    [ForeignKey(nameof(SensorId))]
    public Sensor Sensor { get; set; } = null!;

    [Required]
    public AlarmType AlarmType { get; set; }

    [Required]
    public double TriggerValue { get; set; }

    [Required]
    public double ThresholdValue { get; set; }

    public DateTime AlarmTime { get; set; } = DateTime.Now;

    public DateTime? AcknowledgedTime { get; set; }

    [MaxLength(100)]
    public string? AcknowledgedBy { get; set; }

    public bool IsAcknowledged { get; set; }

    [MaxLength(500)]
    public string? Remark { get; set; }
}

public enum AlarmType
{
    TemperatureHigh = 0,
    TemperatureLow = 1,
    HumidityHigh = 2,
    HumidityLow = 3
}