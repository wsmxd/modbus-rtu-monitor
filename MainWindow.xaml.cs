using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using 温湿度检测系统.ViewModels;
using 温湿度检测系统.Views.Pages;

namespace 温湿度检测系统;

public partial class MainWindow : Window
{
    private readonly MainViewModel _mainViewModel;
    private readonly DashboardPage _dashboardPage;
    private readonly DeviceManagerPage _devicePage;
    private readonly AlarmManagerPage _alarmPage;
    private readonly DataQueryPage _dataPage;
    private readonly ReportPage _reportPage;
    private readonly SettingsPage _settingsPage;

    private readonly DeviceManagerViewModel _deviceViewModel;
    private readonly AlarmManagerViewModel _alarmViewModel;
    private readonly DataQueryViewModel _dataViewModel;
    private readonly ReportViewModel _reportViewModel;

    public MainWindow(MainViewModel viewModel,
        DeviceManagerViewModel deviceViewModel,
        AlarmManagerViewModel alarmViewModel,
        DataQueryViewModel dataViewModel,
        ReportViewModel reportViewModel,
        SettingsViewModel settingsViewModel)
    {
        InitializeComponent();
        DataContext = viewModel;

        _mainViewModel = viewModel;

        _deviceViewModel = deviceViewModel;
        _alarmViewModel = alarmViewModel;
        _dataViewModel = dataViewModel;
        _reportViewModel = reportViewModel;

        _dashboardPage = new DashboardPage { DataContext = viewModel };
        _devicePage = new DeviceManagerPage { DataContext = deviceViewModel };
        _alarmPage = new AlarmManagerPage { DataContext = alarmViewModel };
        _dataPage = new DataQueryPage { DataContext = dataViewModel };
        _reportPage = new ReportPage { DataContext = reportViewModel };
        _settingsPage = new SettingsPage { DataContext = settingsViewModel };

        ContentFrame.Content = _dashboardPage;

        var timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(1)
        };
        timer.Tick += (s, e) =>
        {
            DateTimeText.Text = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        };
        timer.Start();

        Loaded += async (s, e) =>
        {
            await _mainViewModel.InitializeAsync();
            await deviceViewModel.LoadDevicesCommand.ExecuteAsync(null);
            await alarmViewModel.LoadAlarmsCommand.ExecuteAsync(null);
            await dataViewModel.LoadDevicesCommand.ExecuteAsync(null);
            await reportViewModel.LoadDevicesCommand.ExecuteAsync(null);
            await settingsViewModel.LoadSettingsCommand.ExecuteAsync(null);
        };

        Closed += (s, e) => _mainViewModel.Dispose();
    }

    private async void NavButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is RadioButton button)
        {
            DashboardTools.Visibility = Visibility.Collapsed;

            switch (button.Name)
            {
                case "DashboardNav":
                    PageTitle.Text = "实时监控";
                    ContentFrame.Content = _dashboardPage;
                    DashboardTools.Visibility = Visibility.Visible;
                    break;
                case "DeviceNav":
                    PageTitle.Text = "设备管理";
                    ContentFrame.Content = _devicePage;
                    await _deviceViewModel.LoadDevicesCommand.ExecuteAsync(null);
                    break;
                case "AlarmNav":
                    PageTitle.Text = "报警管理";
                    ContentFrame.Content = _alarmPage;
                    await _alarmViewModel.LoadAlarmsCommand.ExecuteAsync(null);
                    break;
                case "DataNav":
                    PageTitle.Text = "数据查询";
                    ContentFrame.Content = _dataPage;
                    break;
                case "ReportNav":
                    PageTitle.Text = "报表生成";
                    ContentFrame.Content = _reportPage;
                    break;
                case "SettingsNav":
                    PageTitle.Text = "系统设置";
                    ContentFrame.Content = _settingsPage;
                    break;
            }
        }
    }
}