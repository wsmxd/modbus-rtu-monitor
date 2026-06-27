using System.Timers;
using 温湿度检测系统.Helpers;
using 温湿度检测系统.Models.DTOs;
using 温湿度检测系统.Models.Entities;
using 温湿度检测系统.Services.Database;

namespace 温湿度检测系统.Services.Communication;

public class DataCollectionService : IDataCollectionService
{
    private readonly IModbusService _modbusService;
    private readonly IDatabaseService _databaseService;
    private System.Timers.Timer? _pollingTimer;
    private List<Device>? _devices;
    private readonly Dictionary<int, DeviceStatusDto> _currentData = new();
    private bool _disposed;

    public bool IsRunning => _pollingTimer?.Enabled ?? false;
    public bool IsConnected => _modbusService.IsConnected;

    public event EventHandler<DeviceStatusDto>? DataUpdated;
    public event EventHandler<string>? StatusChanged;
    public event EventHandler<bool>? ConnectionStateChanged;

    public DataCollectionService(IModbusService modbusService, IDatabaseService databaseService)
    {
        _modbusService = modbusService;
        _databaseService = databaseService;
    }

    public async Task StartAsync()
    {
        try
        {
            _devices = await _databaseService.GetDevicesAsync();

            if (_devices == null || _devices.Count == 0)
            {
                OnStatusChanged("没有配置设备，无法启动采集");
                return;
            }

            var portName = await _databaseService.GetConfigValueAsync("SerialPort") ?? "COM1";
            var baudRate = int.Parse(await _databaseService.GetConfigValueAsync("BaudRate") ?? "9600");
            var dataBits = int.Parse(await _databaseService.GetConfigValueAsync("DataBits") ?? "8");
            var stopBits = int.Parse(await _databaseService.GetConfigValueAsync("StopBits") ?? "1");
            var parity = await _databaseService.GetConfigValueAsync("Parity") ?? "None";

            var connected = await _modbusService.ConnectAsync(portName, baudRate, dataBits, stopBits, parity);
            if (!connected)
            {
                OnStatusChanged("串口连接失败");
                OnConnectionStateChanged(false);
                return;
            }

            OnConnectionStateChanged(true);
            var interval = int.Parse(await _databaseService.GetConfigValueAsync("PollingInterval") ?? "1000");

            _pollingTimer = new System.Timers.Timer(interval);
            _pollingTimer.Elapsed += PollingTimer_Elapsed;
            _pollingTimer.AutoReset = true;
            _pollingTimer.Start();

            OnStatusChanged("数据采集已启动");
            LogHelper.Info("数据采集服务已启动");
        }
        catch (Exception ex)
        {
            LogHelper.Error("启动数据采集服务失败", ex);
            OnStatusChanged($"启动失败: {ex.Message}");
        }
    }

    public Task StopAsync()
    {
        return Task.Run(() =>
        {
            _pollingTimer?.Stop();
            _pollingTimer?.Dispose();
            _pollingTimer = null;

            _modbusService.DisconnectAsync();
            OnConnectionStateChanged(false);

            OnStatusChanged("数据采集已停止");
            LogHelper.Info("数据采集服务已停止");
        });
    }

    public Task<List<DeviceStatusDto>> GetCurrentDataAsync()
    {
        return Task.FromResult(_currentData.Values.ToList());
    }

    private async void PollingTimer_Elapsed(object? sender, ElapsedEventArgs e)
    {
        if (_devices == null) return;

        foreach (var device in _devices.Where(d => d.IsEnabled))
        {
            try
            {
                var sensors = device.Sensors.Where(s => s.IsEnabled).ToList();
                if (sensors.Count == 0) continue;

                var values = await _modbusService.ReadMultipleRegistersAsync(
                    device.SlaveAddress,
                    0,
                    (ushort)sensors.Count);

                device.LastCommunicationTime = DateTime.Now;
                device.IsOnline = true;

                var statusDto = new DeviceStatusDto
                {
                    DeviceId = device.Id,
                    DeviceName = device.Name,
                    SlaveAddress = device.SlaveAddress,
                    IsOnline = true,
                    LastCommunicationTime = device.LastCommunicationTime
                };

                for (int i = 0; i < sensors.Count && i < values.Length; i++)
                {
                    var sensor = sensors[i];
                    var value = values[i];

                    if (value.HasValue)
                    {
                        var processedValue = value.Value * sensor.ScaleFactor + sensor.Offset;

                        var dataRecord = new DataRecord
                        {
                            SensorId = sensor.Id,
                            Value = processedValue,
                            Timestamp = DateTime.Now
                        };

                        await _databaseService.AddDataRecordAsync(dataRecord);

                        statusDto.Sensors.Add(new SensorDataDto
                        {
                            SensorId = sensor.Id,
                            SensorName = sensor.Name,
                            SensorType = sensor.Type.ToString(),
                            CurrentValue = processedValue,
                            Unit = sensor.Unit,
                            Timestamp = DateTime.Now
                        });
                    }
                }

                _currentData[device.Id] = statusDto;
                DataUpdated?.Invoke(this, statusDto);

                await _databaseService.UpdateDeviceAsync(device);
            }
            catch (Exception ex)
            {
                device.IsOnline = false;
                LogHelper.Error($"采集设备 {device.Name} 数据失败", ex);

                var statusDto = new DeviceStatusDto
                {
                    DeviceId = device.Id,
                    DeviceName = device.Name,
                    SlaveAddress = device.SlaveAddress,
                    IsOnline = false
                };

                _currentData[device.Id] = statusDto;
                DataUpdated?.Invoke(this, statusDto);
            }
        }
    }

    private void OnStatusChanged(string message)
    {
        StatusChanged?.Invoke(this, message);
    }

    private void OnConnectionStateChanged(bool isConnected)
    {
        ConnectionStateChanged?.Invoke(this, isConnected);
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _pollingTimer?.Dispose();
            _modbusService?.Dispose();
            _disposed = true;
        }
        GC.SuppressFinalize(this);
    }
}