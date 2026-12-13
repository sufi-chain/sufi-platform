using SufiChain.SufiPlatform.HelpDesk.Ai;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Ai;

/// <summary>
/// Resolves the effective AI hooshvare/workspace for a LiveChat inbox.
/// Order: inbox hooshvare override → project <see cref="HelpDeskAiWorkspacePurpose.LiveChat"/>
/// → project default → tenant default.
/// </summary>
public interface ILiveChatInboxAiBindingResolver
{
    Task<HelpDeskAiBindingResultDto> ResolveAsync(
        Guid projectId,
        Guid? defaultAiHooshvareId,
        CancellationToken cancellationToken = default);
}
