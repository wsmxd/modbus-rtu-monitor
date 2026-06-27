using Microsoft.EntityFrameworkCore;
using 温湿度检测系统.Helpers;
using 温湿度检测系统.Models.Entities;

namespace 温湿度检测系统.Services.Database;

public class DatabaseService : IDatabaseService
{
    private readonly AppDbContext _context;

    public DatabaseService(AppDbContext context)
    {
        _context = context;
    }

    public async Task InitializeAsync()
    {
        try
        {
            await _context.Database.EnsureCreatedAsync();
            LogHelper.Info("数据库初始化成功");
        }
        catch (Exception ex)
        {
            LogHelper.Error("数据库初始化失败", ex);
            throw;
        }
    }

    public async Task<List<Device>> GetDevicesAsync()
    {
        return await _context.Devices
            .Include(d => d.Sensors)
            .OrderBy(d => d.Id)
            .ToListAsync();
    }

    public async Task<Device?> GetDeviceAsync(int deviceId)
    {
        return await _context.Devices
            .Include(d => d.Sensors)
            .FirstOrDefaultAsync(d => d.Id == deviceId);
    }

    public async Task<Device> AddDeviceAsync(Device device)
    {
        device.CreatedTime = DateTime.Now;
        _context.Devices.Add(device);
        await _context.SaveChangesAsync();
        LogHelper.Info($"添加设备: {device.Name}, 地址: {device.SlaveAddress}");
        return device;
    }

    public async Task UpdateDeviceAsync(Device device)
    {
        _context.Entry(device).State = EntityState.Modified;
        await _context.SaveChangesAsync();
        LogHelper.Info($"更新设备: {device.Name}");
    }

    public async Task DeleteDeviceAsync(int deviceId)
    {
        var device = await _context.Devices.FindAsync(deviceId);
        if (device != null)
        {
            _context.Devices.Remove(device);
            await _context.SaveChangesAsync();
            LogHelper.Info($"删除设备: {device.Name}");
        }
    }

    public async Task<List<Sensor>> GetSensorsAsync(int deviceId)
    {
        return await _context.Sensors
            .Where(s => s.DeviceId == deviceId)
            .OrderBy(s => s.Id)
            .ToListAsync();
    }

    public async Task<Sensor> AddSensorAsync(Sensor sensor)
    {
        _context.Sensors.Add(sensor);
        await _context.SaveChangesAsync();
        LogHelper.Info($"添加传感器: {sensor.Name}, 设备ID: {sensor.DeviceId}");
        return sensor;
    }

    public async Task UpdateSensorAsync(Sensor sensor)
    {
        _context.Entry(sensor).State = EntityState.Modified;
        await _context.SaveChangesAsync();
        LogHelper.Info($"更新传感器: {sensor.Name}");
    }

    public async Task DeleteSensorAsync(int sensorId)
    {
        var sensor = await _context.Sensors.FindAsync(sensorId);
        if (sensor != null)
        {
            _context.Sensors.Remove(sensor);
            await _context.SaveChangesAsync();
            LogHelper.Info($"删除传感器: {sensor.Name}");
        }
    }

    public async Task AddDataRecordAsync(DataRecord record)
    {
        _context.DataRecords.Add(record);
        await _context.SaveChangesAsync();
    }

    public async Task<List<DataRecord>> GetDataRecordsAsync(int sensorId, DateTime startTime, DateTime endTime, int pageSize = 100, int pageNumber = 1)
    {
        return await _context.DataRecords
            .Where(r => r.SensorId == sensorId && r.Timestamp >= startTime && r.Timestamp <= endTime)
            .OrderByDescending(r => r.Timestamp)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    public async Task<int> GetDataRecordsCountAsync(int sensorId, DateTime startTime, DateTime endTime)
    {
        return await _context.DataRecords
            .CountAsync(r => r.SensorId == sensorId && r.Timestamp >= startTime && r.Timestamp <= endTime);
    }

    public async Task<AlarmConfig?> GetAlarmConfigAsync(int sensorId)
    {
        return await _context.AlarmConfigs
            .FirstOrDefaultAsync(a => a.SensorId == sensorId);
    }

    public async Task<AlarmConfig> SaveAlarmConfigAsync(AlarmConfig config)
    {
        var existing = await _context.AlarmConfigs
            .FirstOrDefaultAsync(a => a.SensorId == config.SensorId);

        if (existing != null)
        {
            existing.HighLimit = config.HighLimit;
            existing.LowLimit = config.LowLimit;
            existing.EnableHighAlarm = config.EnableHighAlarm;
            existing.EnableLowAlarm = config.EnableLowAlarm;
            existing.AlarmDelaySeconds = config.AlarmDelaySeconds;
            existing.EnableSoundAlarm = config.EnableSoundAlarm;
            existing.EnablePopupAlarm = config.EnablePopupAlarm;
            await _context.SaveChangesAsync();
            return existing;
        }
        else
        {
            _context.AlarmConfigs.Add(config);
            await _context.SaveChangesAsync();
            return config;
        }
    }

    public async Task AddAlarmRecordAsync(AlarmRecord record)
    {
        record.AlarmTime = DateTime.Now;
        _context.AlarmRecords.Add(record);
        await _context.SaveChangesAsync();
    }

    public async Task<List<AlarmRecord>> GetAlarmRecordsAsync(DateTime? startTime = null, DateTime? endTime = null, bool? isAcknowledged = null)
    {
        var query = _context.AlarmRecords
            .Include(a => a.Sensor)
            .ThenInclude(s => s.Device)
            .AsQueryable();

        if (startTime.HasValue)
            query = query.Where(a => a.AlarmTime >= startTime.Value);

        if (endTime.HasValue)
            query = query.Where(a => a.AlarmTime <= endTime.Value);

        if (isAcknowledged.HasValue)
            query = query.Where(a => a.IsAcknowledged == isAcknowledged.Value);

        return await query
            .OrderByDescending(a => a.AlarmTime)
            .ToListAsync();
    }

    public async Task AcknowledgeAlarmAsync(long alarmId, string acknowledgedBy)
    {
        var alarm = await _context.AlarmRecords.FindAsync(alarmId);
        if (alarm != null)
        {
            alarm.IsAcknowledged = true;
            alarm.AcknowledgedTime = DateTime.Now;
            alarm.AcknowledgedBy = acknowledgedBy;
            await _context.SaveChangesAsync();
            LogHelper.Info($"确认报警: ID={alarmId}, 操作人={acknowledgedBy}");
        }
    }

    public async Task<string?> GetConfigValueAsync(string key)
    {
        var config = await _context.SystemConfigs
            .FirstOrDefaultAsync(c => c.Key == key);
        return config?.Value;
    }

    public async Task SaveConfigValueAsync(string key, string value)
    {
        var config = await _context.SystemConfigs
            .FirstOrDefaultAsync(c => c.Key == key);

        if (config != null)
        {
            config.Value = value;
        }
        else
        {
            _context.SystemConfigs.Add(new SystemConfig { Key = key, Value = value });
        }

        await _context.SaveChangesAsync();
    }
}