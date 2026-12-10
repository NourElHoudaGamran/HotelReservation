using Hotel.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hotel.Data.Data.Configurations;

public class ReservationConfiguration : IEntityTypeConfiguration<Reservation>
{
    public void Configure(EntityTypeBuilder<Reservation> builder)
    {
        builder.ToTable("Reservations", t =>
        {
            // Dernier filet de sécurité côté base (les règles complètes restent dans le code métier).
            t.HasCheckConstraint("CK_Reservations_Dates", "`DateDepart` > `DateArrivee`");      // RG2
            t.HasCheckConstraint("CK_Reservations_Personnes", "`NombrePersonnes` > 0");
            t.HasCheckConstraint("CK_Reservations_PrixTotal", "`PrixTotal` >= 0");
        });

        builder.HasKey(r => r.Id);

        builder.Property(r => r.Code).IsRequired().HasMaxLength(30);
        builder.Property(r => r.ClientId).IsRequired();
        builder.Property(r => r.ChambreId).IsRequired();

        // DateOnly -> colonne MySQL "date" : une nuit = un jour, pas d'heure ni de fuseau horaire.
        builder.Property(r => r.DateArrivee).IsRequired();
        builder.Property(r => r.DateDepart).IsRequired();

        builder.Property(r => r.NombrePersonnes).IsRequired();
        builder.Property(r => r.PrixTotal).IsRequired().HasPrecision(10, 2);

        // Enum stockée en texte ("Confirmee", "EnCours", "Terminee", "Annulee").
        builder.Property(r => r.Statut).IsRequired().HasConversion<string>().HasMaxLength(20);

        builder.Property(r => r.DateCreation).IsRequired().HasPrecision(6);
        builder.Property(r => r.CreeParUtilisateurId).IsRequired();

        // Aucune suppression en cascade : l'historique des réservations doit être conservé (RG9, RG13).
        builder.HasOne(r => r.Client)
            .WithMany(c => c.Reservations)
            .HasForeignKey(r => r.ClientId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.Chambre)
            .WithMany(c => c.Reservations)
            .HasForeignKey(r => r.ChambreId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.CreeParUtilisateur)
            .WithMany(u => u.ReservationsCreees)
            .HasForeignKey(r => r.CreeParUtilisateurId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        // RG10 : code unique.
        builder.HasIndex(r => r.Code).IsUnique().HasDatabaseName("UX_Reservations_Code");

        // Accélère la détection de chevauchement : chambre + statut (Confirmee/EnCours) + dates (RG1).
        // Couvre aussi la clé étrangère ChambreId (première colonne de l'index).
        builder.HasIndex(r => new { r.ChambreId, r.Statut, r.DateArrivee, r.DateDepart })
            .HasDatabaseName("IX_Reservations_Chambre_Statut_Dates");

        // Alertes du jour (arrivées/départs), tableaux de bord, listes filtrées par date ou par statut.
        builder.HasIndex(r => r.DateArrivee).HasDatabaseName("IX_Reservations_DateArrivee");
        builder.HasIndex(r => r.DateDepart).HasDatabaseName("IX_Reservations_DateDepart");
        builder.HasIndex(r => r.Statut).HasDatabaseName("IX_Reservations_Statut");
    }
}
