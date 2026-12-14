namespace SufiChain.SufiPlatform.SufiCom.Chat.Sessions;

/// <summary>
/// Assistant sessions keep their hooshvare and the entity they belong to in extra properties.
/// The grid and the inbox format a title from those values instead of the raw hooshvare key.
/// </summary>
public static class AssistantSessionProperties
{
    public const string HooshvareKey = "assistant.hooshvareKey";
    public const string HooshvareNameKey = "assistant.hooshvareNameKey";
    public const string HooshvareName = "assistant.hooshvareName";
    public const string EntityType = "assistant.entityType";
    public const string EntityId = "assistant.entityId";
    public const string EntityTitle = "assistant.entityTitle";

    public static string DisplayNameKey(string hooshvareKey) => $"Hooshvare:{hooshvareKey}:DisplayName";

    public const int ModuleFilterWindow = 2000;

    public static readonly IReadOnlyList<(string Prefix, string LabelKey)> Modules = new (string, string)[]
    {
        ("SufiCMS", "Module:SufiCMS"),
        ("SufiHelpDesk", "Module:HelpDesk"),
        ("SufiForms", "Module:Forms"),
        ("SufiCRM", "Module:CRM")
    };

    public static bool MatchesModule(IDictionary<string, object>? extra, string? storedTitle, string? module)
    {
        if (string.IsNullOrWhiteSpace(module))
        {
            return true;
        }

        var key = Read(extra, HooshvareKey);
        if (string.IsNullOrWhiteSpace(key) && LooksLikeHooshvareKey(storedTitle))
        {
            key = storedTitle!.Trim();
        }

        return !string.IsNullOrWhiteSpace(key)
            && key.StartsWith(module.Trim() + ":", StringComparison.OrdinalIgnoreCase);
    }

    public static string Format(IDictionary<string, object>? extra, string? storedTitle, Func<string, string?> localize)
    {
        var hooshvareKey = Read(extra, HooshvareKey);
        var nameKey = Read(extra, HooshvareNameKey);
        if (string.IsNullOrWhiteSpace(hooshvareKey) && LooksLikeHooshvareKey(storedTitle))
        {
            hooshvareKey = storedTitle;
        }

        if (string.IsNullOrWhiteSpace(nameKey) && !string.IsNullOrWhiteSpace(hooshvareKey))
        {
            nameKey = DisplayNameKey(hooshvareKey);
        }

        var name = Localize(localize, nameKey) ?? Read(extra, HooshvareName);
        if (string.IsNullOrWhiteSpace(name) && !LooksLikeHooshvareKey(storedTitle))
        {
            name = storedTitle?.Trim();
        }

        var entityTitle = Read(extra, EntityTitle);
        if (string.IsNullOrWhiteSpace(name))
        {
            return string.IsNullOrWhiteSpace(entityTitle) ? storedTitle?.Trim() ?? string.Empty : entityTitle;
        }

        return string.IsNullOrWhiteSpace(entityTitle) ? name : $"{name} · {entityTitle}";
    }

    private static string? Localize(Func<string, string?> localize, string? key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return null;
        }

        var value = localize(key);
        if (string.IsNullOrWhiteSpace(value) || string.Equals(value, key, StringComparison.Ordinal))
        {
            return null;
        }

        return value.Trim();
    }

    private static bool LooksLikeHooshvareKey(string? value) =>
        !string.IsNullOrWhiteSpace(value) && value.Contains(':') && !value.Contains(' ');

    private static string? Read(IDictionary<string, object>? extra, string key)
    {
        if (extra == null || !extra.TryGetValue(key, out var value) || value == null)
        {
            return null;
        }

        var text = Convert.ToString(value);
        return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
    }
}
