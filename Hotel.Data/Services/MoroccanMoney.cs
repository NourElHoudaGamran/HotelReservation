using System.Globalization;

namespace Hotel.Data.Services;

/// <summary>
/// Formats amounts for the Moroccan market, independently of the host machine culture.
/// </summary>
public static class MoroccanMoney
{
    private static readonly CultureInfo MoroccanCulture = CultureInfo.GetCultureInfo("fr-MA");

    public static string Format(decimal amount) => $"{amount.ToString("N2", MoroccanCulture)} MAD";

    public static string Format(decimal? amount) => amount.HasValue ? Format(amount.Value) : "—";
}
