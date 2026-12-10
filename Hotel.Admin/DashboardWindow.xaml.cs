using System.Windows;
using Hotel.Admin.Behaviors;
using Hotel.Admin.ViewModels;
using Hotel.Data.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Hotel.Admin;

public partial class DashboardWindow : Window
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILoggerFactory _loggerFactory;
    private readonly AuthenticationResult _currentAdmin;

    public DashboardWindow(UserManagementService users, ILoggerFactory loggerFactory,
        AuthenticationResult currentAdmin, IServiceScopeFactory scopeFactory, AsyncRequestQueue queue)
    {
        _scopeFactory = scopeFactory;
        _loggerFactory = loggerFactory;
        _currentAdmin = currentAdmin;
        InitializeComponent();
        var viewModel = new DashboardViewModel(users, currentAdmin, new WpfUserManagementInteraction(),
            loggerFactory.CreateLogger<DashboardViewModel>(), queue);
        DataContext = viewModel;
        Loaded += async (_, _) =>
        {
            await viewModel.InitializeAsync();
            await ShowScopedWindow(provider => new OverviewWindow(
                provider.GetRequiredService<AdminDashboardService>(),
                provider.GetRequiredService<ILogger<OverviewViewModel>>(),
                provider.GetRequiredService<AsyncRequestQueue>()) { Owner = this });
        };
    }

    private async Task ShowScopedWindow(Func<IServiceProvider, Window> createWindow)
    {
        var scope = _scopeFactory.CreateScope();
        var queue = scope.ServiceProvider.GetRequiredService<AsyncRequestQueue>();
        try
        {
            var window = createWindow(scope.ServiceProvider);
            window.Owner = this;
            window.ShowDialog();
        }
        catch (Exception exception)
        {
            _loggerFactory.CreateLogger<DashboardWindow>().LogError(exception, "Erreur d’ouverture d’un écran administrateur.");
            MessageBox.Show(this, "Impossible d’ouvrir cet écran.", "Hotel.Admin", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            await queue.DrainAsync();
            scope.Dispose();
        }
    }
    private void Logout_Click(object sender, RoutedEventArgs e)
    {
        _loggerFactory.CreateLogger<DashboardWindow>()
            .LogInformation("Déconnexion de l’administrateur {AdminUserId}.", _currentAdmin.UserId);
        ((App)Application.Current).ShowLoginAfterLogout();
        Close();
    }

    private async void ChangePassword_Click(object sender, RoutedEventArgs e) => await ShowScopedWindow(provider =>
        new ChangePasswordWindow(provider.GetRequiredService<AuthenticationService>(), _currentAdmin,
            provider.GetRequiredService<ILogger<ChangePasswordViewModel>>(),
            provider.GetRequiredService<AsyncRequestQueue>()));
    private async void Clients_Click(object sender, RoutedEventArgs e) => await ShowScopedWindow(provider =>
        new ClientsWindow(provider.GetRequiredService<ClientManagementService>(),
            provider.GetRequiredService<ILogger<ClientsViewModel>>(), provider.GetRequiredService<AsyncRequestQueue>()));
    private async void Catalog_Click(object sender, RoutedEventArgs e) => await ShowScopedWindow(provider =>
        new CatalogWindow(provider.GetRequiredService<CatalogManagementService>(),
            provider.GetRequiredService<ILogger<CatalogViewModel>>(), provider.GetRequiredService<AsyncRequestQueue>()));
    private async void Availability_Click(object sender, RoutedEventArgs e) => await ShowScopedWindow(provider =>
        new AvailabilityWindow(provider.GetRequiredService<ReservationManagementService>(),
            provider.GetRequiredService<CatalogManagementService>(), provider.GetRequiredService<ILogger<AvailabilityViewModel>>(),
            provider.GetRequiredService<AsyncRequestQueue>()));
    private async void Payments_Click(object sender, RoutedEventArgs e) => await ShowScopedWindow(provider =>
        new PaymentsWindow(provider.GetRequiredService<PaymentManagementService>(), _currentAdmin,
            provider.GetRequiredService<ILogger<PaymentsViewModel>>(), provider.GetRequiredService<AsyncRequestQueue>()));
    private async void Reservations_Click(object sender, RoutedEventArgs e) => await ShowScopedWindow(provider =>
        new ReservationsWindow(provider.GetRequiredService<ReservationManagementService>(),
            provider.GetRequiredService<ReservationDocumentService>(), provider.GetRequiredService<SmtpEmailSender>(),
            provider.GetRequiredService<ClientManagementService>(), provider.GetRequiredService<CatalogManagementService>(),
            _currentAdmin, provider.GetRequiredService<ILoggerFactory>(), provider.GetRequiredService<AsyncRequestQueue>()));
    private async void ImportExport_Click(object sender, RoutedEventArgs e) => await ShowScopedWindow(provider =>
        new ImportExportWindow(provider.GetRequiredService<ImportExportService>(),
            provider.GetRequiredService<ILogger<ImportExportViewModel>>(), provider.GetRequiredService<AsyncRequestQueue>()));
    private async void Overview_Click(object sender, RoutedEventArgs e) => await ShowScopedWindow(provider =>
        new OverviewWindow(provider.GetRequiredService<AdminDashboardService>(),
            provider.GetRequiredService<ILogger<OverviewViewModel>>(), provider.GetRequiredService<AsyncRequestQueue>()));
}

