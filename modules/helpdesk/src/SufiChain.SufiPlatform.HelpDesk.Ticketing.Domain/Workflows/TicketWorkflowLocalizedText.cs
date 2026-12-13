namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;

/// <summary>
/// Per-language text stored on a status. A localization key covers the seeded defaults.
/// </summary>
public class TicketWorkflowLocalizedText
{
    public string? LocalizationKey { get; set; }

    public string? Fa { get; set; }

    public string? En { get; set; }

    public string? Ar { get; set; }

    public string? Es { get; set; }

    public string? TextFor(string? culture)
    {
        if (string.IsNullOrWhiteSpace(culture))
        {
            return null;
        }

        var name = culture.Trim().ToLowerInvariant();
        var dash = name.IndexOf('-');
        if (dash > 0)
        {
            name = name[..dash];
        }

        return name switch
        {
            "fa" => Fa,
            "en" => En,
            "ar" => Ar,
            "es" => Es,
            _ => null
        };
    }

    public void SetText(string culture, string? text)
    {
        var name = culture.Trim().ToLowerInvariant();
        var dash = name.IndexOf('-');
        if (dash > 0)
        {
            name = name[..dash];
        }

        switch (name)
        {
            case "fa":
                Fa = Normalize(text);
                break;
            case "en":
                En = Normalize(text);
                break;
            case "ar":
                Ar = Normalize(text);
                break;
            case "es":
                Es = Normalize(text);
                break;
        }
    }

    public string Resolve(string? culture, string? fallbackCulture, Func<string, string?>? localize)
    {
        var direct = TextFor(culture);
        if (!string.IsNullOrWhiteSpace(direct))
        {
            return direct;
        }

        var fallback = TextFor(fallbackCulture);
        if (!string.IsNullOrWhiteSpace(fallback))
        {
            return fallback;
        }

        if (!string.IsNullOrWhiteSpace(LocalizationKey) && localize != null)
        {
            var fromKey = localize(LocalizationKey);
            if (!string.IsNullOrWhiteSpace(fromKey))
            {
                return fromKey;
            }
        }

        return TextFor("en") ?? LocalizationKey ?? string.Empty;
    }

    private static string? Normalize(string? text) =>
        string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
