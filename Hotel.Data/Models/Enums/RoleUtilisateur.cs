namespace Hotel.Data.Models.Enums;

/// <summary>
/// Rôle d'un utilisateur (un seul rôle par utilisateur).
/// Stocké en base sous forme de texte : ne pas renommer les valeurs sans migration de données.
/// </summary>
public enum RoleUtilisateur
{
    Admin = 0,
    Employe = 1,
    Client = 2
}
