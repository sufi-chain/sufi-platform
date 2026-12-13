namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Presence;

/// <summary>
/// One availability source for the visitor badge and the offline note.
/// A genuine AI turn or an online operator is Online and hides the note.
/// A waiting session with nobody online shows the note and not a green Online badge.
/// </summary>
public readonly record struct LiveChatVisitorAvailability(bool OnlineBadge, bool OfflineNote)
{
    public static LiveChatVisitorAvailability Decide(
        bool genuineAiTurn,
        bool teamIsOnline,
        bool teamIsOffline,
        bool hasResolvedAgent)
    {
        var online = genuineAiTurn || teamIsOnline;
        var note = !genuineAiTurn && hasResolvedAgent && teamIsOffline && !online;
        return new LiveChatVisitorAvailability(online, note);
    }
}
