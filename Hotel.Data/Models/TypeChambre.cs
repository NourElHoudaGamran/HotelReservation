namespace Hotel.Data.Models;

/// <summary>
/// Modèle de chambre (simple, double, suite...) : description, capacité et tarif par nuit.
/// </summary>
public class TypeChambre
{
    public int Id { get; set; }

    public string Nom { get; set; } = string.Empty;

    public string? Description { get; set; }

    /// <summary>Nombre maximum de personnes (RG3).</summary>
    public int Capacite { get; set; }

    /// <summary>
    /// Tarif actuel par nuit. Un changement de tarif ne modifie pas les réservations existantes,
    /// car leur prix total est copié dans Reservation.PrixTotal à la création (RG4).
    /// </summary>
    public decimal TarifParNuit { get; set; }

    // Navigations
    public ICollection<Chambre> Chambres { get; set; } = new List<Chambre>();

    public ICollection<ImageChambre> Images { get; set; } = new List<ImageChambre>();
}
