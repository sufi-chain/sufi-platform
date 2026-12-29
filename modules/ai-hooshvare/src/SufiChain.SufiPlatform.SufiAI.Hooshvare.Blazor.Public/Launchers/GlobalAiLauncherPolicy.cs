using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Launchers;

/// <summary>
/// Visibility, dock side, and ordering for the one global Hooshvare launcher.
/// </summary>
public static class GlobalAiLauncherPolicy
{
    public const string FullPageRoute = "/panel/ai/agents";

    public static bool CanOpenChatAgent(bool agentsEnabled, bool hasInboxAccess, bool hasAgentsPermission) =>
        agentsEnabled && hasInboxAccess && hasAgentsPermission;

    public static bool CanShow(
        bool authenticated,
        bool hasAiPermission,
        string? path,
        bool suppressed,
        bool agentsEnabled = true,
        bool hasInboxAccess = true)
    {
        _ = agentsEnabled;
        _ = hasInboxAccess;
        if (!authenticated || !hasAiPermission || suppressed)
        {
            return false;
        }

        var normalized = Normalize(path);
        return normalized.StartsWith("/panel", StringComparison.OrdinalIgnoreCase)
            && !IsAgentPage(normalized)
            && !HasOwnAssistant(normalized);
    }

    public static bool IsAgentPage(string? path)
    {
        var normalized = Normalize(path);
        return string.Equals(normalized, FullPageRoute, StringComparison.OrdinalIgnoreCase)
            || normalized.StartsWith(FullPageRoute + "/", StringComparison.OrdinalIgnoreCase);
    }

    public static bool HasOwnAssistant(string? path)
    {
        var normalized = Normalize(path);
        if (Exact(normalized,
                "/panel/cms/analytics",
                "/panel/cms/onboarding",
                "/panel/admin/cms/site",
                "/panel/cms/engagement",
                "/panel/cms/seo",
                "/panel/finance/wallets",
                "/panel/finance/payments",
                "/panel/finance/invoices",
                "/finance/transactions",
                "/panel/admin/ai/workspaces",
                "/panel/admin/audit-logs",
                "/panel/admin/background-jobs",
                "/panel/admin/identity/organization-units",
                "/panel/admin/identity/roles",
                "/panel/admin/identity/users",
                "/panel/admin/localization-management/texts",
                "/panel/admin/saas/tenant-requests",
                "/panel/admin/short-links",
                "/panel/admin/tags",
                "/panel/admin/tags-management/tag-links",
                "/panel/admin/tags-management/tags",
                "/panel/admin/tenant-management/tenants"))
        {
            return true;
        }

        if (normalized.StartsWith("/panel/forms/records", StringComparison.OrdinalIgnoreCase)
            || normalized.StartsWith("/panel/portal/calendar", StringComparison.OrdinalIgnoreCase)
            || normalized.StartsWith("/panel/admin/saas/plans", StringComparison.OrdinalIgnoreCase)
            || (normalized.StartsWith("/panel/admin/menu-management/menus/", StringComparison.OrdinalIgnoreCase)
                && normalized.EndsWith("/items", StringComparison.OrdinalIgnoreCase)))
        {
            return true;
        }

        return HasGuidTail(normalized, "/panel/admin/cms/content/")
            || HasGuidTail(normalized, "/panel/cms/content/")
            || HasGuidTail(normalized, "/panel/cms/pages/")
            || HasGuidTail(normalized, "/panel/admin/cms/section-templates/");
    }

    public static GlobalAiDock Dock(string? cultureName)
    {
        var two = TwoLetter(cultureName);
        return two is "fa" or "ar" ? GlobalAiDock.Left : GlobalAiDock.Right;
    }

    public static bool IsPageAware(IEnumerable<string>? requiredContextKeys)
    {
        if (requiredContextKeys == null)
        {
            return false;
        }

        foreach (var key in requiredContextKeys)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                continue;
            }

            if (key.Contains("page", StringComparison.OrdinalIgnoreCase)
                || key.Equals("route", StringComparison.OrdinalIgnoreCase)
                || key.Equals("surface", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Page hooshvares only. Agents have their own pages and never appear in the floating list.
    /// </summary>
    public static bool IsWidgetHooshvare(HooshvareKind kind) => kind != HooshvareKind.Agent;

    public static bool RelatesToPage(string? path, string? sourceModule)
    {
        if (string.IsNullOrWhiteSpace(sourceModule))
        {
            return false;
        }

        foreach (var module in ModulesFor(Normalize(path)))
        {
            if (sourceModule.Contains(module, StringComparison.OrdinalIgnoreCase)
                || module.Contains(sourceModule, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    public static IReadOnlyList<string> ModulesFor(string? path)
    {
        var normalized = Normalize(path);
        (string Prefix, string Module)[] routes =
        [
            ("/panel/admin/cms", "SufiCMS"),
            ("/panel/cms", "SufiCMS"),
            ("/panel/admin/works", "HelpDesk"),
            ("/panel/works", "HelpDesk"),
            ("/panel/portal/works", "HelpDesk"),
            ("/panel/admin/finance", "SufiFinance"),
            ("/panel/finance", "SufiFinance"),
            ("/finance", "SufiFinance"),
            ("/panel/admin/forms", "SufiForms"),
            ("/panel/forms", "SufiForms"),
            ("/panel/admin/crm", "SufiCRM"),
            ("/panel/crm", "SufiCRM"),
            ("/panel/portal/crm", "SufiCRM"),
            ("/panel/portal/calendar", "Calendar"),
            ("/panel/admin/calendar", "Calendar"),
            ("/panel/admin/communications", "SufiCom"),
            ("/panel/communications", "SufiCom"),
            ("/panel/portal/communications", "SufiCom"),
            ("/panel/admin/files", "File"),
            ("/panel/file-manager", "File"),
            ("/panel/admin/identity", "Identity"),
            ("/panel/identity", "Identity"),
            ("/panel/admin/saas", "SufiSaas"),
            ("/panel/admin/localization", "Localization"),
            ("/panel/admin/menus", "Menus"),
            ("/panel/admin/tags", "Tags"),
            ("/panel/admin/short-links", "ShortLinks"),
            ("/panel/admin/audit", "AuditLogging"),
            ("/panel/admin/background-jobs", "BackgroundJobs"),
            ("/panel/admin/ai", "SufiAI"),
            ("/panel/admin/branding", "Branding")
        ];

        var matches = new List<string>();
        foreach (var (prefix, module) in routes)
        {
            if (normalized.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                matches.Add(module);
            }
        }

        return matches;
    }

    public static IReadOnlyList<GlobalAiAgentChoice> Order(IEnumerable<GlobalAiAgentChoice> agents)
    {
        return agents
            .OrderByDescending(agent => agent.PageAware)
            .ThenBy(agent => agent.DisplayName, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(agent => agent.Key, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static IReadOnlyDictionary<string, string> PageContext(string? path)
    {
        var normalized = Normalize(path);
        return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["route"] = normalized,
            ["page"] = normalized
        };
    }

    public static string Normalize(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return "/";
        }

        var value = path.Trim();
        var cut = value.IndexOfAny(['?', '#']);
        if (cut >= 0)
        {
            value = value[..cut];
        }

        if (!value.StartsWith('/'))
        {
            value = "/" + value;
        }

        if (value.Length > 1)
        {
            value = value.TrimEnd('/');
        }

        return value;
    }

    private static bool Exact(string path, params string[] candidates)
    {
        foreach (var candidate in candidates)
        {
            if (string.Equals(path, candidate, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasGuidTail(string path, string prefix)
    {
        if (!path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return Guid.TryParse(path[prefix.Length..], out _);
    }

    private static string TwoLetter(string? cultureName)
    {
        if (string.IsNullOrWhiteSpace(cultureName))
        {
            return "en";
        }

        var token = cultureName.Trim();
        var split = token.IndexOfAny(['-', '_']);
        if (split > 0)
        {
            token = token[..split];
        }

        return token.Length >= 2 ? token[..2].ToLowerInvariant() : token.ToLowerInvariant();
    }
}

public enum GlobalAiDock
{
    Left,
    Right
}
