using Hotel.Data.Models.Enums;

namespace Hotel.Data.Models;

/// <summary>
/// Chambre physique de l'hôtel. Son état est uniquement EnService ou EnMaintenance :
/// libre/occupée se déduit des réservations.
/// </summary>
public class Chambre
{
    public int Id { get; set; }

    /// <summary>Numéro affiché de la chambre (unique). Texte pour accepter par exemple "101" ou "12B".</summary>
    public string Numero { get; set; } = string.Empty;

    public int Etage { get; set; }

    public EtatChambre Etat { get; set; } = EtatChambre.EnService;

    public int TypeChambreId { get; set; }

    // Navigations
    public TypeChambre TypeChambre { get; set; } = null!;

    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
}
