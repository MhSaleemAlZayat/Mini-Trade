using System.Windows;
using System.Windows.Controls;
using MiniTrade.App.ViewModels;

namespace MiniTrade.App.Views.Pages;

public partial class UsersView : UserControl
{
    public UsersView()
    {
        InitializeComponent();
    }

    private void OnCurrentPasswordChanged(object sender, RoutedEventArgs e)
    {
        if (DataContext is UsersViewModel vm && sender is PasswordBox box)
        {
            vm.CurrentPassword = box.Password;
        }
    }

    private void OnNewPasswordChanged(object sender, RoutedEventArgs e)
    {
        if (DataContext is UsersViewModel vm && sender is PasswordBox box)
        {
            vm.NewPassword = box.Password;
        }
    }

    private void OnNewUserPasswordChanged(object sender, RoutedEventArgs e)
    {
        if (DataContext is UsersViewModel vm && sender is PasswordBox box)
        {
            vm.NewUserPassword = box.Password;
        }
    }
}
