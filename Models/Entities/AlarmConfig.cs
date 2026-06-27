using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace 温湿度检测系统.Models.Entities;

public class AlarmConfig
{
    [Key]
    public int Id { get; set; }

    [Required]
    public int SensorId { get; set; }

    [ForeignKey(nameof(SensorId))]
    public Sensor Sensor { get; set; } = null!;

    public double? HighLimit { get; set; }

    public double? LowLimit { get; set; }

    public bool EnableHighAlarm { get; set; } = true;

    public bool EnableLowAlarm { get; set; } = true;

    public int AlarmDelaySeconds { get; set; } = 0;

    public bool EnableSoundAlarm { get; set; } = true;

    public bool EnablePopupAlarm { get; set; } = true;
}