using System.IO;
using System.IO.Ports;
using 温湿度检测系统.Common;
using 温湿度检测系统.Helpers;

namespace 温湿度检测系统.Services.Communication;

public class ModbusService : IModbusService
{
    private SerialPort? _serialPort;
    private readonly object _lock = new();
    private int _timeoutMs = AppConstants.Modbus.DefaultTimeout;
    private int _maxRetryCount = AppConstants.Modbus.MaxRetryCount;
    private bool _disposed;

    public bool IsConnected => _serialPort?.IsOpen ?? false;
    public string PortName { get; private set; } = string.Empty;

    public event EventHandler<CommunicationEventArgs>? DataReceived;
    public event EventHandler<CommunicationEventArgs>? CommunicationError;

    public Task<bool> ConnectAsync(
        string portName,
        int baudRate = 9600,
        int dataBits = 8,
        int stopBits = 1,
        string parity = "None",
        int timeoutMs = AppConstants.Modbus.DefaultTimeout,
        int maxRetryCount = AppConstants.Modbus.MaxRetryCount)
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

                    _timeoutMs = Math.Max(1, timeoutMs);
                    _maxRetryCount = Math.Max(1, maxRetryCount);

                    _serialPort = new SerialPort(portName, baudRate, GetParity(parity), dataBits, GetStopBits(stopBits))
                    {
                        ReadTimeout = _timeoutMs,
                        WriteTimeout = _timeoutMs,
                        ReadBufferSize = 256,
                        WriteBufferSize = 256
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
            return ExecuteWithRetry(() =>
            {
                lock (_lock)
                {
                    EnsureConnected();

                    byte[] request = CreateReadRequest(slaveAddress, registerAddress, 1);
                    byte[] response = SendRequestAndReadResponse(request, slaveAddress, 0x03);
                    ValidateReadFrame(response, slaveAddress, 0x03, 1);

                    ushort rawValue = (ushort)((response[3] << 8) | response[4]);

                    OnDataReceived(slaveAddress, registerAddress, rawValue);
                    return (double?)rawValue;
                }
            }, $"读取寄存器失败: 地址={slaveAddress}, 寄存器={registerAddress}", slaveAddress, registerAddress, onFinalFailure: true, fallbackValueFactory: () => (double?)null);
        });
    }

    public Task<double?[]> ReadMultipleRegistersAsync(byte slaveAddress, ushort startAddress, ushort count)
    {
        return Task.Run(() =>
        {
            return ExecuteWithRetry(() =>
            {
                lock (_lock)
                {
                    EnsureConnected();

                    byte[] request = CreateReadRequest(slaveAddress, startAddress, count);
                    byte[] response = SendRequestAndReadResponse(request, slaveAddress, 0x03);
                    ValidateReadFrame(response, slaveAddress, 0x03, count);

                    double?[] values = new double?[count];
                    for (int i = 0; i < count; i++)
                    {
                        int offset = 3 + i * 2;
                        ushort rawValue = (ushort)((response[offset] << 8) | response[offset + 1]);
                        values[i] = rawValue;
                    }

                    return values;
                }
            }, $"读取多个寄存器失败: 地址={slaveAddress}, 起始={startAddress}, 数量={count}", slaveAddress, startAddress, onFinalFailure: true, fallbackValueFactory: () => new double?[count]);
        });
    }

    public Task<bool> WriteRegisterAsync(byte slaveAddress, ushort registerAddress, double value)
    {
        return Task.Run(() =>
        {
            return ExecuteWithRetry(() =>
            {
                lock (_lock)
                {
                    EnsureConnected();

                    ushort rawValue = (ushort)(value * 10);
                    byte[] request = CreateWriteRequest(slaveAddress, registerAddress, rawValue);
                    byte[] response = SendRequestAndReadResponse(request, slaveAddress, 0x06);
                    ValidateWriteFrame(response, slaveAddress, registerAddress, rawValue);

                    LogHelper.Info($"写入寄存器成功: 地址={slaveAddress}, 寄存器={registerAddress}, 值={value}");
                    return true;
                }
            }, $"写入寄存器失败: 地址={slaveAddress}, 寄存器={registerAddress}", slaveAddress, registerAddress, onFinalFailure: true, fallbackValueFactory: () => false);
        });
    }

    private T ExecuteWithRetry<T>(Func<T> operation, string errorMessage, byte slaveAddress, ushort registerAddress, bool onFinalFailure, Func<T>? fallbackValueFactory = null)
    {
        Exception? lastException = null;

        for (int attempt = 1; attempt <= _maxRetryCount; attempt++)
        {
            try
            {
                return operation();
            }
            catch (Exception ex) when (ShouldRetry(ex) && attempt < _maxRetryCount)
            {
                lastException = ex;
                LogHelper.Info($"{errorMessage}，第 {attempt} 次重试: {ex.Message}");
                Thread.Sleep(Math.Min(100 * attempt, _timeoutMs));
            }
            catch (Exception ex)
            {
                lastException = ex;
                break;
            }
        }

        if (onFinalFailure)
        {
            LogHelper.Error(errorMessage, lastException ?? new Exception("未知通信错误"));
            OnCommunicationError(slaveAddress, registerAddress, lastException?.Message ?? errorMessage);
        }

        if (fallbackValueFactory != null)
        {
            return fallbackValueFactory();
        }

        throw lastException ?? new InvalidOperationException(errorMessage);
    }

    private bool ShouldRetry(Exception ex)
    {
        return ex is TimeoutException or IOException or InvalidDataException;
    }

    private void EnsureConnected()
    {
        if (!IsConnected || _serialPort == null)
        {
            throw new InvalidOperationException("串口未连接");
        }
    }

    private byte[] SendRequestAndReadResponse(byte[] request, byte slaveAddress, byte functionCode)
    {
        if (_serialPort == null)
        {
            throw new InvalidOperationException("串口未连接");
        }

        _serialPort.DiscardInBuffer();
        _serialPort.DiscardOutBuffer();
        _serialPort.Write(request, 0, request.Length);

        var header = ReadExactBytes(3);
        if (header[0] != slaveAddress)
        {
            throw new InvalidDataException("响应地址不匹配");
        }

        if (header[1] == (byte)(functionCode | 0x80))
        {
            var exceptionFrame = new byte[5];
            Array.Copy(header, exceptionFrame, 3);
            var tail = ReadExactBytes(2);
            Array.Copy(tail, 0, exceptionFrame, 3, 2);
            ValidateCrc(exceptionFrame);
            throw new InvalidOperationException($"设备返回错误码: {exceptionFrame[2]:X2}");
        }

        if (header[1] != functionCode)
        {
            throw new InvalidDataException($"响应功能码不匹配: {header[1]:X2}");
        }

        int totalLength = functionCode == 0x06 ? 8 : header[2] + 5;
        if (totalLength < 5)
        {
            throw new InvalidDataException("响应数据长度无效");
        }

        var response = new byte[totalLength];
        Array.Copy(header, response, 3);

        var remaining = ReadExactBytes(totalLength - 3);
        Array.Copy(remaining, 0, response, 3, remaining.Length);

        ValidateCrc(response);
        return response;
    }

    private byte[] ReadExactBytes(int count)
    {
        if (_serialPort == null)
        {
            throw new InvalidOperationException("串口未连接");
        }

        var buffer = new byte[count];
        var offset = 0;

        while (offset < count)
        {
            var value = _serialPort.ReadByte();
            buffer[offset++] = (byte)value;
        }

        return buffer;
    }

    private void ValidateReadFrame(byte[] response, byte slaveAddress, byte functionCode, ushort quantity)
    {
        var expectedLength = 5 + quantity * 2;
        if (response.Length != expectedLength)
        {
            throw new InvalidDataException("响应数据不完整");
        }

        if (response[0] != slaveAddress)
        {
            throw new InvalidDataException("响应地址不匹配");
        }

        if (response[1] != functionCode)
        {
            throw new InvalidDataException($"响应功能码不匹配: {response[1]:X2}");
        }

        if (response[2] != quantity * 2)
        {
            throw new InvalidDataException("响应字节数不匹配");
        }

        ValidateCrc(response);
    }

    private void ValidateWriteFrame(byte[] response, byte slaveAddress, ushort registerAddress, ushort value)
    {
        if (response.Length != 8)
        {
            throw new InvalidDataException("响应数据不完整");
        }

        if (response[0] != slaveAddress)
        {
            throw new InvalidDataException("响应地址不匹配");
        }

        if (response[1] != 0x06)
        {
            throw new InvalidDataException($"响应功能码不匹配: {response[1]:X2}");
        }

        if (response[2] != (byte)(registerAddress >> 8) || response[3] != (byte)(registerAddress & 0xFF) || response[4] != (byte)(value >> 8) || response[5] != (byte)(value & 0xFF))
        {
            throw new InvalidDataException("写入回显数据不匹配");
        }

        ValidateCrc(response);
    }

    private void ValidateCrc(byte[] data)
    {
        if (data.Length < 3)
        {
            throw new InvalidDataException("响应数据长度无效");
        }

        ushort expectedCrc = (ushort)(data[^2] | (data[^1] << 8));
        ushort actualCrc = CalculateCrc(data, data.Length - 2);

        if (expectedCrc != actualCrc)
        {
            throw new InvalidDataException("CRC校验失败");
        }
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