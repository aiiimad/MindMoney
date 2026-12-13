using System.IO;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MindMoney.Application.Services;
using MindMoney.Application.ViewModels;
using MindMoney.Desktop.Services;
using MindMoney.Desktop.Views;
using MindMoney.Infrastructure;

namespace MindMoney.Desktop;

public partial class App : System.Windows.Application
{
    private ServiceProvider? _services;
    private ILoggerFactory? _loggerFactory;
    private ILogger<App>? _logger;
    private Window? _mainWindow;
    private MainViewModel? _mainViewModel;
    private bool _authenticated;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        DispatcherUnhandledException += OnDispatcherUnhandledException;

        try
        {
            var environment = new AppEnvironment();
            var services = new ServiceCollection();
            services.AddLogging(builder =>
            {
                builder.SetMinimumLevel(LogLevel.Information);
                builder.AddProvider(new FileLoggerProvider(environment.LogsFolder));
                builder.AddDebug();
            });

            services.AddSingleton(environment);
            services.AddSingleton<IAppInfo>(environment);
            services.AddSingleton<ISettingsService, SettingsService>();
            services.AddSingleton<ThemeService>();
            services.AddSingleton<IThemeService>(sp => sp.GetRequiredService<ThemeService>());
            services.AddSingleton<IToastService, ToastService>();
            services.AddSingleton<IDialogService, DialogService>();
            services.AddSingleton<IExportService, ExportService>();

            services.AddInfrastructure(environment.DatabasePath);

            services.AddSingleton<DashboardViewModel>();
            services.AddSingleton<TransactionsViewModel>();
            services.AddSingleton<AccountsViewModel>();
            services.AddSingleton<BudgetsViewModel>();
            services.AddSingleton<GoalsViewModel>();
            services.AddSingleton<SimulatorViewModel>();
            services.AddSingleton<AssistantViewModel>();
            services.AddSingleton<ReportsViewModel>();
            services.AddSingleton<SettingsViewModel>();
            services.AddSingleton<MainViewModel>();
            services.AddTransient<AuthViewModel>();
            services.AddTransient<AuthWindow>();
            services.AddSingleton<MainWindow>();

            _services = services.BuildServiceProvider();
            _loggerFactory = _services.GetRequiredService<ILoggerFactory>();
            _logger = _loggerFactory.CreateLogger<App>();

            var settings = _services.GetRequiredService<ISettingsService>();
            _services.GetRequiredService<IThemeService>().Apply(settings.Theme);

            _logger.LogInformation("Starting MindMoney {Version}", environment.AppVersion);
            await _services.InitializeDatabaseAsync();
            _logger.LogInformation("Database ready at {Path}", environment.DatabasePath);

            ShowAuth();
        }
        catch (Exception ex)
        {
            WriteCrashLog(ex);
            _logger?.LogCritical(ex, "Startup failed");
            MessageBox.Show(
                "MindMoney could not start.\n\n" + ex.Message,
                "MindMoney",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(-1);
        }
    }

    private void ShowAuth()
    {
        if (_services is null)
        {
            return;
        }

        _authenticated = false;
        var window = _services.GetRequiredService<AuthWindow>();
        window.Authenticated += (_, _) =>
        {
            _authenticated = true;
            window.Close();
        };

        window.Closed += async (_, _) =>
        {
            if (!_authenticated)
            {
                Shutdown();
                return;
            }

            await ShowMainAsync();
        };

        window.Show();
    }

    private async Task ShowMainAsync()
    {
        if (_services is null)
        {
            return;
        }

        if (_mainWindow is null)
        {
            _mainWindow = _services.GetRequiredService<MainWindow>();
            _mainViewModel = (MainViewModel)_mainWindow.DataContext;
            _mainViewModel.LogoutRequested += OnLogoutRequested;
            _mainWindow.Closed += (_, _) => Shutdown();
        }

        if (_mainViewModel is not null)
        {
            await _mainViewModel.InitializeAsync();
        }

        _mainWindow.Show();
        _mainWindow.Activate();
        _logger?.LogInformation("User session started");
    }

    private async void OnLogoutRequested(object? sender, EventArgs e)
    {
        _logger?.LogInformation("User signed out");
        _mainWindow?.Hide();
        await Task.Yield();
        ShowAuth();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _logger?.LogInformation("MindMoney exiting");
        _loggerFactory?.Dispose();
        _services?.Dispose();
        base.OnExit(e);
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        e.Handled = true;
        WriteCrashLog(e.Exception);
        _logger?.LogError(e.Exception, "Unhandled UI exception");

        MessageBox.Show(
            "Something went wrong:\n\n" + e.Exception.Message,
            "MindMoney",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
    }

    private static void WriteCrashLog(Exception exception)
    {
        try
        {
            var folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "MindMoney");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "crash.log"), exception.ToString());
        }
        catch
        {
            // Never let logging mask the original problem.
        }
    }
}
