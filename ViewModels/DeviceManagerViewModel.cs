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
        }
        catch (Exception ex)
        {
            LogHelper.Error("删除设备失败", ex);
        }
    }
}