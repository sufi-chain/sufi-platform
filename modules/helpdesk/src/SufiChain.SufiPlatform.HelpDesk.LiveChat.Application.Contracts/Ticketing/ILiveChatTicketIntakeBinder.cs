using System.Threading;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Ticketing;

/// <summary>
/// Ticketing implements this. LiveChat calls it before a visitor session starts
/// so an anonymous caller must own a completed intake draft.
/// </summary>
public interface ILiveChatTicketIntakeBinder
{
    Task<bool> IsRequiredAsync(Guid projectId, CancellationToken cancellationToken = default);

    Task EnsureReadyAsync(
        Guid projectId,
        Guid draftId,
        Guid? userId,
        string? anonymousVisitorId,
        CancellationToken cancellationToken = default);

    Task BindToChatSessionAsync(
        Guid draftId,
        Guid chatSessionId,
        Guid? userId,
        string? anonymousVisitorId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Form record already stored on an owned, completed draft when that draft used
    /// <paramref name="formDefinitionId"/>. Null when this draft did not submit that form.
    /// </summary>
    Task<Guid?> FindSubmittedFormRecordAsync(
        Guid draftId,
        Guid formDefinitionId,
        Guid? userId,
        string? anonymousVisitorId,
        CancellationToken cancellationToken = default);
}
