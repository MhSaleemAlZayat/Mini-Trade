using System.IO;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MiniTrade.App.Services;
using MiniTrade.App.ViewModels;
using MiniTrade.App.Views;
using MiniTrade.Application;
using MiniTrade.Application.Abstractions.Backup;
using MiniTrade.Application.Abstractions.Diagnostics;
using MiniTrade.Application.Abstractions.Persistence;
using MiniTrade.Application.Abstractions.Security;
using MiniTrade.Application.Features.Auth;
using MiniTrade.Application.Features.Settings;
using MiniTrade.Domain.Enums;
using MiniTrade.Infrastructure;
using Serilog;

namespace MiniTrade.App;

public partial class App : System.Windows.Application
{
    private IHost? _host;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        var appDataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MiniTrade");
        var dbPath = Path.Combine(appDataDir, "minitrade.db");
        var logsDir = Path.Combine(appDataDir, "logs");
        Directory.CreateDirectory(logsDir);

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .WriteTo.File(
                Path.Combine(logsDir, "minitrade-.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 14)
            .CreateLogger();

        RegisterGlobalExceptionHandlers();

        _host = Host.CreateDefaultBuilder()
            .UseSerilog()
            .ConfigureServices((_, services) =>
            {
                services.AddSingleton<CurrentUserSession>();
                services.AddSingleton<ICurrentUserService>(sp => sp.GetRequiredService<CurrentUserSession>());
                services.AddSingleton<ILocalizationService, LocalizationService>();
                services.AddSingleton<IThemeService, ThemeService>();
                services.AddSingleton<IDialogService, DialogService>();

                services.AddApplication();
                services.AddInfrastructure(new InfrastructureOptions(dbPath, logsDir));

                services.AddTransient<SetupViewModel>();
                services.AddTransient<LoginViewModel>();
                services.AddTransient<MainViewModel>();
                services.AddTransient<DashboardViewModel>();
                services.AddTransient<InventoryViewModel>();
                services.AddTransient<ContactsViewModel>();
                services.AddTransient<PurchasesViewModel>();
                services.AddTransient<ManufacturingViewModel>();
                services.AddTransient<SalesViewModel>();
                services.AddTransient<PaymentsViewModel>();
                services.AddTransient<ReportsViewModel>();
                services.AddTransient<UsersViewModel>();
                services.AddTransient<SettingsViewModel>();
                services.AddTransient<DiagnosticsViewModel>();

                services.AddTransient<SetupWindow>();
                services.AddTransient<LoginWindow>();
                services.AddTransient<MainWindow>();
            })
            .Build();

        await _host.StartAsync();
        await MiniTrade.Infrastructure.DependencyInjection.InitializeDatabaseAsync(_host.Services);

        await ApplySavedLanguageAsync();

        var hasUsers = await CheckHasUsersAsync();
        if (!hasUsers)
        {
            ShowSetupWindow();
        }
        else
        {
            ShowLoginWindow();
        }
    }

    private async Task ApplySavedLanguageAsync()
    {
        if (_host is null)
        {
            return;
        }

        await using var scope = _host.Services.CreateAsyncScope();
        var getSettings = scope.ServiceProvider.GetRequiredService<GetAppSettingsHandler>();
        var result = await getSettings.HandleAsync(new GetAppSettingsQuery(), CancellationToken.None);
        var localization = _host.Services.GetRequiredService<ILocalizationService>();
        localization.SetLanguage(result.IsSuccess ? result.Value.UiLanguage : AppLanguage.En);

        var theme = _host.Services.GetRequiredService<IThemeService>();
        theme.SetTheme(result.IsSuccess ? result.Value.ThemeMode : AppThemeMode.System);
    }

    private async Task<bool> CheckHasUsersAsync()
    {
        if (_host is null)
        {
            return false;
        }

        await using var scope = _host.Services.CreateAsyncScope();
        var query = scope.ServiceProvider.GetRequiredService<HasAnyUsersHandler>();
        return await query.HandleAsync(new HasAnyUsersQuery(), CancellationToken.None);
    }

    private void ShowSetupWindow()
    {
        if (_host is null)
        {
            return;
        }

        var window = _host.Services.GetRequiredService<SetupWindow>();
        _host.Services.GetRequiredService<IThemeService>().AttachWindow(window);
        var vm = (SetupViewModel)window.DataContext;
        var completed = false;

        vm.SetupCompleted += (_, _) =>
        {
            completed = true;
            window.Close();
        };

        window.Closed += (_, _) =>
        {
            if (completed)
            {
                ShowLoginWindow();
            }
            else
            {
                Shutdown();
            }
        };

        window.Show();
    }

    private void ShowLoginWindow()
    {
        if (_host is null)
        {
            return;
        }

        var window = _host.Services.GetRequiredService<LoginWindow>();
        _host.Services.GetRequiredService<IThemeService>().AttachWindow(window);
        var vm = (LoginViewModel)window.DataContext;
        var signedIn = false;

        vm.LoginSucceeded += (_, _) =>
        {
            signedIn = true;
            window.Close();
        };

        window.Closed += async (_, _) =>
        {
            if (signedIn)
            {
                await ShowMainWindowAsync();
            }
            else
            {
                Shutdown();
            }
        };

        window.Show();
    }

    private async Task ShowMainWindowAsync()
    {
        if (_host is null)
        {
            return;
        }

        var window = _host.Services.GetRequiredService<MainWindow>();
        _host.Services.GetRequiredService<IThemeService>().AttachWindow(window);
        var vm = (MainViewModel)window.DataContext;
        var signingOut = false;

        vm.SignOutRequested += (_, _) =>
        {
            signingOut = true;
            window.Close();
        };

        window.Closed += async (_, _) =>
        {
            if (signingOut)
            {
                await ApplySavedLanguageAsync();
                ShowLoginWindow();
            }
            else
            {
                Shutdown();
            }
        };

        await vm.InitializeAsync();
        window.Show();
    }

    private void RegisterGlobalExceptionHandlers()
    {
        DispatcherUnhandledException += (_, args) =>
        {
            HandleUnhandledException(args.Exception, "UI Dispatcher");
            args.Handled = true;
        };

        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception ex)
            {
                Log.Fatal(ex, "Fatal AppDomain unhandled exception");
            }
        };

        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            HandleUnhandledException(args.Exception, "Background Task");
            args.SetObserved();
        };
    }

    private void HandleUnhandledException(Exception ex, string source)
    {
        Log.Error(ex, "Unhandled exception from {Source}", source);
        _host?.Services.GetService<IAppMetrics>()?.RecordUnhandledException();
        var dialogs = _host?.Services.GetService<IDialogService>();
        var loc = _host?.Services.GetService<ILocalizationService>();
        var message = loc?.GetString("Common.UnexpectedError", "An unexpected error occurred.")
            ?? "An unexpected error occurred.";
        dialogs?.ShowError(message);
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        if (_host is not null)
        {
            await TryAutoBackupOnExitAsync();
            await _host.StopAsync(TimeSpan.FromSeconds(5));
            _host.Dispose();
        }

        await Log.CloseAndFlushAsync();
        base.OnExit(e);
    }

    private async Task TryAutoBackupOnExitAsync()
    {
        if (_host is null)
        {
            return;
        }

        try
        {
            await using var scope = _host.Services.CreateAsyncScope();
            var settingsRepo = scope.ServiceProvider.GetRequiredService<ISettingsRepository>();
            var settings = await settingsRepo.GetAsync(CancellationToken.None);
            if (settings is null || !settings.AutoBackupOnExit || string.IsNullOrWhiteSpace(settings.BackupFolderPath))
            {
                return;
            }

            var backupService = scope.ServiceProvider.GetRequiredService<IDatabaseBackupService>();
            var dest = Path.Combine(
                settings.BackupFolderPath,
                $"minitrade-auto-{DateTimeOffset.UtcNow:yyyyMMdd-HHmmss}.db");

            var result = await backupService.CreateBackupAsync(dest, CancellationToken.None);
            if (result.IsSuccess)
            {
                settings.MarkBackupCompleted(result.Value.CompletedAtUtc);
                var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
                await uow.SaveChangesAsync(CancellationToken.None);
                _host.Services.GetService<IAppMetrics>()?.RecordBackupOperation("backup", true);
                Log.Information("Auto-backup completed on exit ({SizeBytes} bytes)", result.Value.FileSizeBytes);
            }
            else
            {
                _host.Services.GetService<IAppMetrics>()?.RecordBackupOperation("backup", false);
                Log.Warning("Auto-backup on exit failed with {ErrorCode}", result.Error.Code);
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Unexpected error during auto-backup on exit");
        }
    }
}
