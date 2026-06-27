using System.Windows.Controls;

namespace 温湿度检测系统.Views.Pages;

public partial class DeviceManagerPage : Page
{
    public DeviceManagerPage()
    {
        InitializeComponent();
    }

    private void ListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (DataContext is ViewModels.DeviceManagerViewModel viewModel)
        {
            viewModel.StartEditCommand.Execute(null);
        }
    }
}