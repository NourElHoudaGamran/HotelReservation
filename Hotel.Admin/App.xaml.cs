using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Markup;
using Hotel.Admin.ViewModels;
using Hotel.Data.Configuration;
using Hotel.Data.Logging;
using Hotel.Data.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;

namespace Hotel.Admin;

public partial class App : Application
{
    static App()
    {
        FrameworkElement.LanguageProperty.OverrideMetadata(
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage("fr-MA")));
    }
    private ServiceProvider? _services;
    private IServiceScope? _activeWindowScope;

    protected override async void OnStartup(StartupEventArgs e)
    {
        var moroccanCulture = CultureInfo.GetCultureInfo("fr-MA");
        CultureInfo.DefaultThreadCurrentCulture = moroccanCulture;
        CultureInfo.DefaultThreadCurrentUICulture = moroccanCulture;
        CultureInfo.CurrentCulture = moroccanCulture;
        CultureInfo.CurrentUICulture = moroccanCulture;
        base.OnStartup(e);
        try
        {
            var services = new ServiceCollection();
            services.AddHotelDbContext(ConnectionStringResolver.Resolve());
            services.AddScoped<AsyncRequestQueue>();
            services.AddSingleton(EmailSettingsResolver.Resolve());
            services.AddTransient<SmtpEmailSender>();
            var fileLogger = HotelLogging.CreateFileLogger(
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HotelReservation", "Logs"));
            services.AddLogging(logging =>
            {
                logging.ClearProviders();
                logging.SetMinimumLevel(LogLevel.Information);
                logging.AddSerilog(fileLogger, dispose: true);
            });
            _services = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
            ShutdownMode = ShutdownMode.OnExplicitShutdown;

            using (var startupScope = _services.CreateScope())
            {
                var provider = startupScope.ServiceProvider;
                var queue = provider.GetRequiredService<AsyncRequestQueue>();
                var users = provider.GetRequiredService<UserManagementService>();
                if (!await users.HasAdministratorAsync())
                {
                    var setup = new InitialAdminWindow(users,
                        provider.GetRequiredService<ILogger<InitialAdminViewModel>>(), queue);
                    MainWindow = setup;
                    var setupSucceeded = setup.ShowDialog() == true;
                    await queue.DrainAsync();
                    if (!setupSucceeded) { Shutdown(-1); return; }
                }
            }
            ShowLogin();
        }
        catch (Exception exception)
        {
            MessageBox.Show(exception.Message, "Configuration du back-office", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(-1);
        }
    }

    private void ShowLogin()
    {
        if (_services is null) return;
        var scope = _services.CreateScope();
        var provider = scope.ServiceProvider;
        var queue = provider.GetRequiredService<AsyncRequestQueue>();
        var window = new MainWindow(provider.GetRequiredService<AuthenticationService>(),
            provider.GetRequiredService<ILoggerFactory>(), queue, ShowDashboard);
        _activeWindowScope = scope;
        window.Closed += async (_, _) =>
        {
            await queue.DrainAsync();
            scope.Dispose();
            if (ReferenceEquals(_activeWindowScope, scope)) { _activeWindowScope = null; Shutdown(); }
        };
        MainWindow = window;
        window.Show();
    }

    private void ShowDashboard(AuthenticationResult admin)
    {
        if (_services is null) return;
        var scope = _services.CreateScope();
        var provider = scope.ServiceProvider;
        var queue = provider.GetRequiredService<AsyncRequestQueue>();
        var loggerFactory = provider.GetRequiredService<ILoggerFactory>();
        var window = new DashboardWindow(provider.GetRequiredService<UserManagementService>(),
            loggerFactory, admin, provider.GetRequiredService<IServiceScopeFactory>(), queue);
        _activeWindowScope = scope;
        window.Closed += async (_, _) =>
        {
            await queue.DrainAsync();
            scope.Dispose();
            if (ReferenceEquals(_activeWindowScope, scope)) { _activeWindowScope = null; Shutdown(); }
        };
        MainWindow = window;
        window.Show();
    }

    internal void ShowLoginAfterLogout() => ShowLogin();

    protected override void OnExit(ExitEventArgs e)
    {
        _activeWindowScope?.Dispose();
        _services?.Dispose();
        base.OnExit(e);
    }
}


