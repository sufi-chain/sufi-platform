using System.Globalization;
using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiCMS.Blocks;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Blazor.Blocks;

/// <summary>
/// Base for <c>&lt;cms-block&gt;</c> components. Blocks emit semantic markup with <c>cms-*</c> class hooks and no
/// styles of their own, so the site's CSS and design tokens decide how they look.
/// </summary>
public abstract class CmsBlockComponentBase : PublicCMSComponentBase
{
    [Parameter] public Dictionary<string, string> Attributes { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    [Parameter] public CmsBlockRenderContext Context { get; set; } = new();

    protected string Culture => string.IsNullOrEmpty(Context.Culture) ? Context.Site.DefaultCulture : Context.Culture;

    protected string? Attr(string name) =>
        Attributes.TryGetValue(name, out var value) && !string.IsNullOrWhiteSpace(value) ? value.Trim() : null;

    protected int IntAttr(string name, int defaultValue, int min, int max) =>
        int.TryParse(Attr(name), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
            ? Math.Clamp(value, min, max)
            : defaultValue;

    protected bool BoolAttr(string name, bool defaultValue) =>
        Attr(name) is { } value ? !string.Equals(value, "false", StringComparison.OrdinalIgnoreCase) && value != "0" : defaultValue;

    protected string? QueryValue(string name) =>
        Context.Query.TryGetValue(name, out var value) && !string.IsNullOrWhiteSpace(value) ? value!.Trim() : null;

    protected int CurrentPageNumber =>
        int.TryParse(QueryValue("page"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var page) && page > 1 ? page : 1;

    protected string LocalUrl(string path) => CmsUrls.Localize(path, Culture, Context.Site.DefaultCulture);

    protected string CurrentPath => string.IsNullOrEmpty(Context.RequestPath) ? "/" : Context.RequestPath!;

    /// <summary>The current path with the given query values; null values are dropped.</summary>
    protected string WithQuery(params (string Name, string? Value)[] values)
    {
        var parts = values
            .Where(v => !string.IsNullOrWhiteSpace(v.Value))
            .Select(v => Uri.EscapeDataString(v.Name) + "=" + Uri.EscapeDataString(v.Value!))
            .ToList();
        return parts.Count == 0 ? CurrentPath : CurrentPath + "?" + string.Join("&", parts);
    }

    protected string FormatDate(DateTime? value)
    {
        if (!value.HasValue)
        {
            return string.Empty;
        }

        try
        {
            return value.Value.ToString("D", CultureInfo.GetCultureInfo(Culture));
        }
        catch (CultureNotFoundException)
        {
            return value.Value.ToString("D", CultureInfo.InvariantCulture);
        }
    }

    protected static string IsoDate(DateTime? value) => value?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? string.Empty;
}
