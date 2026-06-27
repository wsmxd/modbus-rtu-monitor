using System.ComponentModel.DataAnnotations;

namespace 温湿度检测系统.Models.Entities;

public class SystemConfig
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string Key { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Value { get; set; }

    [MaxLength(200)]
    public string? Description { get; set; }
}