using System.Text.Json;

namespace SufiChain.SufiPlatform.SufiCMS.Delivery;

public readonly struct CmsCultureText
{
    public CmsCultureText(string? value, bool usedDefaultCultureFallback)
    {
        Value = value;
        UsedDefaultCultureFallback = usedDefaultCultureFallback;
    }

    public string? Value { get; }
    public bool UsedDefaultCultureFallback { get; }
}

/// <summary>
/// Picks a per-culture branding value. A missing culture uses the site default culture, then the unlocalized value.
/// It never selects fa unless fa was requested or fa is the default culture.
/// </summary>
public static class CmsCultureBranding
{
    public static IReadOnlyDictionary<string, string> ParseMap(string? json)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(json))
        {
            return map;
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return map;
            }

            foreach (var property in document.RootElement.EnumerateObject())
            {
                if (property.Value.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(property.Name))
                {
                    continue;
                }

                var value = property.Value.GetString();
                if (string.IsNullOrWhiteSpace(value))
                {
                    continue;
                }

                map[property.Name.Trim()] = value.Trim();
            }
        }
        catch (JsonException)
        {
            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }

        return map;
    }

    public static CmsCultureText Resolve(
        string? requestedCulture,
        string? defaultCulture,
        IReadOnlyDictionary<string, string>? values,
        string? unlocalized)
    {
        if (TryGet(values, requestedCulture, out var requested))
        {
            return new CmsCultureText(requested, false);
        }

        var requestedDiffersFromDefault = !string.IsNullOrWhiteSpace(requestedCulture)
            && !string.Equals(requestedCulture.Trim(), defaultCulture?.Trim(), StringComparison.OrdinalIgnoreCase);
        if (requestedDiffersFromDefault && TryGet(values, defaultCulture, out var fallback))
        {
            return new CmsCultureText(fallback, true);
        }

        if (string.IsNullOrWhiteSpace(requestedCulture) && TryGet(values, defaultCulture, out var fromDefault))
        {
            return new CmsCultureText(fromDefault, false);
        }

        if (!string.IsNullOrWhiteSpace(unlocalized))
        {
            return new CmsCultureText(unlocalized.Trim(), false);
        }

        if (TryGet(values, defaultCulture, out var defaultValue))
        {
            return new CmsCultureText(defaultValue, requestedDiffersFromDefault);
        }

        return new CmsCultureText(null, false);
    }

    private static bool TryGet(IReadOnlyDictionary<string, string>? values, string? culture, out string value)
    {
        value = string.Empty;
        if (values == null || string.IsNullOrWhiteSpace(culture))
        {
            return false;
        }

        if (!values.TryGetValue(culture.Trim(), out var found) || string.IsNullOrWhiteSpace(found))
        {
            return false;
        }

        value = found.Trim();
        return true;
    }
}
