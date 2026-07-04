using System.Threading;
using System.Timers;
using 温湿度检测系统.Common;
using 温湿度检测系统.Helpers;
using 温湿度检测系统.Models.DTOs;
using 温湿度检测系统.Models.Entities;
using 温湿度检测系统.Services.Alarm;
using 温湿度检测系统.Services.Database;

namespace 温湿度检测系统.Services.Communication;

public class DataCollectionService : IDataCollectionService
{
    private readonly IModbusService _modbusService;
    private readonly IDatabaseService _databaseService;
    private readonly IAlarmService _alarmService;
    private System.Timers.Timer? _pollingTimer;
    private List<Device>? _devices;
    private readonly Dictionary<int, DeviceStatusDto> _currentData = new();
    private readonly SemaphoreSlim _pollingGate = new(1, 1);
    private bool _disposed;

    public bool IsRunning => _pollingTimer?.Enabled ?? false;
    public bool IsConnected => _modbusService.IsConnected;

    public event EventHandler<DeviceStatusDto>? DataUpdated;
    public event EventHandler<string>? StatusChanged;
    public event EventHandler<bool>? ConnectionStateChanged;

    public DataCollectionService(IModbusService modbusService, IDatabaseService databaseService, IAlarmService alarmService)
    {
        _modbusService = modbusService;
        _databaseService = databaseService;
        _alarmService = alarmService;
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
            var interval = int.Parse(await _databaseService.GetConfigValueAsync("PollingInterval") ?? "1000");
            var timeout = int.Parse(await _databaseService.GetConfigValueAsync("Timeout") ?? AppConstants.Modbus.DefaultTimeout.ToString());
            var maxRetryCount = int.Parse(await _databaseService.GetConfigValueAsync("MaxRetryCount") ?? AppConstants.Modbus.MaxRetryCount.ToString());

            var connected = await _modbusService.ConnectAsync(portName, baudRate, dataBits, stopBits, parity, timeout, maxRetryCount);
            if (!connected)
            {
                OnStatusChanged("串口连接失败");
                OnConnectionStateChanged(false);
                return;
            }

            OnConnectionStateChanged(true);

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
        return StopInternalAsync();
    }

    private async Task StopInternalAsync()
    {
        _pollingTimer?.Stop();
        _pollingTimer?.Dispose();
        _pollingTimer = null;

        await _modbusService.DisconnectAsync();
        OnConnectionStateChanged(false);

        OnStatusChanged("数据采集已停止");
        LogHelper.Info("数据采集服务已停止");
    }

    public Task<List<DeviceStatusDto>> GetCurrentDataAsync()
    {
        return Task.FromResult(_currentData.Values.ToList());
    }

    private async void PollingTimer_Elapsed(object? sender, ElapsedEventArgs e)
    {
        if (_devices == null) return;

        if (!await _pollingGate.WaitAsync(0))
        {
            return;
        }

        try
        {
            foreach (var device in _devices.Where(d => d.IsEnabled))
            {
                try
                {
                    var sensors = device.Sensors
                        .Where(s => s.IsEnabled)
                        .OrderBy(s => s.RegisterAddress)
                        .ToList();
                    if (sensors.Count == 0) continue;

                    var statusDto = new DeviceStatusDto
                    {
                        DeviceId = device.Id,
                        DeviceName = device.Name,
                        SlaveAddress = device.SlaveAddress,
                        IsOnline = true,
                        LastCommunicationTime = DateTime.Now
                    };

                    foreach (var sensorGroup in GroupContiguousSensors(sensors))
                    {
                        double?[] values = sensorGroup.Count == 1
                            ? new[] { await _modbusService.ReadRegisterAsync(device.SlaveAddress, sensorGroup[0].RegisterAddress) }
                            : await _modbusService.ReadMultipleRegistersAsync(device.SlaveAddress, sensorGroup[0].RegisterAddress, (ushort)sensorGroup.Count);

                        for (int i = 0; i < sensorGroup.Count; i++)
                        {
                            var sensor = sensorGroup[i];
                            var rawValue = values[i];
                            if (!rawValue.HasValue)
                            {
                                continue;
                            }

                            var processedValue = rawValue.Value * sensor.ScaleFactor + sensor.Offset;
                            var isAlarm = await CheckAlarmAsync(sensor.Id, processedValue);

                            var dataRecord = new DataRecord
                            {
                                SensorId = sensor.Id,
                                Value = processedValue,
                                Timestamp = DateTime.Now,
                                IsAlarm = isAlarm
                            };

                            await _databaseService.AddDataRecordAsync(dataRecord);

                            statusDto.Sensors.Add(new SensorDataDto
                            {
                                SensorId = sensor.Id,
                                SensorName = sensor.Name,
                                SensorType = sensor.Type.ToString(),
                                CurrentValue = processedValue,
                                Unit = sensor.Unit,
                                Timestamp = DateTime.Now,
                                IsAlarm = isAlarm
                            });
                        }
                    }

                    device.LastCommunicationTime = DateTime.Now;
                    device.IsOnline = true;
                    statusDto.LastCommunicationTime = device.LastCommunicationTime;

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
        finally
        {
            _pollingGate.Release();
        }
    }

    private static List<List<Sensor>> GroupContiguousSensors(IReadOnlyList<Sensor> sensors)
    {
        var groups = new List<List<Sensor>>();

        foreach (var sensor in sensors)
        {
            if (groups.Count == 0)
            {
                groups.Add(new List<Sensor> { sensor });
                continue;
            }

            var currentGroup = groups[^1];
            var lastSensor = currentGroup[^1];

            if (sensor.RegisterAddress == lastSensor.RegisterAddress + 1)
            {
                currentGroup.Add(sensor);
            }
            else
            {
                groups.Add(new List<Sensor> { sensor });
            }
        }

        return groups;
    }

    private void OnStatusChanged(string message)
    {
        StatusChanged?.Invoke(this, message);
    }

    private void OnConnectionStateChanged(bool isConnected)
    {
        ConnectionStateChanged?.Invoke(this, isConnected);
    }

    private async Task<bool> CheckAlarmAsync(int sensorId, double value)
    {
        try
        {
            var config = await _databaseService.GetAlarmConfigAsync(sensorId);
            if (config == null) return false;

            if (config.EnableHighAlarm && config.HighLimit.HasValue && value > config.HighLimit.Value)
            {
                await _alarmService.CheckAlarmAsync(sensorId, value);
                return true;
            }

            if (config.EnableLowAlarm && config.LowLimit.HasValue && value < config.LowLimit.Value)
            {
                await _alarmService.CheckAlarmAsync(sensorId, value);
                return true;
            }

            return false;
        }
        catch (Exception ex)
        {
            LogHelper.Error($"检查报警失败: SensorId={sensorId}", ex);
            return false;
        }
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _pollingTimer?.Dispose();
            _pollingGate.Dispose();
            _modbusService?.Dispose();
            _disposed = true;
        }
        GC.SuppressFinalize(this);
    }
}