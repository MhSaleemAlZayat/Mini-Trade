using System.ComponentModel;
using System.Windows;
using System.Windows.Media.Animation;
using MiniTrade.App.ViewModels;
using Wpf.Ui.Controls;

namespace MiniTrade.App;

public partial class MainWindow : FluentWindow
{
    private const double ExpandedSidebarWidth = 260d;
    private static readonly Duration SidebarAnimationDuration = TimeSpan.FromMilliseconds(240);

    private readonly MainViewModel _viewModel;

    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        Closed += (_, _) => _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.IsMenuExpanded))
        {
            AnimateSidebar(_viewModel.IsMenuExpanded);
        }
    }

    private void AnimateSidebar(bool expand)
    {
        var easing = new CubicEase { EasingMode = EasingMode.EaseInOut };

        var widthAnim = new DoubleAnimation
        {
            To = expand ? ExpandedSidebarWidth : 0d,
            Duration = SidebarAnimationDuration,
            EasingFunction = easing
        };

        var opacityAnim = new DoubleAnimation
        {
            To = expand ? 1d : 0d,
            Duration = SidebarAnimationDuration,
            EasingFunction = easing
        };

        SidebarContainer.IsHitTestVisible = expand;
        SidebarContainer.BeginAnimation(WidthProperty, widthAnim);
        SidebarContainer.BeginAnimation(OpacityProperty, opacityAnim);
    }
}
