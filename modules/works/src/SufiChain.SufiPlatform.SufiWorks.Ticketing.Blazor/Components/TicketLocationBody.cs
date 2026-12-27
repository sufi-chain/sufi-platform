using System.Globalization;
using System.Text.RegularExpressions;
using SufiChain.SufiBlazor.Components.Maps;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor.Components;

/// <summary>
/// Formats and parses location comment bodies shared via the ticket composer.
/// </summary>
internal static partial class TicketLocationBody
{
    private static readonly Regex OpenStreetMapUrlRegex = OpenStreetMapUrlPattern();

    public static string Format(SbGeoPosition position)
    {
        var label = string.IsNullOrWhiteSpace(position.Label)
            ? string.Create(CultureInfo.InvariantCulture, $"{position.Latitude:F5}, {position.Longitude:F5}")
            : position.Label!;
        var mapUrl = SbGeoPosition.GetOpenStreetMapUrl(position.Latitude, position.Longitude);
        return $"📍 {label}{Environment.NewLine}{mapUrl}";
    }

    public static bool TryParse(string? body, out SbGeoPosition position)
    {
        position = new SbGeoPosition();
        if (string.IsNullOrWhiteSpace(body))
        {
            return false;
        }

        var trimmed = body.Trim();
        if (!trimmed.Contains("openstreetmap.org", StringComparison.OrdinalIgnoreCase) &&
            !trimmed.StartsWith("📍", StringComparison.Ordinal))
        {
            return false;
        }

        var match = OpenStreetMapUrlRegex.Match(trimmed);
        if (!match.Success ||
            !double.TryParse(match.Groups["lat"].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var lat) ||
            !double.TryParse(match.Groups["lon"].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var lon))
        {
            return false;
        }

        var label = ExtractLabel(trimmed, match.Value);
        position = new SbGeoPosition
        {
            Latitude = lat,
            Longitude = lon,
            Label = label
        };
        return true;
    }

    private static string? ExtractLabel(string body, string matchedUrl)
    {
        var withoutUrl = body.Replace(matchedUrl, string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("📍", string.Empty, StringComparison.Ordinal)
            .Trim();

        return string.IsNullOrWhiteSpace(withoutUrl) ? null : withoutUrl;
    }

    [GeneratedRegex(
        @"https://www\.openstreetmap\.org/\?mlat=(?<lat>-?\d+(?:\.\d+)?)&mlon=(?<lon>-?\d+(?:\.\d+)?)[^\s]*",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex OpenStreetMapUrlPattern();
}
