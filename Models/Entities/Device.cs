using System.ComponentModel.DataAnnotations;

namespace 温湿度检测系统.Models.Entities;

public class Device
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string Name { get; set; } = string.Empty;

    [Required]
    public byte SlaveAddress { get; set; }

    [MaxLength(200)]
    public string? Description { get; set; }

    public bool IsEnabled { get; set; } = true;

    public DateTime CreatedTime { get; set; } = DateTime.Now;

    public DateTime? LastCommunicationTime { get; set; }

    public bool IsOnline { get; set; }

    public ICollection<Sensor> Sensors { get; set; } = new List<Sensor>();
}