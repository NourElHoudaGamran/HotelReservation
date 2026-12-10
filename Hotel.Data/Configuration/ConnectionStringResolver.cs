using System.Text.Json.Nodes;

namespace Hotel.Data.Configuration;

/// <summary>
/// Retrouve la chaîne de connexion MySQL en développement SANS qu'aucun mot de passe ne soit dans le code.
/// Utilisé par la fabrique de conception (migrations). Ordre de recherche :
///   1. variable d'environnement HOTELRESERVATION_CONNECTION ;
///   2. fichier appsettings.Local.json (ignoré par Git), clé ConnectionStrings:HotelDb, cherché dans
///      le dossier courant puis dans Hotel.Web et Hotel.Admin à la racine de la solution.
/// </summary>
public static class ConnectionStringResolver
{
    public const string EnvironmentVariableName = "HOTELRESERVATION_CONNECTION";
    public const string ConnectionStringName = "HotelDb";
    public const string LocalSettingsFileName = "appsettings.Local.json";

    public static string Resolve()
    {
        var fromEnvironment = Environment.GetEnvironmentVariable(EnvironmentVariableName);
        if (!string.IsNullOrWhiteSpace(fromEnvironment))
        {
            return fromEnvironment;
        }

        foreach (var path in CandidateFiles())
        {
            if (!File.Exists(path))
            {
                continue;
            }

            var value = ReadConnectionString(path);
            if (string.IsNullOrWhiteSpace(value))
            {
                continue;
            }

            if (value.Contains("VOTRE_", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"Le fichier '{path}' contient encore les valeurs d'exemple (VOTRE_UTILISATEUR / VOTRE_MOT_DE_PASSE). " +
                    "Remplacez-les par vos identifiants MySQL.");
            }

            return value;
        }

        throw new InvalidOperationException(
            "Chaîne de connexion MySQL introuvable. Définissez la variable d'environnement " +
            $"{EnvironmentVariableName}, ou créez {LocalSettingsFileName} (copie de appsettings.example.json) " +
            "dans Hotel.Web ou Hotel.Admin. Voir le README.");
    }

    private static string? ReadConnectionString(string path)
    {
        var root = JsonNode.Parse(File.ReadAllText(path));
        return root?["ConnectionStrings"]?[ConnectionStringName]?.GetValue<string>();
    }

    private static IEnumerable<string> CandidateFiles()
    {
        var current = Directory.GetCurrentDirectory();
        yield return Path.Combine(current, LocalSettingsFileName);

        // Remonte jusqu'au dossier contenant HotelReservation.sln.
        var directory = new DirectoryInfo(current);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "HotelReservation.sln")))
            {
                yield return Path.Combine(directory.FullName, "Hotel.Web", LocalSettingsFileName);
                yield return Path.Combine(directory.FullName, "Hotel.Admin", LocalSettingsFileName);
                yield break;
            }

            directory = directory.Parent;
        }
    }
}
