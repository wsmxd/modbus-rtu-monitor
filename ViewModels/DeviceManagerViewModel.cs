using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using 温湿度检测系统.Helpers;
using 温湿度检测系统.Models.Entities;
using 温湿度检测系统.Services.Database;

namespace 温湿度检测系统.ViewModels;

public partial class DeviceManagerViewModel : ObservableObject
{
    private readonly IDatabaseService _databaseService;

    [ObservableProperty]
    private List<Device> _devices = new();

    [ObservableProperty]
    private Device? _selectedDevice;

    [ObservableProperty]
    private bool _isEditing;

    [ObservableProperty]
    private string _editName = string.Empty;

    [ObservableProperty]
    private byte _editSlaveAddress;

    [ObservableProperty]
    private string _editDescription = string.Empty;

    [ObservableProperty]
    private bool _editIsEnabled = true;

    [ObservableProperty]
    private List<Sensor> _sensors = new();

    [ObservableProperty]
    private Sensor? _selectedSensor;

    [ObservableProperty]
    private bool _isEditingSensor;

    [ObservableProperty]
    private string _editSensorName = string.Empty;

    [ObservableProperty]
    private SensorType _editSensorType = SensorType.Temperature;

    [ObservableProperty]
    private ushort _editRegisterAddress;

    [ObservableProperty]
    private double _editScaleFactor = 1.0;

    [ObservableProperty]
    private double _editOffset;

    [ObservableProperty]
    private string _editUnit = string.Empty;

    [ObservableProperty]
    private bool _editSensorIsEnabled = true;

    [ObservableProperty]
    private List<SensorType> _sensorTypes = Enum.GetValues<SensorType>().ToList();

    [ObservableProperty]
    private AlarmConfig? _currentAlarmConfig;

    [ObservableProperty]
    private double? _editHighLimit;

    [ObservableProperty]
    private double? _editLowLimit;

    [ObservableProperty]
    private bool _editEnableHighAlarm = true;

    [ObservableProperty]
    private bool _editEnableLowAlarm = true;

    [ObservableProperty]
    private bool _editEnableSoundAlarm = true;

    [ObservableProperty]
    private bool _editEnablePopupAlarm = true;

    public DeviceManagerViewModel(IDatabaseService databaseService)
    {
        _databaseService = databaseService;
    }

    [RelayCommand]
    private async Task LoadDevicesAsync()
    {
        try
        {
            Devices = await _databaseService.GetDevicesAsync();
        }
        catch (Exception ex)
        {
            LogHelper.Error("加载设备列表失败", ex);
        }
    }

    [RelayCommand]
    private async Task AddDeviceAsync()
    {
        try
        {
            var device = new Device
            {
                Name = "新设备",
                SlaveAddress = (byte)(Devices.Count + 1),
                IsEnabled = true
            };

            await _databaseService.AddDeviceAsync(device);
            await LoadDevicesAsync();
            SelectedDevice = device;
            StartEdit();
        }
        catch (Exception ex)
        {
            LogHelper.Error("添加设备失败", ex);
        }
    }

    [RelayCommand]
    private void StartEdit()
    {
        if (SelectedDevice == null) return;

        EditName = SelectedDevice.Name;
        EditSlaveAddress = SelectedDevice.SlaveAddress;
        EditDescription = SelectedDevice.Description ?? string.Empty;
        EditIsEnabled = SelectedDevice.IsEnabled;
        IsEditing = true;
    }

    [RelayCommand]
    private async Task SaveEditAsync()
    {
        if (SelectedDevice == null) return;

        try
        {
            SelectedDevice.Name = EditName;
            SelectedDevice.SlaveAddress = EditSlaveAddress;
            SelectedDevice.Description = EditDescription;
            SelectedDevice.IsEnabled = EditIsEnabled;

            await _databaseService.UpdateDeviceAsync(SelectedDevice);
            await LoadDevicesAsync();
            IsEditing = false;
        }
        catch (Exception ex)
        {
            LogHelper.Error("保存设备失败", ex);
        }
    }

    [RelayCommand]
    private void CancelEdit()
    {
        IsEditing = false;
    }

    [RelayCommand]
    private async Task DeleteDeviceAsync()
    {
        if (SelectedDevice == null) return;

        try
        {
            await _databaseService.DeleteDeviceAsync(SelectedDevice.Id);
            await LoadDevicesAsync();
            SelectedDevice = null;
            Sensors = new();
        }
        catch (Exception ex)
        {
            LogHelper.Error("删除设备失败", ex);
        }
    }

    [RelayCommand]
    private async Task DeviceSelectionChangedAsync()
    {
        if (SelectedDevice != null)
        {
            Sensors = await _databaseService.GetSensorsAsync(SelectedDevice.Id);
            IsEditingSensor = false;
            SelectedSensor = null;
            StartEdit();
        }
        else
        {
            IsEditing = false;
            Sensors = new();
        }
    }

    [RelayCommand]
    private async Task AddSensorAsync()
    {
        if (SelectedDevice == null) return;

        try
        {
            var sensor = new Sensor
            {
                DeviceId = SelectedDevice.Id,
                Name = "新传感器",
                Type = SensorType.Temperature,
                RegisterAddress = 0,
                ScaleFactor = 0.1,
                Unit = "°C",
                IsEnabled = true
            };

            await _databaseService.AddSensorAsync(sensor);
            Sensors = await _databaseService.GetSensorsAsync(SelectedDevice.Id);
            SelectedSensor = sensor;
            await StartEditSensorAsync();
        }
        catch (Exception ex)
        {
            LogHelper.Error("添加传感器失败", ex);
        }
    }

    [RelayCommand]
    private async Task StartEditSensorAsync()
    {
        if (SelectedSensor == null) return;

        EditSensorName = SelectedSensor.Name;
        EditSensorType = SelectedSensor.Type;
        EditRegisterAddress = SelectedSensor.RegisterAddress;
        EditScaleFactor = SelectedSensor.ScaleFactor;
        EditOffset = SelectedSensor.Offset;
        EditUnit = SelectedSensor.Unit;
        EditSensorIsEnabled = SelectedSensor.IsEnabled;

        // 加载报警配置
        CurrentAlarmConfig = await _databaseService.GetAlarmConfigAsync(SelectedSensor.Id);
        if (CurrentAlarmConfig != null)
        {
            EditHighLimit = CurrentAlarmConfig.HighLimit;
            EditLowLimit = CurrentAlarmConfig.LowLimit;
            EditEnableHighAlarm = CurrentAlarmConfig.EnableHighAlarm;
            EditEnableLowAlarm = CurrentAlarmConfig.EnableLowAlarm;
            EditEnableSoundAlarm = CurrentAlarmConfig.EnableSoundAlarm;
            EditEnablePopupAlarm = CurrentAlarmConfig.EnablePopupAlarm;
        }
        else
        {
            // 默认值
            EditHighLimit = null;
            EditLowLimit = null;
            EditEnableHighAlarm = true;
            EditEnableLowAlarm = true;
            EditEnableSoundAlarm = true;
            EditEnablePopupAlarm = true;
        }

        IsEditingSensor = true;
    }

    [RelayCommand]
    private async Task SaveEditSensorAsync()
    {
        if (SelectedSensor == null) return;

        try
        {
            SelectedSensor.Name = EditSensorName;
            SelectedSensor.Type = EditSensorType;
            SelectedSensor.RegisterAddress = EditRegisterAddress;
            SelectedSensor.ScaleFactor = EditScaleFactor;
            SelectedSensor.Offset = EditOffset;
            SelectedSensor.Unit = EditUnit;
            SelectedSensor.IsEnabled = EditSensorIsEnabled;

            await _databaseService.UpdateSensorAsync(SelectedSensor);

            // 保存报警配置
            var alarmConfig = new AlarmConfig
            {
                SensorId = SelectedSensor.Id,
                HighLimit = EditHighLimit,
                LowLimit = EditLowLimit,
                EnableHighAlarm = EditEnableHighAlarm,
                EnableLowAlarm = EditEnableLowAlarm,
                EnableSoundAlarm = EditEnableSoundAlarm,
                EnablePopupAlarm = EditEnablePopupAlarm
            };
            await _databaseService.SaveAlarmConfigAsync(alarmConfig);

            if (SelectedDevice != null)
            {
                Sensors = await _databaseService.GetSensorsAsync(SelectedDevice.Id);
            }
            IsEditingSensor = false;
        }
        catch (Exception ex)
        {
            LogHelper.Error("保存传感器失败", ex);
        }
    }

    [RelayCommand]
    private void CancelEditSensor()
    {
        IsEditingSensor = false;
    }

    [RelayCommand]
    private async Task DeleteSensorAsync()
    {
        if (SelectedSensor == null) return;

        try
        {
            await _databaseService.DeleteSensorAsync(SelectedSensor.Id);
            if (SelectedDevice != null)
            {
                Sensors = await _databaseService.GetSensorsAsync(SelectedDevice.Id);
            }
            SelectedSensor = null;
            IsEditingSensor = false;
        }
        catch (Exception ex)
        {
            LogHelper.Error("删除传感器失败", ex);
        }
    }
}