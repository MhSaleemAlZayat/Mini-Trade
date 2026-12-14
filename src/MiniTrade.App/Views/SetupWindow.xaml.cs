using System.Windows;
using MiniTrade.App.ViewModels;
using Wpf.Ui.Controls;

namespace MiniTrade.App.Views;

public partial class SetupWindow : FluentWindow
{
    private readonly SetupViewModel _viewModel;

    public SetupWindow(SetupViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;
    }

    private void OnPasswordChanged(object sender, RoutedEventArgs e)
    {
        if (sender is PasswordBox box)
        {
            _viewModel.Password = box.Password;
        }
    }

    private void OnConfirmPasswordChanged(object sender, RoutedEventArgs e)
    {
        if (sender is PasswordBox box)
        {
            _viewModel.ConfirmPassword = box.Password;
        }
    }
}
