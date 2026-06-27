namespace 温湿度检测系统.Services.Communication;

public interface IModbusService : IDisposable
{
    bool IsConnected { get; }
    string PortName { get; }
    event EventHandler<CommunicationEventArgs>? DataReceived;
    event EventHandler<CommunicationEventArgs>? CommunicationError;

    Task<bool> ConnectAsync(string portName, int baudRate = 9600, int dataBits = 8, int stopBits = 1, string parity = "None");
    Task DisconnectAsync();
    Task<double?> ReadRegisterAsync(byte slaveAddress, ushort registerAddress);
    Task<double?[]> ReadMultipleRegistersAsync(byte slaveAddress, ushort startAddress, ushort count);
    Task<bool> WriteRegisterAsync(byte slaveAddress, ushort registerAddress, double value);
}

public class CommunicationEventArgs : EventArgs
{
    public byte SlaveAddress { get; set; }
    public ushort RegisterAddress { get; set; }
    public double? Value { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.Now;
}