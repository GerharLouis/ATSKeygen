using System.IO;
using System.Windows.Threading;
using ATSKeygen.Data;
using ATSKeygen.Services;
using ATSKeygen.Views.Windows;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Wpf.Ui;
using ATSKeygen.ViewModels.Pages;
using ATSKeygen.ViewModels.Windows;
using ATSKeygen.Views.Pages;
using Wpf.Ui.Appearance;
using Wpf.Ui.DependencyInjection;

namespace ATSKeygen;

public partial class App
{
    private static readonly IHost _host = Host
        .CreateDefaultBuilder()
        .ConfigureAppConfiguration(c => { c.SetBasePath(Path.GetDirectoryName(AppContext.BaseDirectory)); })
        .ConfigureServices((context, services) =>
        {
            services.AddNavigationViewPageProvider();

            services.AddHostedService<ApplicationHostService>();

            services.AddSingleton<IThemeService, ThemeService>();
            services.AddSingleton<ITaskBarService, TaskBarService>();
            services.AddSingleton<INavigationService, NavigationService>();

            var appDataFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "ATSKeygen");
            Directory.CreateDirectory(appDataFolder);
            var databasePath = Path.Combine(appDataFolder, "licenses.db");
            services.AddSingleton(_ => new LicensesDbContext(databasePath));
            services.AddSingleton<LicenseStoreService>();
            services.AddSingleton<LicenseKeyService>();
            services.AddSingleton<SmtpSettingsService>();
            services.AddSingleton<EmailService>();
            services.AddSingleton<PinService>();

            services.AddSingleton<INavigationWindow, MainWindow>();
            services.AddSingleton<MainWindowViewModel>();

            services.AddSingleton<DashboardPage>();
            services.AddSingleton<DashboardViewModel>();
            services.AddSingleton<ClientsPage>();
            services.AddSingleton<ClientsViewModel>();
            services.AddSingleton<ProductsPage>();
            services.AddSingleton<ProductsViewModel>();
            services.AddSingleton<LicensesPage>();
            services.AddSingleton<LicensesViewModel>();
            services.AddSingleton<SettingsPage>();
            services.AddSingleton<SettingsViewModel>();
            services.AddSingleton<HelpPage>();
            services.AddSingleton<HelpViewModel>();
            services.AddSingleton<AboutPage>();
            services.AddSingleton<AboutViewModel>();
        }).Build();

    public static IServiceProvider Services => _host.Services;

    private async void OnStartup(object sender, StartupEventArgs e)
    {
        var pinService = _host.Services.GetRequiredService<PinService>();
        if (pinService.IsEnabled)
        {
            var pinWindow = new PinWindow(pinService);
            if (pinWindow.ShowDialog() != true)
            {
                Shutdown();
                return;
            }
        }

        var db = _host.Services.GetRequiredService<LicensesDbContext>();
        db.Database.EnsureCreated();

        await _host.StartAsync();
        ApplicationThemeManager.Apply(ApplicationTheme.Dark);
    }

    private async void OnExit(object sender, ExitEventArgs e)
    {
        await _host.StopAsync();
        _host.Dispose();
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        MessageBox.Show(
            $"An unexpected error occurred:\n\n{e.Exception.Message}",
            "ATSKeygen — Unexpected Error",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
        e.Handled = true;
    }
}
