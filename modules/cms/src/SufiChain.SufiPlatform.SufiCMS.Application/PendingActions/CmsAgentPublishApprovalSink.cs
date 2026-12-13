using Microsoft.Extensions.Localization;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;
using SufiChain.SufiPlatform.SufiCMS.Hooshvare;
using SufiChain.SufiPlatform.SufiCMS.Localization;
using static SufiChain.SufiPlatform.SufiCMS.PendingActions.CmsPendingActionPayloads;

namespace SufiChain.SufiPlatform.SufiCMS.PendingActions;

/// <summary>
/// Records a publish request when the agent gate pauses <c>cms.publish_page</c>.
/// The page id and conversation come from the open editor turn when that scope is set.
/// </summary>
public class CmsAgentPublishApprovalSink : IAgentPublishApprovalSink
{
    private readonly CmsPendingActionManager _pendingActions;
    private readonly IStringLocalizer<SufiCMSResource> _localizer;

    public CmsAgentPublishApprovalSink(
        CmsPendingActionManager pendingActions,
        IStringLocalizer<SufiCMSResource> localizer)
    {
        _pendingActions = pendingActions;
        _localizer = localizer;
    }

    public virtual async Task<Guid?> RecordAsync(AgentPublishApprovalRequest request, CancellationToken cancellationToken = default)
    {
        var turn = CmsHooshvareTurnScope.Current;
        var pageId = turn?.PageId is Guid fromTurn && fromTurn != Guid.Empty ? fromTurn : request.PageId;
        if (pageId == Guid.Empty)
        {
            return null;
        }

        var culture = string.IsNullOrWhiteSpace(turn?.Culture) ? request.Culture : turn!.Culture;
        var sessionId = turn is { ConversationId: var conversation } && conversation != Guid.Empty
            ? conversation
            : request.SessionId;
        var summary = _localizer["PendingAction:Kind:PublishPage"].Value;
        var action = await _pendingActions.ProposeAsync(
            CmsPendingActionKind.PublishPage,
            string.IsNullOrWhiteSpace(summary) ? "Publish page" : summary,
            new PublishPage { PageId = pageId, Culture = culture },
            sessionId,
            pageId,
            culture);
        return action.Id;
    }
}
