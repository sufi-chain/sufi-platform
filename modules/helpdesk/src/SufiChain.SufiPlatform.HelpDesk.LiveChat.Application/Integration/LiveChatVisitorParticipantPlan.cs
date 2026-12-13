namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Integration;

/// <summary>
/// Visitor rows to store when a public chat starts.
/// A chat participant row cannot have both a user id and an anonymous visitor id.
/// A signed-in start therefore stores the user row and a separate browser-token row.
/// After sign-out the hub and the visitor send path can still match the token.
/// </summary>
public static class LiveChatVisitorParticipantPlan
{
    public readonly record struct ParticipantIdentity(Guid? UserId, string? AnonymousVisitorId);

    public static IReadOnlyList<ParticipantIdentity> Create(
        bool isAuthenticated,
        Guid? userId,
        string anonymousVisitorId)
    {
        if (string.IsNullOrWhiteSpace(anonymousVisitorId))
        {
            throw new ArgumentException("A visitor token is required.", nameof(anonymousVisitorId));
        }

        var token = anonymousVisitorId.Trim();
        if (isAuthenticated && userId is Guid id && id != Guid.Empty)
        {
            return
            [
                new ParticipantIdentity(id, null),
                new ParticipantIdentity(null, token)
            ];
        }

        return [new ParticipantIdentity(null, token)];
    }
}
