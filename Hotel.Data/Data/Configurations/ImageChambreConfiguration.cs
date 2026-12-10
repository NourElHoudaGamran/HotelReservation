using Hotel.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hotel.Data.Data.Configurations;

public class ImageChambreConfiguration : IEntityTypeConfiguration<ImageChambre>
{
    public void Configure(EntityTypeBuilder<ImageChambre> builder)
    {
        builder.ToTable("ImagesChambre");

        builder.HasKey(i => i.Id);

        // Image stockée dans MySQL (mediumblob = 16 Mo maximum ; la limite réelle sera plus basse, côté application).
        builder.Property(i => i.ContenuImage).IsRequired().HasColumnType("mediumblob");
        builder.Property(i => i.NomFichier).IsRequired().HasMaxLength(255);
        builder.Property(i => i.EstImagePrincipale).IsRequired();
        builder.Property(i => i.TypeChambreId).IsRequired();

        // Cascade sûre : les images n'ont aucun sens sans leur type de chambre et ne font pas partie de l'historique.
        builder.HasOne(i => i.TypeChambre)
            .WithMany(t => t.Images)
            .HasForeignKey(i => i.TypeChambreId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        // Sert aussi d'index de la clé étrangère (TypeChambreId en première colonne).
        builder.HasIndex(i => new { i.TypeChambreId, i.EstImagePrincipale })
            .HasDatabaseName("IX_ImagesChambre_Type_Principale");
    }
}
