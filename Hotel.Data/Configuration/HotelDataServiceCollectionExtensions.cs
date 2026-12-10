using Hotel.Data.Data;
using Hotel.Data.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Hotel.Data.Configuration;

/// <summary>
/// Enregistrement de HotelDbContext dans l'injection de dépendances.
/// Appelé par Hotel.Web (Program.cs) et Hotel.Admin (App.xaml.cs) avec la chaîne "HotelDb"
/// résolue à partir de leur configuration locale ou de l'environnement.
/// </summary>
public static class HotelDataServiceCollectionExtensions
{
    public static IServiceCollection AddHotelDbContext(this IServiceCollection services, string connectionString)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        return services.AddDbContext<HotelDbContext>(options =>
            HotelDbContextConfigurator.Configure(options, connectionString))
            .AddScoped<AuthenticationService>()
            .AddScoped<UserManagementService>()
            .AddScoped<ClientManagementService>()
            .AddScoped<CatalogManagementService>()
            .AddScoped<ReservationManagementService>()
            .AddScoped<PaymentManagementService>()
            .AddScoped<ReservationDocumentService>()
            .AddScoped<ImportExportService>()
            .AddScoped<AdminDashboardService>();
    }
}
