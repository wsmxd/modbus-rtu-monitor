using System.IO;
using System.Windows;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using 温湿度检测系统.Common;
using 温湿度检测系统.Helpers;
using 温湿度检测系统.Services.Alarm;
using 温湿度检测系统.Services.Communication;
using 温湿度检测系统.Services.Database;
using 温湿度检测系统.Services.Export;
using 温湿度检测系统.ViewModels;


namespace 温湿度检测系统;

public partial class App : Application
{
    private ServiceProvider? _serviceProvider;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        LogHelper.Initialize();
        LogHelper.Info("应用程序启动");

        var services = new ServiceCollection();
        ConfigureServices(services);
        _serviceProvider = services.BuildServiceProvider();

        await InitializeDatabaseAsync();

        var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
        mainWindow.Show();
    }

    private void ConfigureServices(IServiceCollection services)
    {
        var dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, AppConstants.DatabaseName);
        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlite($"Data Source={dbPath}"));

        services.AddSingleton<IDatabaseService, DatabaseService>();
        services.AddSingleton<IModbusService, ModbusService>();
        services.AddSingleton<IDataCollectionService, DataCollectionService>();
        services.AddSingleton<IAlarmService, AlarmService>();
        services.AddSingleton<IExportService, ExportService>();

        services.AddTransient<MainViewModel>();
        services.AddTransient<DeviceManagerViewModel>();
        services.AddTransient<AlarmManagerViewModel>();
        services.AddTransient<DataQueryViewModel>();
        services.AddTransient<ReportViewModel>();
        services.AddTransient<SettingsViewModel>();

        services.AddTransient<MainWindow>();
    }

    private async Task InitializeDatabaseAsync()
    {
        try
        {
            var dbService = _serviceProvider!.GetRequiredService<IDatabaseService>();
            await dbService.InitializeAsync();
            LogHelper.Info("数据库初始化完成");
        }
        catch (Exception ex)
        {
            LogHelper.Error("数据库初始化失败", ex);
            MessageBox.Show($"数据库初始化失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown();
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        LogHelper.Info("应用程序退出");
        LogHelper.Close();
        _serviceProvider?.Dispose();
        base.OnExit(e);
    }
}