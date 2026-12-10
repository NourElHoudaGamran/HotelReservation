using Hotel.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Data.Data;

/// <summary>
/// Contexte Entity Framework Core utilisé par Hotel.Admin, Hotel.Web et les tests.
/// Le conteneur fournit une instance scoped, isolée selon la portée d'opération ou de fenêtre.
/// La configuration détaillée de chaque entité est dans le dossier Configurations.
/// </summary>
public class HotelDbContext : DbContext
{
    public HotelDbContext(DbContextOptions<HotelDbContext> options)
        : base(options)
    {
    }

    public DbSet<Utilisateur> Utilisateurs => Set<Utilisateur>();

    public DbSet<Client> Clients => Set<Client>();

    public DbSet<TypeChambre> TypesChambre => Set<TypeChambre>();

    public DbSet<ImageChambre> ImagesChambre => Set<ImageChambre>();

    public DbSet<Chambre> Chambres => Set<Chambre>();

    public DbSet<Reservation> Reservations => Set<Reservation>();

    public DbSet<Paiement> Paiements => Set<Paiement>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Applique toutes les classes IEntityTypeConfiguration<T> de Hotel.Data (une par entité).
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(HotelDbContext).Assembly);
    }
}
