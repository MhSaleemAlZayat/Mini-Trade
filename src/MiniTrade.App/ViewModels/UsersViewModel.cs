using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using MiniTrade.App.Services;
using MiniTrade.Application.Abstractions.Security;
using MiniTrade.Application.DTOs;
using MiniTrade.Application.Features.Auth;
using MiniTrade.Domain.Enums;

namespace MiniTrade.App.ViewModels;

public sealed partial class UsersViewModel : ObservableObject
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ICurrentUserService _currentUser;
    private readonly ILocalizationService _localization;

    [ObservableProperty] private string _currentPassword = string.Empty;
    [ObservableProperty] private string _newPassword = string.Empty;
    [ObservableProperty] private string? _passwordMessage;
    [ObservableProperty] private bool _isPasswordError;

    [ObservableProperty] private string _newUsername = string.Empty;
    [ObservableProperty] private string _newUserPassword = string.Empty;
    [ObservableProperty] private UserRole _newUserRole = UserRole.Staff;
    [ObservableProperty] private string? _adminMessage;
    [ObservableProperty] private bool _isAdminError;

    public UsersViewModel(
        IServiceScopeFactory scopeFactory,
        ICurrentUserService currentUser,
        ILocalizationService localization)
    {
        _scopeFactory = scopeFactory;
        _currentUser = currentUser;
        _localization = localization;
    }

    public bool IsAdmin => _currentUser.Role == UserRole.Admin;
    public ObservableCollection<UserDto> Users { get; } = [];
    public IReadOnlyList<UserRole> AvailableRoles { get; } = [UserRole.Staff, UserRole.Admin];

    [RelayCommand]
    public async Task LoadAsync()
    {
        if (!IsAdmin)
        {
            return;
        }

        await using var scope = _scopeFactory.CreateAsyncScope();
        var listHandler = scope.ServiceProvider.GetRequiredService<ListUsersHandler>();
        var result = await listHandler.HandleAsync(new ListUsersQuery(), CancellationToken.None);
        if (result.IsFailure)
        {
            AdminMessage = _localization.TranslateError(result.Error);
            IsAdminError = true;
            return;
        }

        Users.Clear();
        foreach (var user in result.Value)
        {
            Users.Add(user);
        }
    }

    [RelayCommand]
    private async Task ChangePasswordAsync()
    {
        PasswordMessage = null;
        IsPasswordError = false;

        await using var scope = _scopeFactory.CreateAsyncScope();
        var handler = scope.ServiceProvider.GetRequiredService<ChangePasswordHandler>();
        var result = await handler.HandleAsync(
            new ChangePasswordCommand(CurrentPassword, NewPassword),
            CancellationToken.None);

        if (result.IsFailure)
        {
            PasswordMessage = _localization.TranslateError(result.Error);
            IsPasswordError = true;
            return;
        }

        CurrentPassword = string.Empty;
        NewPassword = string.Empty;
        PasswordMessage = _localization.GetString("Users.PasswordUpdated", "Password updated successfully.");
    }

    [RelayCommand]
    private async Task CreateUserAsync()
    {
        AdminMessage = null;
        IsAdminError = false;

        await using var scope = _scopeFactory.CreateAsyncScope();
        var handler = scope.ServiceProvider.GetRequiredService<CreateUserHandler>();
        var result = await handler.HandleAsync(
            new CreateUserCommand(NewUsername, NewUserPassword, NewUserRole),
            CancellationToken.None);

        if (result.IsFailure)
        {
            AdminMessage = _localization.TranslateError(result.Error);
            IsAdminError = true;
            return;
        }

        NewUsername = string.Empty;
        NewUserPassword = string.Empty;
        AdminMessage = _localization.GetString("Common.SavedSuccess", "Saved.");
        await LoadAsync();
    }

    [RelayCommand]
    private async Task ToggleActiveAsync(UserDto? user)
    {
        if (user is null)
        {
            return;
        }

        AdminMessage = null;
        IsAdminError = false;

        await using var scope = _scopeFactory.CreateAsyncScope();
        var handler = scope.ServiceProvider.GetRequiredService<ToggleUserActiveHandler>();
        var result = await handler.HandleAsync(
            new ToggleUserActiveCommand(user.Id, !user.IsActive),
            CancellationToken.None);

        if (result.IsFailure)
        {
            AdminMessage = _localization.TranslateError(result.Error);
            IsAdminError = true;
            return;
        }

        await LoadAsync();
    }
}
