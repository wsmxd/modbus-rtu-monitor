using System.Windows;
using 温湿度检测系统.ViewModels;

namespace 温湿度检测系统;

public partial class MainWindow : Window
{
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}