using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using MiniTrade.Application.Features.Auth;
using MiniTrade.Application.Features.Settings;
using MiniTrade.Application.Validators;

namespace MiniTrade.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<CreateInitialAdminCommandValidator>();

        services.AddTransient<HasAnyUsersHandler>();
        services.AddTransient<CreateInitialAdminHandler>();
        services.AddTransient<LoginHandler>();
        services.AddTransient<ChangePasswordHandler>();
        services.AddTransient<CreateUserHandler>();
        services.AddTransient<ToggleUserActiveHandler>();
        services.AddTransient<ListUsersHandler>();

        services.AddTransient<GetAppSettingsHandler>();
        services.AddTransient<UpdateAppSettingsHandler>();
        services.AddTransient<GetSystemHealthHandler>();
        services.AddTransient<BackupDatabaseHandler>();
        services.AddTransient<ValidateBackupHandler>();
        services.AddTransient<RestoreDatabaseHandler>();

        return services;
    }
}
