using System.Windows;
using System.Windows.Controls;
using MiniTrade.App.ViewModels;
using UiPasswordBox = Wpf.Ui.Controls.PasswordBox;

namespace MiniTrade.App.Views.Pages;

public partial class UsersView : UserControl
{
    public UsersView()
    {
        InitializeComponent();
    }

    private void OnCurrentPasswordChanged(object sender, RoutedEventArgs e)
    {
        if (DataContext is UsersViewModel vm && sender is UiPasswordBox box)
        {
            vm.CurrentPassword = box.Password;
        }
    }

    private void OnNewPasswordChanged(object sender, RoutedEventArgs e)
    {
        if (DataContext is UsersViewModel vm && sender is UiPasswordBox box)
        {
            vm.NewPassword = box.Password;
        }
    }

    private void OnNewUserPasswordChanged(object sender, RoutedEventArgs e)
    {
        if (DataContext is UsersViewModel vm && sender is UiPasswordBox box)
        {
            vm.NewUserPassword = box.Password;
        }
    }
}
