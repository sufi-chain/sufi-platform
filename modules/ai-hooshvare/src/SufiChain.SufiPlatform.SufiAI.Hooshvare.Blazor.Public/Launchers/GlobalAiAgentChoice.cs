using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Launchers;

public sealed class GlobalAiAgentChoice
{
    public Guid Id { get; init; }

    public string Key { get; init; } = string.Empty;

    public string DisplayName { get; init; } = string.Empty;

    public string WorkspaceName { get; init; } = string.Empty;

    public Guid WorkspaceId { get; init; }

    public bool PageAware { get; init; }

    public string SourceModule { get; init; } = string.Empty;

    public HooshvareKind Kind { get; init; }

    public bool PersistChatSession { get; init; }

    public bool AllowUserModelSelection { get; init; }

    public bool AllowComposerEmoji { get; init; } = true;

    public bool AllowComposerAudio { get; init; }

    public bool AllowComposerAttachment { get; init; }

    public static GlobalAiAgentChoice ForDesk(string key, string displayName)
    {
        return new GlobalAiAgentChoice
        {
            Id = Guid.Empty,
            Key = key,
            DisplayName = displayName
        };
    }

    public static GlobalAiAgentChoice FromCatalog(HooshvareCatalogItemDto item)
    {
        var displayName = string.IsNullOrWhiteSpace(item.DisplayName)
            ? item.Key ?? item.Id.ToString()
            : item.DisplayName;
        return new GlobalAiAgentChoice
        {
            Id = item.Id,
            Key = item.Key ?? string.Empty,
            DisplayName = displayName,
            WorkspaceName = item.WorkspaceName ?? string.Empty,
            WorkspaceId = item.WorkspaceId,
            PageAware = GlobalAiLauncherPolicy.IsPageAware(item.RequiredContextKeys),
            SourceModule = item.SourceModule ?? string.Empty,
            Kind = item.Kind,
            PersistChatSession = item.PersistChatSession,
            AllowUserModelSelection = item.AllowUserModelSelection,
            AllowComposerEmoji = item.AllowComposerEmoji,
            AllowComposerAudio = item.AllowComposerAudio,
            AllowComposerAttachment = item.AllowComposerAttachment
        };
    }
}
