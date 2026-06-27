using 温湿度检测系统.Models.Entities;

namespace 温湿度检测系统.Services.Database;

public interface IDatabaseService
{
    Task InitializeAsync();
    Task<List<Device>> GetDevicesAsync();
    Task<Device?> GetDeviceAsync(int deviceId);
    Task<Device> AddDeviceAsync(Device device);
    Task UpdateDeviceAsync(Device device);
    Task DeleteDeviceAsync(int deviceId);
    Task<List<Sensor>> GetSensorsAsync(int deviceId);
    Task<Sensor> AddSensorAsync(Sensor sensor);
    Task UpdateSensorAsync(Sensor sensor);
    Task DeleteSensorAsync(int sensorId);
    Task AddDataRecordAsync(DataRecord record);
    Task<List<DataRecord>> GetDataRecordsAsync(int sensorId, DateTime startTime, DateTime endTime, int pageSize = 100, int pageNumber = 1);
    Task<int> GetDataRecordsCountAsync(int sensorId, DateTime startTime, DateTime endTime);
    Task<AlarmConfig?> GetAlarmConfigAsync(int sensorId);
    Task<AlarmConfig> SaveAlarmConfigAsync(AlarmConfig config);
    Task AddAlarmRecordAsync(AlarmRecord record);
    Task<List<AlarmRecord>> GetAlarmRecordsAsync(DateTime? startTime = null, DateTime? endTime = null, bool? isAcknowledged = null);
    Task AcknowledgeAlarmAsync(long alarmId, string acknowledgedBy);
    Task<string?> GetConfigValueAsync(string key);
    Task SaveConfigValueAsync(string key, string value);
}