using Hotel.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hotel.Data.Data.Configurations;

public class TypeChambreConfiguration : IEntityTypeConfiguration<TypeChambre>
{
    public void Configure(EntityTypeBuilder<TypeChambre> builder)
    {
        builder.ToTable("TypesChambre", t =>
        {
            t.HasCheckConstraint("CK_TypesChambre_Capacite", "`Capacite` > 0");
            t.HasCheckConstraint("CK_TypesChambre_Tarif", "`TarifParNuit` >= 0");
        });

        builder.HasKey(t => t.Id);

        builder.Property(t => t.Nom).IsRequired().HasMaxLength(100);
        builder.Property(t => t.Description).HasMaxLength(2000);
        builder.Property(t => t.Capacite).IsRequired();
        builder.Property(t => t.TarifParNuit).IsRequired().HasPrecision(10, 2);

        builder.HasIndex(t => t.Nom).HasDatabaseName("IX_TypesChambre_Nom");
    }
}
