using System.Windows;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Pharmacy.Application.Abstractions;
using Pharmacy.Desktop.Services;
using Pharmacy.Desktop.ViewModels;
using Pharmacy.Desktop.Views;
using Pharmacy.Infrastructure;
using Pharmacy.Infrastructure.Logging;

namespace Pharmacy.Desktop;

/// <summary>
/// Application entry point configuring DI, logging, global exception handling, database initialization, and login lifecycle.
/// </summary>
public partial class App : System.Windows.Application
{
    private ServiceProvider? _serviceProvider;
    private ILogger<App>? _logger;

    public IServiceProvider Services => _serviceProvider
        ?? throw new InvalidOperationException("Service provider has not been initialized.");

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        RegisterGlobalExceptionHandlers();

        var services = new ServiceCollection();
        ConfigureServices(services);
        _serviceProvider = services.BuildServiceProvider();
        _logger = _serviceProvider.GetRequiredService<ILogger<App>>();

        try
        {
            _logger.LogInformation("Starting Pharmacy Management System...");

            using (var scope = _serviceProvider.CreateScope())
            {
                var initializer = scope.ServiceProvider.GetRequiredService<IDatabaseInitializer>();
                await initializer.InitializeAsync();
            }

            ShowLoginAndMainShell();
        }
        catch (Exception ex)
        {
            _logger.LogCritical(ex, "Fatal error during application startup.");
            MessageBox.Show(
                $"A critical error occurred while starting the application:\n\n{ex.Message}",
                "Startup Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(-1);
        }
    }

    private void ShowLoginAndMainShell()
    {
        var loginWindow = Services.GetRequiredService<LoginWindow>();
        var loginResult = loginWindow.ShowDialog();

        if (loginResult != true)
        {
            Shutdown(0);
            return;
        }

        var mainWindow = Services.GetRequiredService<MainWindow>();
        var mainVm = (MainWindowViewModel)mainWindow.DataContext;
        var signingOut = false;

        mainVm.SignOutRequested += () =>
        {
            signingOut = true;
            mainWindow.Close();
        };

        mainWindow.Closed += (_, _) =>
        {
            if (signingOut)
            {
                ShowLoginAndMainShell();
            }
            else
            {
                Shutdown(0);
            }
        };

        MainWindow = mainWindow;
        mainWindow.Show();
        _logger?.LogInformation("MainWindow displayed successfully.");
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _logger?.LogInformation("Shutting down Pharmacy Management System with exit code {ExitCode}.", e.ApplicationExitCode);
        _serviceProvider?.Dispose();
        base.OnExit(e);
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        services.AddLogging(builder =>
        {
            builder.SetMinimumLevel(LogLevel.Information);
            builder.AddProvider(new FileLoggerProvider(LogLevel.Information));
        });

        services.AddPharmacyInfrastructure();

        services.AddSingleton<INavigationService, NavigationService>();
        services.AddSingleton<IDialogService, DialogService>();
        services.AddSingleton<IDocumentPrintService, DocumentPrintService>();

        services.AddTransient<LoginViewModel>();
        services.AddTransient<LoginWindow>();

        services.AddTransient<MainWindowViewModel>();
        services.AddTransient<OverviewViewModel>();
        services.AddTransient<ProductsViewModel>();
        services.AddTransient<SuppliersViewModel>();
        services.AddTransient<PurchasesViewModel>();
        services.AddTransient<InventoryViewModel>();
        services.AddTransient<BatchExpiryViewModel>();
        services.AddTransient<ControlledRegisterViewModel>();
        services.AddTransient<CentralInventoryViewModel>();
        services.AddTransient<SyncCenterViewModel>();
        services.AddTransient<TransfersViewModel>();
        services.AddTransient<PosViewModel>();
        services.AddTransient<SalesViewModel>();
        services.AddTransient<CustomersViewModel>();
        services.AddTransient<PrescriptionsViewModel>();
        services.AddTransient<CashViewModel>();
        services.AddTransient<ReportsViewModel>();
        services.AddTransient<NotificationsViewModel>();
        services.AddTransient<AdministrationViewModel>();
        services.AddTransient<SettingsViewModel>();
        services.AddTransient<LabelDesignerViewModel>();
        services.AddTransient<IntegrationsViewModel>();
        services.AddTransient<ImportExportViewModel>();
        services.AddTransient<AuditLogsViewModel>();
        services.AddTransient<BackupRestoreViewModel>();
        services.AddTransient<BranchesHealthViewModel>();
        services.AddTransient<AdminOverviewViewModel>();
        services.AddTransient<ConsolidatedFinancialsViewModel>();
        services.AddTransient<StockCountViewModel>();
        services.AddTransient<MainWindow>();
    }

    private void RegisterGlobalExceptionHandlers()
    {
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        _logger?.LogError(e.Exception, "Unhandled UI dispatcher exception.");
        MessageBox.Show(
            $"An unexpected error occurred:\n\n{e.Exception.Message}",
            "Application Error",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
        e.Handled = true;
    }

    private void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception ex)
        {
            _logger?.LogCritical(ex, "Unhandled AppDomain exception (IsTerminating={IsTerminating}).", e.IsTerminating);
        }
    }

    private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        _logger?.LogError(e.Exception, "Unobserved task exception.");
        e.SetObserved();
    }
}

