using System;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Blazor;

/// <summary>
/// CMS public layout type, analogous to SufiTheme's <c>SufiLayouts</c>. The host's <c>ZoneLayoutResolver</c>
/// returns <see cref="Public"/> for CMS-owned routes; the layout adds no platform chrome, so the site's own
/// HTML and CSS are the whole page.
/// </summary>
public static class CMSLayouts
{
    private static Type? _publicLayout;

    public static Type Public
    {
        get => _publicLayout ?? throw new InvalidOperationException(
            "CMS Public layout type has not been registered. Ensure SufiChain.SufiPlatform.SufiCMS.Public.Blazor is properly configured.");
        set => _publicLayout = value;
    }
}
