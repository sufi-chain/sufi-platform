using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Localization;

namespace SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Hooshvare;

/// <summary>Localized shortcut chips for each CMS Hooshvare, keyed like the seeded shortcuts.</summary>
public static class CmsHooshvareShortcuts
{
    private static readonly Dictionary<string, string[]> Ids = new(StringComparer.Ordinal)
    {
        [SufiCMSHooshvareKeys.SiteBuilder] =
        [
            SufiCMSHooshvareKeys.Shortcuts.SiteBuilder.AddSection,
            SufiCMSHooshvareKeys.Shortcuts.SiteBuilder.ImproveSection,
            SufiCMSHooshvareKeys.Shortcuts.SiteBuilder.ProposeDesignSystem
        ],
        [SufiCMSHooshvareKeys.Writer] =
        [
            SufiCMSHooshvareKeys.Shortcuts.Writer.DraftPost,
            SufiCMSHooshvareKeys.Shortcuts.Writer.Rewrite,
            SufiCMSHooshvareKeys.Shortcuts.Writer.SeoMeta,
            SufiCMSHooshvareKeys.Shortcuts.Writer.Translate
        ],
        [SufiCMSHooshvareKeys.SiteOps] =
        [
            SufiCMSHooshvareKeys.Shortcuts.SiteOps.AuditSite,
            SufiCMSHooshvareKeys.Shortcuts.SiteOps.AccessibilityCheck,
            SufiCMSHooshvareKeys.Shortcuts.SiteOps.PerformanceCheck,
            SufiCMSHooshvareKeys.Shortcuts.SiteOps.SuggestRedirects,
            SufiCMSHooshvareKeys.Shortcuts.SiteOps.ExplainTrend,
            SufiCMSHooshvareKeys.Shortcuts.SiteOps.DraftReply
        ]
    };

    public static IReadOnlyList<string> For(string hooshvareKey, IStringLocalizer localizer, params string[] only)
    {
        if (!Ids.TryGetValue(hooshvareKey, out var ids))
        {
            return Array.Empty<string>();
        }

        var role = hooshvareKey[(hooshvareKey.IndexOf(':') + 1)..];
        return ids
            .Where(id => only.Length == 0 || only.Contains(id, StringComparer.Ordinal))
            .Select(id => localizer[$"CmsHooshvare:Shortcut:{role}:{id}"].Value)
            .ToList();
    }
}
