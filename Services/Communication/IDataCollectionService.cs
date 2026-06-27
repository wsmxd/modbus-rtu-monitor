using 温湿度检测系统.Models.DTOs;

namespace 温湿度检测系统.Services.Communication;

public interface IDataCollectionService : IDisposable
{
    bool IsRunning { get; }
    event EventHandler<DeviceStatusDto>? DataUpdated;
    event EventHandler<string>? StatusChanged;

    Task StartAsync();
    Task StopAsync();
    Task<List<DeviceStatusDto>> GetCurrentDataAsync();
}