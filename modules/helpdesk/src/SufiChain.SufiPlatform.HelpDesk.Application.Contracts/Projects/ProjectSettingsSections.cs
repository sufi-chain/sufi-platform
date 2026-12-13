using System.Text;

namespace SufiChain.SufiPlatform.HelpDesk.Projects;

/// <summary>
/// Stable ids, icons, and orders for the HelpDesk project settings sections.
/// Ids are never localized. Orders are unique across the page.
/// </summary>
public static class ProjectSettingsSections
{
    public const string General = "general";
    public const string PublicAccess = "public-access";
    public const string Access = "access";
    public const string Languages = "languages";
    public const string AiWorkspaces = "ai-workspaces";
    public const string Menu = "menu";
    public const string LiveChatInboxes = "livechat-inboxes";
    public const string Ticketing = "ticketing";

    public const string SettingsQueryParameter = "section";

    public const string BlockQueryParameter = "block";

    private static readonly Dictionary<string, string> Aliases = new(StringComparer.OrdinalIgnoreCase)
    {
        [General] = General,
        [PublicAccess] = PublicAccess,
        [Access] = Access,
        ["project-access"] = Access,
        ["routes"] = PublicAccess,
        [Languages] = Languages,
        ["ai"] = AiWorkspaces,
        [AiWorkspaces] = AiWorkspaces,
        ["navigation"] = Menu,
        ["categories"] = Menu,
        [Menu] = Menu,
        [LiveChatInboxes] = LiveChatInboxes,
        [Ticketing] = Ticketing,
        ["ticketing-routing"] = Ticketing,
        ["ticketing-priority"] = Ticketing,
        ["ticketing-work-queues"] = Ticketing,
        ["ticketing-sla"] = Ticketing,
        ["ticketing-notifications"] = Ticketing,
        ["ticketing-operations"] = Ticketing,
        ["ticketing-intake"] = Ticketing
    };

    public static IReadOnlyList<ProjectSettingsSectionDefinition> All { get; } =
    [
        new(General, "HelpDesk:Section.General", "settings", 10, BuiltIn: true),
        new(PublicAccess, "HelpDesk:PublicAccess", "globe", 20, BuiltIn: true, RailLabelKey: "HelpDesk:Section.PublicAccess"),
        new(Access, "HelpDesk:ProjectAccess", "users", 25, BuiltIn: true, RailLabelKey: "HelpDesk:Section.Access"),
        new(Languages, "KnowledgeBase:Languages", "file-text", 30, BuiltIn: true, RailLabelKey: "HelpDesk:Section.Languages"),
        new(AiWorkspaces, "KnowledgeBase:AIWorkspaces", "workspace", 40, BuiltIn: true, RailLabelKey: "HelpDesk:Section.AiWorkspaces"),
        new(Menu, "KnowledgeBase:Menu", "layout-sidebar-left", 50, BuiltIn: false, RailLabelKey: "HelpDesk:Section.Menu"),
        new(LiveChatInboxes, "HelpDesk:Tab.LiveChatInboxes", "chat", 60, BuiltIn: false, RailLabelKey: "HelpDesk:Section.LiveChatInboxes"),
        new(Ticketing, "HelpDesk:Section.Ticketing", "life-buoy", 70, BuiltIn: false)
    ];

    public static bool IsBuiltIn(string? id) =>
        All.Any(section => section.BuiltIn && string.Equals(section.Id, id, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Maps a legacy tab id onto the section id. Unknown ids return null so the layout can fall back.
    /// </summary>
    public static string? CanonicalId(string? requested)
    {
        if (string.IsNullOrWhiteSpace(requested))
        {
            return null;
        }

        return Aliases.TryGetValue(requested.Trim(), out var id) ? id : null;
    }

    /// <summary>
    /// Stable id of a block inside the ticketing section. Other tabs have no block.
    /// </summary>
    public static string? BlockId(string? tab)
    {
        if (string.IsNullOrWhiteSpace(tab))
        {
            return null;
        }

        return tab.Trim().ToLowerInvariant() switch
        {
            "ticketing-routing" => "ticketing-routing",
            "ticketing-priority" => "ticketing-priority",
            "ticketing-work-queues" => "ticketing-work-queues",
            "ticketing-sla" => "ticketing-sla",
            "ticketing-notifications" => "ticketing-notifications",
            "ticketing-intake" => "ticketing-intake",
            _ => null
        };
    }

    public static void ApplyKnown(ProjectSettingsTabDefinition definition)
    {
        if (definition == null)
        {
            throw new ArgumentNullException(nameof(definition));
        }
        var canonical = CanonicalId(definition.Id);
        if (canonical != null)
        {
            definition.Id = canonical;
        }

        var known = All.FirstOrDefault(section => string.Equals(section.Id, definition.Id, StringComparison.Ordinal));
        if (known == null)
        {
            return;
        }

        definition.Icon = known.Icon;
        definition.Order = known.Order;
        if (string.IsNullOrWhiteSpace(definition.TitleLocalizationKey))
        {
            definition.TitleLocalizationKey = known.TitleKey;
        }

        if (string.IsNullOrWhiteSpace(definition.RailLabelLocalizationKey))
        {
            definition.RailLabelLocalizationKey = known.EffectiveRailLabelKey;
        }
    }

    /// <summary>
    /// Shifts contributor orders so they stay unique and do not reuse a built-in order.
    /// </summary>
    public static bool EnsureUniqueOrders(IList<ProjectSettingsTabDefinition> sections)
    {
        if (sections == null)
        {
            throw new ArgumentNullException(nameof(sections));
        }
        var used = new HashSet<int>(All.Where(section => section.BuiltIn).Select(section => section.Order));
        var changed = false;
        foreach (var section in sections.OrderBy(section => section.Order).ThenBy(section => section.Id, StringComparer.Ordinal))
        {
            var order = section.Order;
            while (!used.Add(order))
            {
                order++;
                changed = true;
            }

            section.Order = order;
        }

        return changed;
    }

    /// <summary>
    /// Returns a same-project settings URL when the address still uses a legacy path or tab id.
    /// A path that does not contain <paramref name="projectId"/> is left alone.
    /// </summary>
    public static bool TryCreateLegacyRedirect(string? uri, Guid projectId, out string target)
    {
        target = string.Empty;
        if (projectId == Guid.Empty || string.IsNullOrWhiteSpace(uri))
        {
            return false;
        }

        if (!Uri.TryCreate(uri, UriKind.Absolute, out var absolute))
        {
            return false;
        }

        var path = absolute.AbsolutePath.TrimEnd('/');
        if (!ContainsProjectSegment(path, projectId))
        {
            return false;
        }

        var settingsPath = SettingsPath(projectId);
        var query = QueryMap.Parse(absolute.Query);
        var changed = false;
        string? forcedSection = null;
        if (IsKbSettingsPath(path))
        {
            forcedSection = PublicAccess;
            changed = true;
        }
        else if (IsCategoriesAdminPath(path))
        {
            forcedSection = Menu;
            changed = true;
        }
        else if (!path.Equals(settingsPath, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var hasExplicitSection = query.TryGetValue(SettingsQueryParameter, out var explicitSection)
            && !string.IsNullOrWhiteSpace(explicitSection);
        string? tab = null;
        if (query.TryGetValue("tab", out var tabValue))
        {
            changed = true;
            query.Remove("tab");
            tab = tabValue;
        }

        if (!hasExplicitSection)
        {
            var fromTab = CanonicalId(tab);
            if (fromTab != null)
            {
                query.Set(SettingsQueryParameter, fromTab);
            }
            else if (forcedSection != null)
            {
                query.Set(SettingsQueryParameter, forcedSection);
            }
        }

        if (query.TryGetValue(SettingsQueryParameter, out var sectionForBlock) && BlockId(sectionForBlock) is { } sectionBlock)
        {
            query.Set(BlockQueryParameter, sectionBlock);
            changed = true;
        }

        var tabSection = CanonicalId(tab);
        var tabBlock = BlockId(tab);
        if (tabBlock != null
            && tabSection != null
            && query.TryGetValue(SettingsQueryParameter, out var landed)
            && string.Equals(CanonicalId(landed) ?? landed, tabSection, StringComparison.OrdinalIgnoreCase))
        {
            query.Set(BlockQueryParameter, tabBlock);
            changed = true;
        }

        if (query.TryGetValue(SettingsQueryParameter, out var section) && !string.IsNullOrWhiteSpace(section))
        {
            var canonical = CanonicalId(section);
            if (canonical != null && !string.Equals(canonical, section, StringComparison.Ordinal))
            {
                query.Set(SettingsQueryParameter, canonical);
                changed = true;
            }
        }

        if (!changed)
        {
            return false;
        }

        target = settingsPath + query;
        var currentUrl = path + absolute.Query;
        return !string.Equals(currentUrl, target, StringComparison.OrdinalIgnoreCase);
    }

    public static string SettingsPath(Guid projectId) =>
        $"/panel/admin/helpdesk/projects/{projectId:D}/settings";

    private static bool ContainsProjectSegment(string path, Guid projectId)
    {
        var id = projectId.ToString("D");
        foreach (var segment in path.Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            if (string.Equals(segment, id, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsKbSettingsPath(string path) =>
        path.EndsWith("/kb-settings", StringComparison.OrdinalIgnoreCase)
        && path.Contains("/helpdesk/projects/", StringComparison.OrdinalIgnoreCase);

    private static bool IsCategoriesAdminPath(string path) =>
        path.EndsWith("/categories", StringComparison.OrdinalIgnoreCase)
        && path.Contains("/helpdesk/kb/projects/", StringComparison.OrdinalIgnoreCase);

    private sealed class QueryMap
    {
        private readonly List<(string Key, string Value)> _items = new();

        public static QueryMap Parse(string query)
        {
            var map = new QueryMap();
            if (string.IsNullOrEmpty(query))
            {
                return map;
            }

            var text = query[0] == '?' ? query[1..] : query;
            if (text.Length == 0)
            {
                return map;
            }

            foreach (var pair in text.Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                var parts = pair.Split('=', 2);
                var key = Uri.UnescapeDataString(parts[0].Replace("+", " ", StringComparison.Ordinal));
                var value = parts.Length == 2
                    ? Uri.UnescapeDataString(parts[1].Replace("+", " ", StringComparison.Ordinal))
                    : string.Empty;
                map._items.Add((key, value));
            }

            return map;
        }

        public bool TryGetValue(string key, out string value)
        {
            for (var index = _items.Count - 1; index >= 0; index--)
            {
                if (string.Equals(_items[index].Key, key, StringComparison.OrdinalIgnoreCase))
                {
                    value = _items[index].Value;
                    return true;
                }
            }

            value = string.Empty;
            return false;
        }

        public void Remove(string key) =>
            _items.RemoveAll(item => string.Equals(item.Key, key, StringComparison.OrdinalIgnoreCase));

        public void Set(string key, string value)
        {
            for (var index = 0; index < _items.Count; index++)
            {
                if (string.Equals(_items[index].Key, key, StringComparison.OrdinalIgnoreCase))
                {
                    _items[index] = (key, value);
                    return;
                }
            }

            _items.Add((key, value));
        }

        public override string ToString()
        {
            if (_items.Count == 0)
            {
                return string.Empty;
            }

            var builder = new StringBuilder("?");
            for (var index = 0; index < _items.Count; index++)
            {
                if (index > 0)
                {
                    builder.Append('&');
                }

                builder.Append(Uri.EscapeDataString(_items[index].Key));
                builder.Append('=');
                builder.Append(Uri.EscapeDataString(_items[index].Value));
            }

            return builder.ToString();
        }
    }
}

public sealed record ProjectSettingsSectionDefinition(
    string Id,
    string TitleKey,
    string Icon,
    int Order,
    bool BuiltIn,
    string? RailLabelKey = null)
{
    /// <summary>Short rail label. The heading key is used when the rail has no shorter label.</summary>
    public string EffectiveRailLabelKey => string.IsNullOrWhiteSpace(RailLabelKey) ? TitleKey : RailLabelKey;
}
