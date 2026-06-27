using Microsoft.EntityFrameworkCore;
using 温湿度检测系统.Models.Entities;

namespace 温湿度检测系统.Services.Database;

public class AppDbContext : DbContext
{
    public DbSet<Device> Devices { get; set; }
    public DbSet<Sensor> Sensors { get; set; }
    public DbSet<DataRecord> DataRecords { get; set; }
    public DbSet<AlarmRecord> AlarmRecords { get; set; }
    public DbSet<AlarmConfig> AlarmConfigs { get; set; }
    public DbSet<SystemConfig> SystemConfigs { get; set; }

    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Device>(entity =>
        {
            entity.HasIndex(e => e.SlaveAddress).IsUnique();
            entity.HasMany(e => e.Sensors)
                  .WithOne(s => s.Device)
                  .HasForeignKey(s => s.DeviceId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Sensor>(entity =>
        {
            entity.HasOne(s => s.AlarmConfig)
                  .WithOne(a => a.Sensor)
                  .HasForeignKey<AlarmConfig>(a => a.SensorId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<DataRecord>(entity =>
        {
            entity.HasIndex(e => e.Timestamp);
            entity.HasIndex(e => new { e.SensorId, e.Timestamp });
        });

        modelBuilder.Entity<AlarmRecord>(entity =>
        {
            entity.HasIndex(e => e.AlarmTime);
            entity.HasIndex(e => e.IsAcknowledged);
        });

        modelBuilder.Entity<SystemConfig>(entity =>
        {
            entity.HasIndex(e => e.Key).IsUnique();
        });

        SeedDefaultData(modelBuilder);
    }

    private void SeedDefaultData(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<SystemConfig>().HasData(
            new SystemConfig { Id = 1, Key = "SerialPort", Value = "COM1", Description = "串口号" },
            new SystemConfig { Id = 2, Key = "BaudRate", Value = "9600", Description = "波特率" },
            new SystemConfig { Id = 3, Key = "DataBits", Value = "8", Description = "数据位" },
            new SystemConfig { Id = 4, Key = "StopBits", Value = "1", Description = "停止位" },
            new SystemConfig { Id = 5, Key = "Parity", Value = "None", Description = "校验位" },
            new SystemConfig { Id = 6, Key = "PollingInterval", Value = "1000", Description = "采集间隔(毫秒)" },
            new SystemConfig { Id = 7, Key = "MaxRetryCount", Value = "3", Description = "最大重试次数" },
            new SystemConfig { Id = 8, Key = "Timeout", Value = "1000", Description = "超时时间(毫秒)" }
        );
    }
}