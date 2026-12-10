namespace Hotel.Data.Models.Enums;

/// <summary>
/// État administratif d'une chambre. "Occupée" ou "libre" n'est volontairement PAS un état :
/// la disponibilité se calcule à partir des réservations (cahier des charges, section 5.1).
/// </summary>
public enum EtatChambre
{
    EnService = 0,
    EnMaintenance = 1
}
