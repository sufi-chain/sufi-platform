using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.SufiCom.Chat.Mapping;
using SufiChain.SufiPlatform.SufiCom.Chat.Permissions;
using SufiChain.SufiPlatform.SufiCom.Chat.Usage;
using SufiChain.SufiPlatform.Application.Dtos;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiCom.Chat.AiUsage;

[Authorize(ChatPermissions.AiUsage.View)]
public class ChatAiUsageAppService : ChatAppService, IChatAiUsageAppService
{
    protected IChatAiUsageReservationRepository ReservationRepository { get; }
    protected IChatUsagePolicyResolver PolicyResolver { get; }
    protected ChatApplicationMapper Mapper { get; }

    public ChatAiUsageAppService(
        IChatAiUsageReservationRepository reservationRepository,
        IChatUsagePolicyResolver policyResolver,
        ChatApplicationMapper mapper)
    {
        ReservationRepository = reservationRepository;
        PolicyResolver = policyResolver;
        Mapper = mapper;
    }

    public virtual async Task<ChatAiUsageDashboardDto> GetDashboardAsync(GetChatAiUsageDashboardInput input)
    {
        var queryable = await ReservationRepository.GetQueryableAsync();
        var filtered = ApplyReservationFilters(queryable, input.SessionId, null, null, input.StartTime, input.EndTime);
        var policy = await PolicyResolver.ResolveAiAsync();

        return new ChatAiUsageDashboardDto
        {
            AiEnabled = policy.Enabled,
            UsageGuardEnabled = policy.UsageGuardEnabled,
            ReservedCount = await AsyncExecuter.CountAsync(filtered),
            RecordedCount = await AsyncExecuter.CountAsync(filtered.Where(item => item.RecordedAt.HasValue)),
            DeniedCount = await AsyncExecuter.CountAsync(filtered.Where(item => item.DenyReason != null && item.DenyReason != "")),
            TotalPromptTokens = await AsyncExecuter.SumAsync(filtered.Select(item => item.PromptTokens ?? 0)),
            TotalCompletionTokens = await AsyncExecuter.SumAsync(filtered.Select(item => item.CompletionTokens ?? 0)),
            TotalTokens = await AsyncExecuter.SumAsync(filtered.Select(item => item.TotalTokens ?? 0))
        };
    }

    public virtual async Task<PagedResultDto<ChatAiUsageReservationDto>> GetReservationsAsync(
        GetChatAiUsageReservationsInput input)
    {
        var queryable = await ReservationRepository.GetQueryableAsync();
        var filtered = ApplyReservationFilters(
                queryable,
                input.SessionId,
                input.UserId,
                input.OperationKind,
                input.StartTime,
                input.EndTime)
            .OrderByDescending(item => item.ReservedAt);
        var totalCount = await AsyncExecuter.CountAsync(filtered);
        var items = await AsyncExecuter.ToListAsync(
            filtered.Skip(input.SkipCount).Take(input.MaxResultCount));

        return new PagedResultDto<ChatAiUsageReservationDto>(
            totalCount,
            items.Select(Mapper.ToDto).ToList());
    }

    public virtual async Task<PagedResultDto<ChatAiUsageRecordDto>> GetUsageRecordsAsync(
        GetChatAiUsageRecordsInput input)
    {
        var queryable = await ReservationRepository.GetQueryableAsync();
        var filtered = ApplyReservationFilters(
                queryable,
                input.SessionId,
                input.UserId,
                input.OperationKind,
                input.StartTime,
                input.EndTime)
            .Where(item => item.RecordedAt.HasValue)
            .OrderByDescending(item => item.RecordedAt);
        var totalCount = await AsyncExecuter.CountAsync(filtered);
        var items = await AsyncExecuter.ToListAsync(
            filtered.Skip(input.SkipCount).Take(input.MaxResultCount));

        return new PagedResultDto<ChatAiUsageRecordDto>(
            totalCount,
            items.Select(Mapper.ToRecordDto).ToList());
    }

    public virtual async Task<ChatAiUsagePolicyDto> GetEffectivePolicyAsync(Guid? sessionId = null)
    {
        var policy = await PolicyResolver.ResolveAiAsync();
        return new ChatAiUsagePolicyDto
        {
            Enabled = policy.Enabled,
            UsageGuardEnabled = policy.UsageGuardEnabled,
            RequireOperatorForAnonymousHandoff = policy.RequireOperatorForAnonymousHandoff,
            MaxRepliesPerSession = policy.MaxRepliesPerSession,
            MaxTokensPerSession = policy.MaxTokensPerSession,
            MaxTokensPerTenantPerDay = policy.MaxTokensPerTenantPerDay,
            MaxAnonymousAiSessionsPerHour = policy.MaxAnonymousAiSessionsPerHour,
            MaxSuggestionsPerOperatorPerDay = policy.MaxSuggestionsPerOperatorPerDay,
            MaxSummariesPerOperatorPerDay = policy.MaxSummariesPerOperatorPerDay,
            MaxHooshvareMessagesPerArticlePerDay = policy.MaxHooshvareMessagesPerArticlePerDay,
            MaxRagChunksPerRequest = policy.MaxRagChunksPerRequest
        };
    }

    protected virtual IQueryable<ChatAiUsageReservation> ApplyReservationFilters(
        IQueryable<ChatAiUsageReservation> queryable,
        Guid? sessionId,
        Guid? userId,
        ChatAiOperationKind? operationKind,
        DateTime? startTime,
        DateTime? endTime)
    {
        if (sessionId.HasValue)
        {
            queryable = queryable.Where(item => item.SessionId == sessionId.Value);
        }

        if (userId.HasValue)
        {
            queryable = queryable.Where(item => item.UserId == userId.Value);
        }

        if (operationKind.HasValue)
        {
            queryable = queryable.Where(item => item.OperationKind == operationKind.Value);
        }

        if (startTime.HasValue)
        {
            queryable = queryable.Where(item => item.ReservedAt >= startTime.Value);
        }

        if (endTime.HasValue)
        {
            queryable = queryable.Where(item => item.ReservedAt <= endTime.Value);
        }

        return queryable;
    }
}
