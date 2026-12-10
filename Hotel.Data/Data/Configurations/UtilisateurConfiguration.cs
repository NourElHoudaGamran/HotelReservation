using Hotel.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hotel.Data.Data.Configurations;

public class UtilisateurConfiguration : IEntityTypeConfiguration<Utilisateur>
{
    public void Configure(EntityTypeBuilder<Utilisateur> builder)
    {
        builder.ToTable("Utilisateurs");

        builder.HasKey(u => u.Id);

        builder.Property(u => u.Nom).IsRequired().HasMaxLength(100);
        builder.Property(u => u.Prenom).IsRequired().HasMaxLength(100);
        builder.Property(u => u.Email).IsRequired().HasMaxLength(254);

        // Nullable : client créé au comptoir sans compte activé.
        builder.Property(u => u.MotDePasseHash).HasMaxLength(255);

        // Enum stockée en texte ("Admin", "Employe", "Client") : lisible et stable.
        builder.Property(u => u.Role).IsRequired().HasConversion<string>().HasMaxLength(20);

        builder.Property(u => u.Actif).IsRequired();
        builder.Property(u => u.DateCreation).IsRequired().HasPrecision(6);

        // RG6 : email unique parmi tous les utilisateurs.
        builder.HasIndex(u => u.Email).IsUnique().HasDatabaseName("UX_Utilisateurs_Email");
        builder.HasIndex(u => u.Role).HasDatabaseName("IX_Utilisateurs_Role");
    }
}
