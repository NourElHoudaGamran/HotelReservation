namespace Hotel.Web.Models;

internal static class CatalogRoomPhotos
{
    public static string IllustrationCategory(string name)
    {
        if (name.Contains("suite", StringComparison.OrdinalIgnoreCase))
            return "suite";
        if (name.Contains("confort", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("comfort", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("deluxe", StringComparison.OrdinalIgnoreCase))
            return "confort";
        return "standard";
    }

    public static bool IsDemoPlaceholder(string? fileName) =>
        string.Equals(fileName, "Chambre-Test-Confort.png", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(fileName, "Chambre-Test-Economique.png", StringComparison.OrdinalIgnoreCase);

    public static string MimeType(string? fileName) => Path.GetExtension(fileName ?? "").ToLowerInvariant() switch
    {
        ".png" => "image/png",
        ".webp" => "image/webp",
        ".bmp" => "image/bmp",
        _ => "image/jpeg"
    };
}
