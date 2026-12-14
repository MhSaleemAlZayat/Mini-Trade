using CommunityToolkit.Mvvm.ComponentModel;
using MiniTrade.App.Services;

namespace MiniTrade.App.ViewModels;

public sealed class ModulePlaceholderViewModel(NavigationSection section) : ObservableObject
{
    public NavigationSection Section { get; } = section;
}
