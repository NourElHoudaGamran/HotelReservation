namespace Hotel.Data.Models;

/// <summary>
/// Informations propres aux clients. Liée à un seul utilisateur de rôle Client.
/// </summary>
public class Client
{
    public int Id { get; set; }

    /// <summary>Clé étrangère obligatoire et unique vers Utilisateur (relation 1 à 1).</summary>
    public int UtilisateurId { get; set; }

    public string? Telephone { get; set; }

    public string? NumeroPieceIdentite { get; set; }

    public DateTime DateCreation { get; set; } = DateTime.UtcNow;

    // Navigations
    public Utilisateur Utilisateur { get; set; } = null!;

    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
}
