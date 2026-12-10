using Hotel.Data.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Hotel.Data.Data;

/// <summary>
/// Utilisée UNIQUEMENT par les outils EF Core (dotnet ef migrations ...) pour créer HotelDbContext
/// sans lancer Hotel.Admin ou Hotel.Web. Les applications n'utilisent pas cette classe.
/// </summary>
public class HotelDbContextFactory : IDesignTimeDbContextFactory<HotelDbContext>
{
    public HotelDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<HotelDbContext>();
        HotelDbContextConfigurator.Configure(options, ConnectionStringResolver.Resolve());
        return new HotelDbContext(options.Options);
    }
}
