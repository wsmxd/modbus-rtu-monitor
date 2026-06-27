using System.Windows.Controls;

namespace 温湿度检测系统.Views.Pages;

public partial class DataQueryPage : Page
{
    public DataQueryPage()
    {
        InitializeComponent();
    }

    private void DeviceComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (DataContext is ViewModels.DataQueryViewModel viewModel)
        {
            viewModel.DeviceSelectionChangedCommand.Execute(null);
        }
    }
}