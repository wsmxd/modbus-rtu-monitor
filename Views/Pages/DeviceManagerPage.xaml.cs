using System.Windows.Controls;
using 温湿度检测系统.ViewModels;

namespace 温湿度检测系统.Views.Pages;

public partial class DeviceManagerPage : Page
{
    public DeviceManagerPage()
    {
        InitializeComponent();
    }

    private void DeviceListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (DataContext is DeviceManagerViewModel viewModel)
        {
            viewModel.DeviceSelectionChangedCommand.Execute(null);
        }
    }

    private async void SensorListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (DataContext is DeviceManagerViewModel viewModel)
        {
            await viewModel.StartEditSensorCommand.ExecuteAsync(null);
        }
    }
}