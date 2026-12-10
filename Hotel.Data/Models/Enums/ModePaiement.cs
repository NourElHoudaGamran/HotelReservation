namespace Hotel.Data.Models.Enums;

/// <summary>
/// Mode de paiement enregistré par l'administrateur (aucun paiement bancaire en ligne).
/// </summary>
public enum ModePaiement
{
    Especes = 0,
    Carte = 1,
    Virement = 2
}
