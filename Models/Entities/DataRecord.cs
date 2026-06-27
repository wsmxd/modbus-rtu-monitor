using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace 温湿度检测系统.Models.Entities;

public class DataRecord
{
    [Key]
    public long Id { get; set; }

    [Required]
    public int SensorId { get; set; }

    [ForeignKey(nameof(SensorId))]
    public Sensor Sensor { get; set; } = null!;

    [Required]
    public double Value { get; set; }

    public DateTime Timestamp { get; set; } = DateTime.Now;

    public bool IsAlarm { get; set; }
}