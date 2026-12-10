using Hotel.Data.Models.Enums;

namespace Hotel.Data.Models;

/// <summary>
/// Réservation d'UNE chambre physique par UN client sur une période.
/// DateDepart n'est pas une nuit réservée : un départ le 15 et une arrivée le 15 sont compatibles (RG1).
/// </summary>
public class Reservation
{
    public int Id { get; set; }

    /// <summary>Code unique, par exemple RES-2026-0001 (RG10). Utilisé pour le QR Code.</summary>
    public string Code { get; set; } = string.Empty;

    public int ClientId { get; set; }

    public int ChambreId { get; set; }

    public DateOnly DateArrivee { get; set; }

    public DateOnly DateDepart { get; set; }

    public int NombrePersonnes { get; set; }

    /// <summary>Prix total figé à la création (tarif x nuits). Ne suit pas les changements de tarif (RG4).</summary>
    public decimal PrixTotal { get; set; }

    public StatutReservation Statut { get; set; } = StatutReservation.Confirmee;

    public DateTime DateCreation { get; set; } = DateTime.UtcNow;

    /// <summary>Utilisateur ayant créé la réservation : l'administrateur, ou le client pour une réservation en ligne.</summary>
    public int CreeParUtilisateurId { get; set; }

    // Navigations
    public Client Client { get; set; } = null!;

    public Chambre Chambre { get; set; } = null!;

    public Utilisateur CreeParUtilisateur { get; set; } = null!;

    public ICollection<Paiement> Paiements { get; set; } = new List<Paiement>();
}
