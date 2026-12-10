using Hotel.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hotel.Data.Data.Configurations;

public class ChambreConfiguration : IEntityTypeConfiguration<Chambre>
{
    public void Configure(EntityTypeBuilder<Chambre> builder)
    {
        builder.ToTable("Chambres");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Numero).IsRequired().HasMaxLength(10);
        builder.Property(c => c.Etage).IsRequired();

        // Enum stockée en texte ("EnService", "EnMaintenance"). Pas d'état libre/occupée (calculé via les réservations).
        builder.Property(c => c.Etat).IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.Property(c => c.TypeChambreId).IsRequired();

        // Restrict : un type de chambre ne peut pas être supprimé tant qu'il a des chambres (RG13).
        builder.HasOne(c => c.TypeChambre)
            .WithMany(t => t.Chambres)
            .HasForeignKey(c => c.TypeChambreId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(c => c.Numero).IsUnique().HasDatabaseName("UX_Chambres_Numero");
        builder.HasIndex(c => c.Etat).HasDatabaseName("IX_Chambres_Etat");
        builder.HasIndex(c => c.Etage).HasDatabaseName("IX_Chambres_Etage");
    }
}
