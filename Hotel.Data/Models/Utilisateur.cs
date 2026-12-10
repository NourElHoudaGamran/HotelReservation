using Hotel.Data.Models.Enums;

namespace Hotel.Data.Models;

/// <summary>
/// Personne qui possède une identité et une connexion : administrateur, employé ou client.
/// Il n'existe pas de table Employe : un employé est un utilisateur de rôle Employe.
/// </summary>
public class Utilisateur
{
    public int Id { get; set; }

    public string Nom { get; set; } = string.Empty;

    public string Prenom { get; set; } = string.Empty;

    /// <summary>Unique parmi tous les utilisateurs (RG6).</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Hash du mot de passe (RG7), jamais le mot de passe en clair.
    /// Null pour un client créé au comptoir dont le compte n'est pas encore activé.
    /// </summary>
    public string? MotDePasseHash { get; set; }

    public RoleUtilisateur Role { get; set; }

    /// <summary>Un utilisateur lié à des réservations ou paiements est désactivé, pas supprimé (RG13).</summary>
    public bool Actif { get; set; } = true;

    public DateTime DateCreation { get; set; } = DateTime.UtcNow;

    // Navigations
    /// <summary>Fiche client (uniquement pour le rôle Client).</summary>
    public Client? Client { get; set; }

    public ICollection<Reservation> ReservationsCreees { get; set; } = new List<Reservation>();

    public ICollection<Paiement> PaiementsEnregistres { get; set; } = new List<Paiement>();
}
