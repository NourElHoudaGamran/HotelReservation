using Microsoft.EntityFrameworkCore;
using Pomelo.EntityFrameworkCore.MySql.Infrastructure;

namespace Hotel.Data.Configuration;

/// <summary>
/// Point unique de configuration MySQL (Pomelo) de HotelDbContext.
/// Utilisé par l'enregistrement dans les applications ET par la fabrique de conception (migrations).
/// </summary>
public static class HotelDbContextConfigurator
{
    /// <summary>
    /// Version de MySQL ciblée. Elle est fixée (au lieu d'être détectée) pour que ni le démarrage
    /// des applications ni la génération des migrations n'aient besoin de joindre le serveur.
    /// </summary>
    public static readonly ServerVersion MySqlVersion = new MySqlServerVersion(new Version(8, 4, 0));

    public static DbContextOptionsBuilder Configure(DbContextOptionsBuilder options, string connectionString)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        return options.UseMySql(connectionString, MySqlVersion);
    }
}
