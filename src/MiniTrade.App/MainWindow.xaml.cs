using MiniTrade.App.ViewModels;
using Wpf.Ui.Controls;

namespace MiniTrade.App;

public partial class MainWindow : FluentWindow
{
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
