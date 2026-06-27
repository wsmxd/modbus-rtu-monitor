using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace 温湿度检测系统.Models.Entities;

public class Sensor
{
    [Key]
    public int Id { get; set; }

    [Required]
    public int DeviceId { get; set; }

    [ForeignKey(nameof(DeviceId))]
    public Device Device { get; set; } = null!;

    [Required]
    [MaxLength(50)]
    public string Name { get; set; } = string.Empty;

    [Required]
    public SensorType Type { get; set; }

    public ushort RegisterAddress { get; set; }

    public double ScaleFactor { get; set; } = 1.0;

    public double Offset { get; set; } = 0.0;

    [MaxLength(50)]
    public string Unit { get; set; } = string.Empty;

    public bool IsEnabled { get; set; } = true;

    public ICollection<DataRecord> DataRecords { get; set; } = new List<DataRecord>();

    public AlarmConfig? AlarmConfig { get; set; }
}

public enum SensorType
{
    Temperature = 0,
    Humidity = 1
}