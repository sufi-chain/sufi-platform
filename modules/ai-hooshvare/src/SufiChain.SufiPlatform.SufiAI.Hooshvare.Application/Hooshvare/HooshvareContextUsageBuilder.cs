using SufiChain.SufiPlatform.SufiAI;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

public static class HooshvareContextUsageBuilder
{
    public static async Task<HooshvareContextUsageDto> BuildAsync(
        HooshvareContextSession session,
        IRepository<HooshvareContextTurn, Guid> turnRepository,
        IRepository<HooshvareContextSegment, Guid> segmentRepository,
        HooshvareContextOptions options)
    {
        var turns = await turnRepository.GetListAsync(turn => turn.SessionId == session.Id);
        var lastTurn = turns.OrderByDescending(turn => turn.CreationTime)
            .ThenByDescending(turn => turn.Id)
            .FirstOrDefault();
        var segments = lastTurn == null
            ? new List<HooshvareContextSegment>()
            : await segmentRepository.GetListAsync(segment =>
                segment.SessionId == session.Id && segment.TurnId == lastTurn.Id);
        var groupedSegments = segments
            .GroupBy(segment => segment.SegmentKey)
            .Select(group => new HooshvareContextSegmentUsageDto
            {
                Key = group.Key,
                DisplayName = group.OrderBy(segment => segment.SortOrder).First().DisplayName,
                EstimatedTokens = group.Sum(segment => segment.EstimatedTokens),
                SortOrder = GetSegmentOrder(group.Key)
            })
            .ToList();

        if (!string.IsNullOrWhiteSpace(session.CurrentSummary) && groupedSegments.All(segment => segment.Key != HooshvareContextSegmentKeys.Summary))
        {
            groupedSegments.Add(new HooshvareContextSegmentUsageDto
            {
                Key = HooshvareContextSegmentKeys.Summary,
                DisplayName = "Summary",
                EstimatedTokens = Math.Max(1, session.CurrentSummary.Length / 4),
                SortOrder = GetSegmentOrder(HooshvareContextSegmentKeys.Summary)
            });
        }

        var usedTokens = groupedSegments.Sum(segment => segment.EstimatedTokens);
        var maxTokens = session.MaxContextTokens <= 0 ? 200000 : session.MaxContextTokens;
        var percent = Math.Round(usedTokens * 100m / maxTokens, 2);

        foreach (var segment in groupedSegments)
        {
            segment.Percent = Math.Round(segment.EstimatedTokens * 100m / maxTokens, 2);
        }

        return new HooshvareContextUsageDto
        {
            SessionId = session.Id,
            UsedTokens = usedTokens,
            MaxContextTokens = maxTokens,
            UsedPercent = percent,
            WarningState = ContextBudget.State(percent, options.WarningPercent, options.SummarizePercent, options.HardStopPercent),
            SummaryVersion = session.SummaryVersion,
            SummarizationRecommended = percent >= options.SummarizePercent,
            SummarizationRequired = percent >= options.HardStopPercent,
            Segments = groupedSegments.OrderBy(segment => segment.SortOrder).ToList()
        };
    }

    private static int GetSegmentOrder(string key)
    {
        return key switch
        {
            HooshvareContextSegmentKeys.SystemPrompt => 10,
            HooshvareContextSegmentKeys.Summary => 20,
            HooshvareContextSegmentKeys.Conversation => 30,
            HooshvareContextSegmentKeys.RagKnowledge => 40,
            HooshvareContextSegmentKeys.McpTools => 50,
            HooshvareContextSegmentKeys.DynamicTools => 60,
            HooshvareContextSegmentKeys.Metadata => 70,
            _ => 100
        };
    }
}
