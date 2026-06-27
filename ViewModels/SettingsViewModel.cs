using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using 温湿度检测系统.Helpers;
using 温湿度检测系统.Services.Database;

namespace 温湿度检测系统.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly IDatabaseService _databaseService;

    [ObservableProperty]
    private string _serialPort = "COM1";

    [ObservableProperty]
    private int _baudRate = 9600;

    [ObservableProperty]
    private int _dataBits = 8;

    [ObservableProperty]
    private int _stopBits = 1;

    [ObservableProperty]
    private string _parity = "None";

    [ObservableProperty]
    private int _pollingInterval = 1000;

    [ObservableProperty]
    private int _maxRetryCount = 3;

    [ObservableProperty]
    private int _timeout = 1000;

    [ObservableProperty]
    private List<string> _availablePorts = new();

    [ObservableProperty]
    private List<int> _availableBaudRates = new() { 1200, 2400, 4800, 9600, 19200, 38400, 57600, 115200 };

    [ObservableProperty]
    private List<int> _availableDataBits = new() { 7, 8 };

    [ObservableProperty]
    private List<int> _availableStopBits = new() { 1, 2 };

    [ObservableProperty]
    private List<string> _availableParity = new() { "None", "Even", "Odd" };

    public SettingsViewModel(IDatabaseService databaseService)
    {
        _databaseService = databaseService;
    }

    [RelayCommand]
    private async Task LoadSettingsAsync()
    {
        try
        {
            AvailablePorts = System.IO.Ports.SerialPort.GetPortNames().ToList();

            SerialPort = await _databaseService.GetConfigValueAsync("SerialPort") ?? "COM1";
            BaudRate = int.Parse(await _databaseService.GetConfigValueAsync("BaudRate") ?? "9600");
            DataBits = int.Parse(await _databaseService.GetConfigValueAsync("DataBits") ?? "8");
            StopBits = int.Parse(await _databaseService.GetConfigValueAsync("StopBits") ?? "1");
            Parity = await _databaseService.GetConfigValueAsync("Parity") ?? "None";
            PollingInterval = int.Parse(await _databaseService.GetConfigValueAsync("PollingInterval") ?? "1000");
            MaxRetryCount = int.Parse(await _databaseService.GetConfigValueAsync("MaxRetryCount") ?? "3");
            Timeout = int.Parse(await _databaseService.GetConfigValueAsync("Timeout") ?? "1000");
        }
        catch (Exception ex)
        {
            LogHelper.Error("加载设置失败", ex);
        }
    }

    [RelayCommand]
    private async Task SaveSettingsAsync()
    {
        try
        {
            await _databaseService.SaveConfigValueAsync("SerialPort", SerialPort);
            await _databaseService.SaveConfigValueAsync("BaudRate", BaudRate.ToString());
            await _databaseService.SaveConfigValueAsync("DataBits", DataBits.ToString());
            await _databaseService.SaveConfigValueAsync("StopBits", StopBits.ToString());
            await _databaseService.SaveConfigValueAsync("Parity", Parity);
            await _databaseService.SaveConfigValueAsync("PollingInterval", PollingInterval.ToString());
            await _databaseService.SaveConfigValueAsync("MaxRetryCount", MaxRetryCount.ToString());
            await _databaseService.SaveConfigValueAsync("Timeout", Timeout.ToString());

            LogHelper.Info("设置已保存");
        }
        catch (Exception ex)
        {
            LogHelper.Error("保存设置失败", ex);
        }
    }

    [RelayCommand]
    private void RefreshPorts()
    {
        AvailablePorts = System.IO.Ports.SerialPort.GetPortNames().ToList();
    }
}