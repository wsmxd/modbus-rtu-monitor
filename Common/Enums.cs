namespace 温湿度检测系统.Common;

public enum ConnectionStatus
{
    Disconnected = 0,
    Connected = 1,
    Error = 2
}

public enum ExportFormat
{
    Excel = 0,
    CSV = 1
}

public enum PageIndex
{
    Dashboard = 0,
    DeviceManager = 1,
    AlarmManager = 2,
    DataQuery = 3,
    Report = 4,
    Settings = 5
}