namespace SufiChain.SufiPlatform.SufiCMS.Delivery;

/// <summary>
/// Maps the browser IANA time zone, stored in the <c>__timezone</c> cookie by
/// <c>wwwroot/js/browser-preferences.js</c>, to a public site culture.
/// Keep the zone lists aligned with that script.
/// </summary>
public static class BrowserTimeZoneCultures
{
    public const string CookieName = "__timezone";

    private static readonly HashSet<string> ArabicTimeZones = new(StringComparer.Ordinal)
    {
        "Africa/Algiers",
        "Africa/Cairo",
        "Africa/Casablanca",
        "Africa/Djibouti",
        "Africa/El_Aaiun",
        "Africa/Khartoum",
        "Africa/Mogadishu",
        "Africa/Nouakchott",
        "Africa/Tripoli",
        "Africa/Tunis",
        "Asia/Aden",
        "Asia/Amman",
        "Asia/Baghdad",
        "Asia/Bahrain",
        "Asia/Beirut",
        "Asia/Damascus",
        "Asia/Dubai",
        "Asia/Gaza",
        "Asia/Hebron",
        "Asia/Kuwait",
        "Asia/Muscat",
        "Asia/Qatar",
        "Asia/Riyadh",
        "Indian/Comoro"
    };

    private static readonly HashSet<string> SpanishTimeZones = new(StringComparer.Ordinal)
    {
        "Africa/Ceuta",
        "Atlantic/Canary",
        "Europe/Madrid",
        "America/Asuncion",
        "America/Bogota",
        "America/Caracas",
        "America/Costa_Rica",
        "America/Coyhaique",
        "America/Cuba",
        "America/El_Salvador",
        "America/Galapagos",
        "America/Guatemala",
        "America/Guayaquil",
        "America/Havana",
        "America/La_Paz",
        "America/Lima",
        "America/Managua",
        "America/Mexico_City",
        "America/Bahia_Banderas",
        "America/Cancun",
        "America/Chihuahua",
        "America/Ciudad_Juarez",
        "America/Hermosillo",
        "America/Matamoros",
        "America/Mazatlan",
        "America/Merida",
        "America/Monterrey",
        "America/Montevideo",
        "America/Ojinaga",
        "America/Panama",
        "America/Puerto_Rico",
        "America/Punta_Arenas",
        "America/Santiago",
        "America/Santo_Domingo",
        "America/Tegucigalpa",
        "America/Tijuana",
        "Pacific/Easter"
    };

    public static string Resolve(string? timeZone)
    {
        if (string.IsNullOrWhiteSpace(timeZone))
        {
            return "en";
        }

        if (string.Equals(timeZone, "Asia/Tehran", StringComparison.Ordinal))
        {
            return "fa";
        }

        if (ArabicTimeZones.Contains(timeZone))
        {
            return "ar";
        }

        if (SpanishTimeZones.Contains(timeZone) || timeZone.StartsWith("America/Argentina/", StringComparison.Ordinal))
        {
            return "es";
        }

        return "en";
    }
}
