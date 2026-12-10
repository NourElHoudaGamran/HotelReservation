namespace Hotel.Data.Models;

/// <summary>
/// Image d'un type de chambre, stockée directement dans MySQL (cahier des charges, section 9.4).
/// La taille maximale des fichiers sera contrôlée par l'application lors de l'ajout.
/// </summary>
public class ImageChambre
{
    public int Id { get; set; }

    public byte[] ContenuImage { get; set; } = Array.Empty<byte>();

    public string NomFichier { get; set; } = string.Empty;

    /// <summary>Une seule image principale par type (règle à appliquer par le code métier).</summary>
    public bool EstImagePrincipale { get; set; }

    public int TypeChambreId { get; set; }

    // Navigation
    public TypeChambre TypeChambre { get; set; } = null!;
}
