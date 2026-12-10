using Hotel.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hotel.Data.Data.Configurations;

public class PaiementConfiguration : IEntityTypeConfiguration<Paiement>
{
    public void Configure(EntityTypeBuilder<Paiement> builder)
    {
        builder.ToTable("Paiements", t =>
        {
            t.HasCheckConstraint("CK_Paiements_Montant", "`Montant` > 0"); // RG8
        });

        builder.HasKey(p => p.Id);

        builder.Property(p => p.ReservationId).IsRequired();
        builder.Property(p => p.Montant).IsRequired().HasPrecision(10, 2);

        // Enum stockée en texte ("Especes", "Carte", "Virement").
        builder.Property(p => p.ModePaiement).IsRequired().HasConversion<string>().HasMaxLength(20);

        builder.Property(p => p.DatePaiement).IsRequired().HasPrecision(6);
        builder.Property(p => p.EnregistreParUtilisateurId).IsRequired();

        // Restrict : les paiements restent dans l'historique même si la réservation est annulée (RG9).
        builder.HasOne(p => p.Reservation)
            .WithMany(r => r.Paiements)
            .HasForeignKey(p => p.ReservationId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.EnregistrePar)
            .WithMany(u => u.PaiementsEnregistres)
            .HasForeignKey(p => p.EnregistreParUtilisateurId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(p => p.DatePaiement).HasDatabaseName("IX_Paiements_DatePaiement"); // filtre par date (BO-08)
    }
}
