using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.HelpDesk.Features;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Permissions;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Ai;

[Authorize(TicketingPermissions.UseAiSuggestions)]
public class TicketBoardAiAppService : SufiApplicationService, ITicketBoardAiAppService
{
    private readonly ITicketBoardAiSnapshotSource _snapshots;

    public TicketBoardAiAppService(ITicketBoardAiSnapshotSource snapshots)
    {
        _snapshots = snapshots;
    }

    public virtual Task<TicketBoardAiSummaryDto> SummarizeAsync(TicketBoardAiToolInput input, CancellationToken cancellationToken = default)
        => ReadAsync(input, (snapshot, now) => TicketBoardAiAnalysis.Summarize(snapshot, now, input.StuckAfterDays), cancellationToken);

    public virtual Task<TicketBoardAiAttentionDto> FindStuckOrOverdueAsync(TicketBoardAiToolInput input, CancellationToken cancellationToken = default)
        => ReadAsync(input, (snapshot, now) => TicketBoardAiAnalysis.FindStuckOrOverdue(snapshot, now, input.StuckAfterDays), cancellationToken);

    public virtual Task<TicketBoardAiRebalanceDto> SuggestRebalanceAsync(TicketBoardAiToolInput input, CancellationToken cancellationToken = default)
        => ReadAsync(input, (snapshot, _) => TicketBoardAiAnalysis.SuggestRebalance(snapshot), cancellationToken);

    protected virtual async Task<T> ReadAsync<T>(
        TicketBoardAiToolInput input,
        Func<TicketBoardAiSnapshot, DateTime, T> project,
        CancellationToken cancellationToken)
        where T : class
    {
        input ??= new TicketBoardAiToolInput();
        if (input.ProjectId == null || input.ProjectId == Guid.Empty)
        {
            return Unavailable<T>(TicketingErrorCodes.BoardAiProjectRequired);
        }

        if (!await FeatureChecker.IsEnabledAsync(HelpDeskFeatures.Names.TicketingAiSuggestions))
        {
            return Unavailable<T>(TicketingErrorCodes.AiFeatureDisabled);
        }

        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, input.ProjectId, cancellationToken: cancellationToken);
        var snapshot = await _snapshots.GetAsync(input, cancellationToken);
        return project(snapshot, Clock.Now);
    }

    private static T Unavailable<T>(string reason) where T : class
    {
        var result = Activator.CreateInstance<T>();
        if (result is TicketBoardAiSummaryDto summary)
        {
            summary.UnavailableReasonCode = reason;
        }
        else if (result is TicketBoardAiAttentionDto attention)
        {
            attention.UnavailableReasonCode = reason;
        }
        else if (result is TicketBoardAiRebalanceDto rebalance)
        {
            rebalance.UnavailableReasonCode = reason;
        }

        return result!;
    }
}
