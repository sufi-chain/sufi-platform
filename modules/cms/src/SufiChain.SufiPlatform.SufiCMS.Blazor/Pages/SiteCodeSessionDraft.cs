using System.Text.Json;

namespace SufiChain.SufiPlatform.SufiCMS.Blazor.Pages;

/// <summary>
/// Unsaved site CSS/JS kept in sessionStorage, keyed by tenant and site, so a reload
/// can offer the text back. Save and discard remove the entry.
/// </summary>
public sealed class SiteCodeSessionDraft
{
    public string Css { get; init; } = string.Empty;

    public string Js { get; init; } = string.Empty;

    public static string StorageKey(Guid? tenantId, Guid siteId) =>
        $"cms.site-code.{(tenantId.HasValue ? tenantId.Value.ToString("N") : "host")}.{siteId:N}";

    public static string Serialize(string? css, string? js) =>
        JsonSerializer.Serialize(new SiteCodeSessionDraft
        {
            Css = css ?? string.Empty,
            Js = js ?? string.Empty
        });

    public static SiteCodeSessionDraft? TryParse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<SiteCodeSessionDraft>(json);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static bool ShouldOfferRestore(SiteCodeSessionDraft? draft, string? savedCss, string? savedJs)
    {
        if (draft == null)
        {
            return false;
        }

        return !string.Equals(draft.Css ?? string.Empty, savedCss ?? string.Empty, StringComparison.Ordinal)
            || !string.Equals(draft.Js ?? string.Empty, savedJs ?? string.Empty, StringComparison.Ordinal);
    }
}
