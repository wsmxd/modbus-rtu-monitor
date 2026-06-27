namespace 温湿度检测系统.Common;

public static class AppConstants
{
    public const string AppName = "温湿度检测系统";
    public const string DatabaseName = "TemperatureHumidity.db";
    public const string LogFolder = "Logs";
    public const string ExportFolder = "Exports";
    public const string AlarmSoundFile = "alarm.wav";

    public static class Modbus
    {
        public const int DefaultBaudRate = 9600;
        public const int DefaultDataBits = 8;
        public const int DefaultStopBits = 1;
        public const int DefaultTimeout = 1000;
        public const int MaxRetryCount = 3;
    }

    public static class Registers
    {
        public const ushort TemperatureRegister = 0;
        public const ushort HumidityRegister = 1;
    }
}