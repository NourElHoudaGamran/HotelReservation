using System.Text.Json.Nodes;
using Hotel.Data.Services;
using Microsoft.Extensions.Configuration;

namespace Hotel.Data.Configuration;

public static class EmailSettingsResolver
{
    public static EmailSettings Resolve()
    {
        var settings = new EmailSettings();
        var root = FindSolutionRoot(Directory.GetCurrentDirectory());
        if (root is not null)
        {
            var candidates = new[]
            {
                Path.Combine(root, "Hotel.Admin", "appsettings.Local.json"),
                Path.Combine(root, "Hotel.Web", "appsettings.Local.json")
            };
            foreach (var path in candidates)
            {
                if (!File.Exists(path)) continue;
                var email = JsonNode.Parse(File.ReadAllText(path))?["Email"];
                if (email is null) continue;
                settings = new EmailSettings
                {
                    Host = email["Host"]?.GetValue<string>() ?? string.Empty,
                    Port = email["Port"]?.GetValue<int>() ?? 587,
                    UseTls = email["UseTls"]?.GetValue<bool>() ?? true,
                    Username = email["Username"]?.GetValue<string>() ?? string.Empty,
                    Password = email["Password"]?.GetValue<string>() ?? string.Empty,
                    SenderName = email["SenderName"]?.GetValue<string>() ?? "HotelReservation",
                    SenderAddress = email["SenderAddress"]?.GetValue<string>() ?? string.Empty
                };
                break;
            }
        }

        return ApplyEnvironmentOverrides(settings);
    }

    public static EmailSettings Resolve(IConfiguration configuration)
    {
        var email = configuration.GetSection("Email");
        var settings = new EmailSettings
        {
            Host = email["Host"] ?? string.Empty,
            Port = int.TryParse(email["Port"], out var port) ? port : 587,
            UseTls = !bool.TryParse(email["UseTls"], out var tls) || tls,
            Username = email["Username"] ?? string.Empty,
            Password = email["Password"] ?? string.Empty,
            SenderName = email["SenderName"] ?? "HotelReservation",
            SenderAddress = email["SenderAddress"] ?? string.Empty
        };

        return ApplyEnvironmentOverrides(settings);
    }

    private static EmailSettings ApplyEnvironmentOverrides(EmailSettings settings) => new()
    {
        Host = Environment.GetEnvironmentVariable("HOTELRESERVATION_SMTP_HOST") ?? settings.Host,
        Port = int.TryParse(Environment.GetEnvironmentVariable("HOTELRESERVATION_SMTP_PORT"), out var port) ? port : settings.Port,
        UseTls = bool.TryParse(Environment.GetEnvironmentVariable("HOTELRESERVATION_SMTP_TLS"), out var tls) ? tls : settings.UseTls,
        Username = Environment.GetEnvironmentVariable("HOTELRESERVATION_SMTP_USERNAME") ?? settings.Username,
        Password = Environment.GetEnvironmentVariable("HOTELRESERVATION_SMTP_PASSWORD") ?? settings.Password,
        SenderName = Environment.GetEnvironmentVariable("HOTELRESERVATION_SMTP_SENDER_NAME") ?? settings.SenderName,
        SenderAddress = Environment.GetEnvironmentVariable("HOTELRESERVATION_SMTP_SENDER_ADDRESS") ?? settings.SenderAddress
    };

    private static string? FindSolutionRoot(string directory)
    {
        var current = new DirectoryInfo(directory);
        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "HotelReservation.sln"))) return current.FullName;
            current = current.Parent;
        }
        return null;
    }
}
