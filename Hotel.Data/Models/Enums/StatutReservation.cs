namespace Hotel.Data.Models.Enums;

/// <summary>
/// Cycle de vie d'une réservation : Confirmee -> EnCours -> Terminee, ou Confirmee -> Annulee.
/// Seules les réservations Confirmee et EnCours bloquent une chambre.
/// </summary>
public enum StatutReservation
{
    Confirmee = 0,
    EnCours = 1,
    Terminee = 2,
    Annulee = 3
}
