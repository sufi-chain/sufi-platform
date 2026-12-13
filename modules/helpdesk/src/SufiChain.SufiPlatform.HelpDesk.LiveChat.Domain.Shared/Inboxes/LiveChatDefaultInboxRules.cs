namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Inboxes;

public sealed record LiveChatDefaultInboxCandidate(
    Guid Id,
    string Name,
    Guid ProjectId,
    string ProjectName,
    bool IsActive,
    bool AllowAnonymous,
    bool HasEmbedToken,
    bool AiEnabled,
    LiveChatInitialHandoffMode InitialHandoffMode);

public static class LiveChatDefaultInboxRules
{
    public static bool IsSelectable(LiveChatDefaultInboxCandidate candidate) =>
        candidate.IsActive && candidate.AllowAnonymous && candidate.HasEmbedToken;

    public static IReadOnlyList<LiveChatDefaultInboxCandidate> ForPicker(
        IEnumerable<LiveChatDefaultInboxCandidate> candidates) =>
        candidates.Where(IsSelectable).ToList();

    public static bool IsDefault(Guid inboxId, Guid? settingValue) =>
        settingValue.HasValue && settingValue.Value == inboxId;

    public static bool WarnsAnonymousVisitorsSeeTeamOnly(LiveChatDefaultInboxCandidate candidate) =>
        !candidate.AiEnabled || candidate.InitialHandoffMode != LiveChatInitialHandoffMode.StartWithAi;

    public static string? Reject(bool found, bool isActive, bool allowAnonymous, bool hasEmbedToken)
    {
        if (!found || !isActive || !allowAnonymous || !hasEmbedToken)
        {
            return LiveChatErrorCodes.DefaultInboxNotSelectable;
        }

        return null;
    }
}
