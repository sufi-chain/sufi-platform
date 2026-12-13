using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Hooshvare;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Permissions;
using SufiChain.SufiPlatform.SufiAI;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Ai;

/// <summary>
/// Board-level hooshvare tools. Every tool reads the open cards and returns a draft.
/// None of them assign, transition, or write a ticket.
/// </summary>
[Authorize(TicketingPermissions.UseAiSuggestions)]
public class TicketBoardAiMcpAppService : SufiApplicationService
{
    private readonly ITicketBoardAiAppService _board;

    public TicketBoardAiMcpAppService(ITicketBoardAiAppService board)
    {
        _board = board;
    }

    [SufiAiMcpTool(
        HelpDeskBoardHooshvareKeys.Tools.Summarize,
        "Summarizes open cards on one project board: counts, status, overdue, and stuck. Does not change tickets.",
        Category = "HelpDesk Ticketing",
        RequiresPermission = true,
        PermissionName = TicketingPermissions.UseAiSuggestions,
        ReadOnly = true,
        Effect = AgentActionEffect.Read)]
    public virtual Task<TicketBoardAiSummaryDto> SummarizeAsync(TicketBoardAiToolInput input, CancellationToken cancellationToken = default)
        => _board.SummarizeAsync(input, cancellationToken);

    [SufiAiMcpTool(
        HelpDeskBoardHooshvareKeys.Tools.FindStuck,
        "Lists stuck and overdue open cards. Does not move or close them.",
        Category = "HelpDesk Ticketing",
        RequiresPermission = true,
        PermissionName = TicketingPermissions.UseAiSuggestions,
        ReadOnly = true,
        Effect = AgentActionEffect.Read)]
    public virtual Task<TicketBoardAiAttentionDto> FindStuckOrOverdueAsync(TicketBoardAiToolInput input, CancellationToken cancellationToken = default)
        => _board.FindStuckOrOverdueAsync(input, cancellationToken);

    [SufiAiMcpTool(
        HelpDeskBoardHooshvareKeys.Tools.SuggestRebalance,
        "Suggests one card to move from a busy assignee to a lighter one. Does not assign the ticket.",
        Category = "HelpDesk Ticketing",
        RequiresPermission = true,
        PermissionName = TicketingPermissions.UseAiSuggestions,
        ReadOnly = true,
        Effect = AgentActionEffect.Read)]
    public virtual Task<TicketBoardAiRebalanceDto> SuggestRebalanceAsync(TicketBoardAiToolInput input, CancellationToken cancellationToken = default)
        => _board.SuggestRebalanceAsync(input, cancellationToken);
}
