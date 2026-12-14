using System.Windows;
using MiniTrade.App.ViewModels;

namespace MiniTrade.App;

public partial class MainWindow : Window
{
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
