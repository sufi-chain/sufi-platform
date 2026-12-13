using System;
using System.Collections.Generic;
using System.Linq;

namespace SufiChain.SufiPlatform.SufiCMS;

/// <summary>
/// Rules for opening a CMS document in the admin editor. Drafts are readable.
/// A host-owned section template stays visible to a tenant for reading only.
/// A write is allowed only when the page belongs to the current tenant (both null on the host).
/// </summary>
public static class CmsEditorPageLookup
{
    public static bool IsHostSectionTemplateForTenant(
        bool isSectionTemplate,
        Guid? pageTenantId,
        int variantCount,
        Guid? currentTenantId)
    {
        return currentTenantId != null
               && pageTenantId == null
               && isSectionTemplate
               && variantCount > 0;
    }

    public static bool CanCurrentTenantWrite(Guid? pageTenantId, Guid? currentTenantId)
    {
        return pageTenantId == currentTenantId;
    }

    /// <summary>
    /// Picks a culture that has a variant. Publication state is not consulted.
    /// </summary>
    public static string? SelectEditorCulture(
        IReadOnlyCollection<string> cultures,
        string? defaultCulture,
        string? preferredCulture,
        string? currentCulture)
    {
        foreach (var candidate in new[] { preferredCulture, currentCulture, defaultCulture })
        {
            if (string.IsNullOrWhiteSpace(candidate))
            {
                continue;
            }

            var match = cultures.FirstOrDefault(culture =>
                string.Equals(culture, candidate, StringComparison.OrdinalIgnoreCase));
            if (match != null)
            {
                return match;
            }
        }

        return cultures.FirstOrDefault();
    }
}
