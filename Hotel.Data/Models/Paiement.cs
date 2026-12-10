using Hotel.Data.Models.Enums;

namespace Hotel.Data.Models;

/// <summary>
/// Paiement (acompte ou solde) enregistré pour une réservation. L'application ne débite rien (hors périmètre).
/// Les paiements sont conservés même si la réservation est annulée (RG9).
/// </summary>
public class Paiement
{
    public int Id { get; set; }

    public int ReservationId { get; set; }

    /// <summary>Strictement supérieur à 0 (RG8). La somme des paiements ne doit pas dépasser Reservation.PrixTotal.</summary>
    public decimal Montant { get; set; }

    public ModePaiement ModePaiement { get; set; }

    public DateTime DatePaiement { get; set; } = DateTime.UtcNow;

    public int EnregistreParUtilisateurId { get; set; }

    // Navigations
    public Reservation Reservation { get; set; } = null!;

    public Utilisateur EnregistrePar { get; set; } = null!;
}
