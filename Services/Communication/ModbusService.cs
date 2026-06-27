using System.IO.Ports;
using 温湿度检测系统.Common;
using 温湿度检测系统.Helpers;

namespace 温湿度检测系统.Services.Communication;

public class ModbusService : IModbusService
{
    private SerialPort? _serialPort;
    private readonly object _lock = new();
    private bool _disposed;

    public bool IsConnected => _serialPort?.IsOpen ?? false;
    public string PortName { get; private set; } = string.Empty;

    public event EventHandler<CommunicationEventArgs>? DataReceived;
    public event EventHandler<CommunicationEventArgs>? CommunicationError;

    public Task<bool> ConnectAsync(string portName, int baudRate = 9600, int dataBits = 8, int stopBits = 1, string parity = "None")
    {
        return Task.Run(() =>
        {
            try
            {
                lock (_lock)
                {
                    if (IsConnected)
                    {
                        Disconnect();
                    }

                    _serialPort = new SerialPort(portName, baudRate, GetParity(parity), dataBits, GetStopBits(stopBits))
                    {
                        ReadTimeout = AppConstants.Modbus.DefaultTimeout,
                        WriteTimeout = AppConstants.Modbus.DefaultTimeout
                    };

                    _serialPort.Open();
                    PortName = portName;

                    LogHelper.Info($"串口 {portName} 已连接，波特率: {baudRate}");
                    return true;
                }
            }
            catch (Exception ex)
            {
                LogHelper.Error($"串口 {portName} 连接失败", ex);
                OnCommunicationError(0, 0, ex.Message);
                return false;
            }
        });
    }

    public Task DisconnectAsync()
    {
        return Task.Run(() => Disconnect());
    }

    private void Disconnect()
    {
        lock (_lock)
        {
            if (_serialPort != null)
            {
                try
                {
                    if (_serialPort.IsOpen)
                    {
                        _serialPort.Close();
                    }
                    _serialPort.Dispose();
                    _serialPort = null;
                    LogHelper.Info("串口已断开");
                }
                catch (Exception ex)
                {
                    LogHelper.Error("断开串口时发生错误", ex);
                }
            }
        }
    }

    public Task<double?> ReadRegisterAsync(byte slaveAddress, ushort registerAddress)
    {
        return Task.Run(() =>
        {
            try
            {
                lock (_lock)
                {
                    if (!IsConnected || _serialPort == null)
                    {
                        throw new InvalidOperationException("串口未连接");
                    }

                    byte[] request = CreateReadRequest(slaveAddress, registerAddress, 1);
                    _serialPort.DiscardInBuffer();
                    _serialPort.Write(request, 0, request.Length);

                    Thread.Sleep(50);

                    byte[] response = new byte[256];
                    int bytesRead = _serialPort.Read(response, 0, response.Length);

                    if (bytesRead < 5)
                    {
                        throw new Exception("响应数据不完整");
                    }

                    if (response[0] != slaveAddress)
                    {
                        throw new Exception("响应地址不匹配");
                    }

                    if ((response[1] & 0x80) != 0)
                    {
                        throw new Exception($"设备返回错误码: {response[2]:X2}");
                    }

                    ushort rawValue = (ushort)((response[3] << 8) | response[4]);
                    double value = rawValue / 10.0;

                    OnDataReceived(slaveAddress, registerAddress, value);
                    return (double?)value;
                }
            }
            catch (Exception ex)
            {
                LogHelper.Error($"读取寄存器失败: 地址={slaveAddress}, 寄存器={registerAddress}", ex);
                OnCommunicationError(slaveAddress, registerAddress, ex.Message);
                return null;
            }
        });
    }

    public Task<double?[]> ReadMultipleRegistersAsync(byte slaveAddress, ushort startAddress, ushort count)
    {
        return Task.Run(() =>
        {
            try
            {
                lock (_lock)
                {
                    if (!IsConnected || _serialPort == null)
                    {
                        throw new InvalidOperationException("串口未连接");
                    }

                    byte[] request = CreateReadRequest(slaveAddress, startAddress, count);
                    _serialPort.DiscardInBuffer();
                    _serialPort.Write(request, 0, request.Length);

                    Thread.Sleep(50);

                    byte[] response = new byte[256];
                    int bytesRead = _serialPort.Read(response, 0, response.Length);

                    if (bytesRead < 3 + count * 2)
                    {
                        throw new Exception("响应数据不完整");
                    }

                    if (response[0] != slaveAddress)
                    {
                        throw new Exception("响应地址不匹配");
                    }

                    if ((response[1] & 0x80) != 0)
                    {
                        throw new Exception($"设备返回错误码: {response[2]:X2}");
                    }

                    double?[] values = new double?[count];
                    for (int i = 0; i < count; i++)
                    {
                        int offset = 3 + i * 2;
                        ushort rawValue = (ushort)((response[offset] << 8) | response[offset + 1]);
                        values[i] = rawValue / 10.0;
                    }

                    return values;
                }
            }
            catch (Exception ex)
            {
                LogHelper.Error($"读取多个寄存器失败: 地址={slaveAddress}, 起始={startAddress}, 数量={count}", ex);
                OnCommunicationError(slaveAddress, startAddress, ex.Message);
                return new double?[count];
            }
        });
    }

    public Task<bool> WriteRegisterAsync(byte slaveAddress, ushort registerAddress, double value)
    {
        return Task.Run(() =>
        {
            try
            {
                lock (_lock)
                {
                    if (!IsConnected || _serialPort == null)
                    {
                        throw new InvalidOperationException("串口未连接");
                    }

                    ushort rawValue = (ushort)(value * 10);
                    byte[] request = CreateWriteRequest(slaveAddress, registerAddress, rawValue);
                    _serialPort.DiscardInBuffer();
                    _serialPort.Write(request, 0, request.Length);

                    Thread.Sleep(50);

                    byte[] response = new byte[256];
                    int bytesRead = _serialPort.Read(response, 0, response.Length);

                    if (bytesRead < 8)
                    {
                        throw new Exception("响应数据不完整");
                    }

                    if (response[0] != slaveAddress)
                    {
                        throw new Exception("响应地址不匹配");
                    }

                    if ((response[1] & 0x80) != 0)
                    {
                        throw new Exception($"设备返回错误码: {response[2]:X2}");
                    }

                    LogHelper.Info($"写入寄存器成功: 地址={slaveAddress}, 寄存器={registerAddress}, 值={value}");
                    return true;
                }
            }
            catch (Exception ex)
            {
                LogHelper.Error($"写入寄存器失败: 地址={slaveAddress}, 寄存器={registerAddress}", ex);
                OnCommunicationError(slaveAddress, registerAddress, ex.Message);
                return false;
            }
        });
    }

    private byte[] CreateReadRequest(byte slaveAddress, ushort startAddress, ushort quantity)
    {
        byte[] request = new byte[8];
        request[0] = slaveAddress;
        request[1] = 0x03;
        request[2] = (byte)(startAddress >> 8);
        request[3] = (byte)(startAddress & 0xFF);
        request[4] = (byte)(quantity >> 8);
        request[5] = (byte)(quantity & 0xFF);

        ushort crc = CalculateCrc(request, 6);
        request[6] = (byte)(crc & 0xFF);
        request[7] = (byte)(crc >> 8);

        return request;
    }

    private byte[] CreateWriteRequest(byte slaveAddress, ushort registerAddress, ushort value)
    {
        byte[] request = new byte[8];
        request[0] = slaveAddress;
        request[1] = 0x06;
        request[2] = (byte)(registerAddress >> 8);
        request[3] = (byte)(registerAddress & 0xFF);
        request[4] = (byte)(value >> 8);
        request[5] = (byte)(value & 0xFF);

        ushort crc = CalculateCrc(request, 6);
        request[6] = (byte)(crc & 0xFF);
        request[7] = (byte)(crc >> 8);

        return request;
    }

    private ushort CalculateCrc(byte[] data, int length)
    {
        ushort crc = 0xFFFF;

        for (int i = 0; i < length; i++)
        {
            crc ^= data[i];

            for (int j = 0; j < 8; j++)
            {
                if ((crc & 0x0001) != 0)
                {
                    crc = (ushort)((crc >> 1) ^ 0xA001);
                }
                else
                {
                    crc = (ushort)(crc >> 1);
                }
            }
        }

        return crc;
    }

    private Parity GetParity(string parity)
    {
        return parity.ToLower() switch
        {
            "even" => Parity.Even,
            "odd" => Parity.Odd,
            "mark" => Parity.Mark,
            "space" => Parity.Space,
            _ => Parity.None
        };
    }

    private StopBits GetStopBits(int stopBits)
    {
        return stopBits switch
        {
            2 => StopBits.Two,
            1 => StopBits.One,
            _ => StopBits.One
        };
    }

    private void OnDataReceived(byte slaveAddress, ushort registerAddress, double value)
    {
        DataReceived?.Invoke(this, new CommunicationEventArgs
        {
            SlaveAddress = slaveAddress,
            RegisterAddress = registerAddress,
            Value = value
        });
    }

    private void OnCommunicationError(byte slaveAddress, ushort registerAddress, string errorMessage)
    {
        CommunicationError?.Invoke(this, new CommunicationEventArgs
        {
            SlaveAddress = slaveAddress,
            RegisterAddress = registerAddress,
            ErrorMessage = errorMessage
        });
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            Disconnect();
            _disposed = true;
        }
        GC.SuppressFinalize(this);
    }
}