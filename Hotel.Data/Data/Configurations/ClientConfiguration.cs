using Hotel.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hotel.Data.Data.Configurations;

public class ClientConfiguration : IEntityTypeConfiguration<Client>
{
    public void Configure(EntityTypeBuilder<Client> builder)
    {
        builder.ToTable("Clients");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.UtilisateurId).IsRequired();
        builder.Property(c => c.Telephone).HasMaxLength(30);
        builder.Property(c => c.NumeroPieceIdentite).HasMaxLength(50);
        builder.Property(c => c.DateCreation).IsRequired().HasPrecision(6);

        // Relation 1 à 1 : un utilisateur a au plus une fiche client, une fiche client a exactement un utilisateur.
        // Restrict : supprimer un utilisateur ne doit jamais détruire une fiche client ni son historique (RG13).
        builder.HasOne(c => c.Utilisateur)
            .WithOne(u => u.Client)
            .HasForeignKey<Client>(c => c.UtilisateurId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(c => c.UtilisateurId).IsUnique().HasDatabaseName("UX_Clients_UtilisateurId");
        builder.HasIndex(c => c.Telephone).HasDatabaseName("IX_Clients_Telephone"); // recherche par téléphone (BO-03)
    }
}
