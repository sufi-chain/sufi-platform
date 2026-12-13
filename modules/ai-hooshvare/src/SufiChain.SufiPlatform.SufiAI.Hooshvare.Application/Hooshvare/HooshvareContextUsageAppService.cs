using Microsoft.Extensions.Options;

using Microsoft.Extensions.Logging;

using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

using SufiChain.SufiPlatform.SufiAI.Workspaces;

using SufiChain.SufiPlatform.Application.Services;

using System;

using System.Collections.Generic;

using System.Linq;

using System.Threading.Tasks;

using Volo.Abp;

using Volo.Abp.Domain.Repositories;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;



public class HooshvareContextUsageAppService : SufiApplicationService, IHooshvareContextUsageAppService

{

    private readonly IRepository<HooshvareContextSession, Guid> _sessionRepository;

    private readonly IRepository<HooshvareContextTurn, Guid> _turnRepository;

    private readonly IRepository<HooshvareContextSegment, Guid> _segmentRepository;

    private readonly IHooshvareDefinitionRepository _hooshvareRepository;

    private readonly IWorkspaceRepository _workspaceRepository;

    private readonly IWorkspaceRuntimeConfigurationResolver _runtimeConfigurationResolver;

    private readonly IHooshvareWorkspaceResolver _workspaces;

    private readonly HooshvareContextOptions _options;

    private readonly ILogger<HooshvareContextUsageAppService> _logger;



    public HooshvareContextUsageAppService(

        IRepository<HooshvareContextSession, Guid> sessionRepository,

        IRepository<HooshvareContextTurn, Guid> turnRepository,

        IRepository<HooshvareContextSegment, Guid> segmentRepository,

        IHooshvareDefinitionRepository hooshvareRepository,

        IWorkspaceRepository workspaceRepository,

        IWorkspaceRuntimeConfigurationResolver runtimeConfigurationResolver,

        IHooshvareWorkspaceResolver workspaces,

        IOptions<HooshvareContextOptions> options,

        ILogger<HooshvareContextUsageAppService> logger)

    {

        _sessionRepository = sessionRepository;

        _turnRepository = turnRepository;

        _segmentRepository = segmentRepository;

        _hooshvareRepository = hooshvareRepository;

        _workspaceRepository = workspaceRepository;

        _runtimeConfigurationResolver = runtimeConfigurationResolver;

        _workspaces = workspaces;

        _options = options.Value;

        _logger = logger;

        LocalizationResource = typeof(AIHooshvareResource);

    }



    public virtual async Task<HooshvareContextSessionDto> EnsureDeskSessionAsync(Guid sessionId)
    {
        var existing = await _sessionRepository.FindAsync(sessionId);
        if (existing != null)
        {
            return await MapSessionAsync(existing);
        }

        var workspace = await _workspaces.ResolveAsync(Guid.Empty);
        var chatRoute = await _runtimeConfigurationResolver.ResolveAsync(
            workspace.WorkspaceId,
            AICapabilityType.ChatCompletion);
        var session = new HooshvareContextSession(
            sessionId,
            CurrentTenant.Id,
            Guid.Empty,
            workspace.WorkspaceId,
            workspace.WorkspaceName,
            string.IsNullOrWhiteSpace(chatRoute.ModelId) ? null : chatRoute.ModelId,
            chatRoute.MaxContextTokens > 0 ? chatRoute.MaxContextTokens : 200000);
        await _sessionRepository.InsertAsync(session, autoSave: true);
        return await MapSessionAsync(session);
    }

    public virtual async Task RecordDeskTurnAsync(RecordDeskContextTurnInput input)
    {
        if (input.SessionId == Guid.Empty)
        {
            return;
        }

        await EnsureDeskSessionAsync(input.SessionId);
        var session = await _sessionRepository.GetAsync(input.SessionId);
        var estimated = input.InputTokens is > 0 ? input.InputTokens.Value : 0;
        var turn = new HooshvareContextTurn(
            GuidGenerator.Create(),
            CurrentTenant.Id,
            input.SessionId,
            Guid.Empty,
            session.WorkspaceId,
            session.WorkspaceName,
            input.Model,
            estimated,
            usedRag: false,
            input.UsedMcp,
            input.DurationMs,
            HooshvareContextTurnStatuses.FromFinishReason(input.FinishReason),
            HooshvareContextTurnStatuses.ErrorFor(input.FinishReason));
        turn.SetUsage(input.InputTokens, input.OutputTokens, input.TotalTokens);
        await _turnRepository.InsertAsync(turn, autoSave: true);
        if (estimated > 0)
        {
            await _segmentRepository.InsertAsync(
                new HooshvareContextSegment(
                    GuidGenerator.Create(),
                    CurrentTenant.Id,
                    input.SessionId,
                    turn.Id,
                    HooshvareContextSegmentKeys.Conversation,
                    "Conversation",
                    estimated,
                    30),
                autoSave: true);
        }
    }

   public virtual async Task<HooshvareContextSessionDto?> GetSessionUsageAsync(Guid sessionId)

   {

       // A HooshvareContextSession is created lazily on the first AI turn. Sessions that

       // never went through AI (pure operator chats) have no row, which is an expected

       // state rather than an error. Return null instead of throwing EntityNotFoundException.

       var session = await _sessionRepository.FindAsync(sessionId);

       return session is null ? null : await MapSessionAsync(session);

   }



    public virtual async Task<HooshvareContextSessionDto> SummarizeSessionAsync(Guid sessionId)

    {

        _logger.LogInformation("Hooshvare context summarize started. SessionId={SessionId}", sessionId);

        var session = await _sessionRepository.GetAsync(sessionId);

        var turns = await _turnRepository.GetListAsync(turn => turn.SessionId == sessionId);

        var usage = await BuildUsageAsync(session);

        var accounting = $"Context summary v{session.SummaryVersion + 1}: {usage.UsedTokens:N0} estimated tokens across {turns.Count} AI turns. Older conversation was compacted for future prompts.";

        var summary = await ContextBudget.SummarizeOrAccountingAsync(
            () => LazyServiceProvider.LazyGetRequiredService<IWorkingMemorySummarizer>().SummarizeAsync(
                session.WorkspaceName,
                session.CurrentSummary,
                string.Join("\n", turns.Select(turn => turn.Id.ToString()))),
            accounting,
            exception => _logger.LogWarning(exception, "Hooshvare context summary used the accounting fallback. SessionId={SessionId}", sessionId));

        session.SetSummary(summary);

        await _sessionRepository.UpdateAsync(session, autoSave: true);



        // Compact usage accounting: summary now represents prior conversation tokens.

        var conversationSegments = await _segmentRepository.GetListAsync(segment =>

            segment.SessionId == sessionId &&

            segment.SegmentKey == HooshvareContextSegmentKeys.Conversation);

        if (conversationSegments.Count > 0)

        {

            await _segmentRepository.DeleteManyAsync(conversationSegments, autoSave: true);

        }



        var result = await MapSessionAsync(session);

        _logger.LogInformation(

            "Hooshvare context summarize completed. SessionId={SessionId} TurnCount={TurnCount} UsedTokens={UsedTokens}",

            sessionId,

            turns.Count,

            result.Usage.UsedTokens);

        return result;

    }



    public virtual async Task<HooshvareContextSessionDto> StartNewSessionAsync(StartNewHooshvareContextSessionInput input)

    {

        var hooshvare = await _hooshvareRepository.GetAsync(input.HooshvareId);

        var workspace = await _workspaceRepository.GetAsync(hooshvare.WorkspaceId);

        var chatRoute = await _runtimeConfigurationResolver.ResolveAsync(

            workspace.Id,

            AICapabilityType.ChatCompletion);

        string? carriedSummary = null;



        if (input.CarrySummary && input.PreviousSessionId.HasValue)

        {

            var previous = await _sessionRepository.FindAsync(input.PreviousSessionId.Value);

            carriedSummary = previous?.CurrentSummary;

        }



        var session = new HooshvareContextSession(

            GuidGenerator.Create(),

            CurrentTenant.Id,

            hooshvare.Id,

            workspace.Id,

            workspace.Name,

            string.IsNullOrWhiteSpace(chatRoute.ModelId) ? workspace.Model : chatRoute.ModelId,

            chatRoute.MaxContextTokens > 0 ? chatRoute.MaxContextTokens : 200000);



        if (!string.IsNullOrWhiteSpace(carriedSummary))

        {

            session.SetSummary(carriedSummary);

        }



        await _sessionRepository.InsertAsync(session, autoSave: true);

        return await MapSessionAsync(session);

    }



    public virtual async Task<HooshvareContextSessionDto> ClearSessionContextAsync(Guid sessionId)

    {

        _logger.LogInformation("Hooshvare context clear started. SessionId={SessionId}", sessionId);

        var session = await _sessionRepository.GetAsync(sessionId);

        session.Clear();

        await _sessionRepository.UpdateAsync(session, autoSave: true);



        var turns = await _turnRepository.GetListAsync(turn => turn.SessionId == sessionId);

        _logger.LogDebug("Hooshvare context clear loaded turns. SessionId={SessionId} Count={Count}", sessionId, turns.Count);

        if (turns.Count > 0)

        {

            await _turnRepository.DeleteManyAsync(turns, autoSave: true);

        }



        var segments = await _segmentRepository.GetListAsync(segment => segment.SessionId == sessionId);

        _logger.LogDebug("Hooshvare context clear loaded segments. SessionId={SessionId} Count={Count}", sessionId, segments.Count);

        if (segments.Count > 0)

        {

            await _segmentRepository.DeleteManyAsync(segments, autoSave: true);

        }



        var result = await MapSessionAsync(session);

        _logger.LogInformation(

            "Hooshvare context clear completed. SessionId={SessionId} TurnCount={TurnCount} SegmentCount={SegmentCount} UsedTokens={UsedTokens}",

            sessionId,

            turns.Count,

            segments.Count,

            result.Usage.UsedTokens);

        return result;

    }



    public virtual async Task<List<HooshvareContextTurnDto>> GetTurnsAsync(Guid sessionId)

    {

        var session = await _sessionRepository.FindAsync(sessionId);

        if (session is null)

        {

            return [];

        }



        var turns = await _turnRepository.GetListAsync(turn => turn.SessionId == sessionId);

        return turns

            .OrderByDescending(turn => turn.CreationTime)

            .Select(turn => new HooshvareContextTurnDto

            {

                Id = turn.Id,

                SessionId = turn.SessionId,

                Model = turn.Model,

                UsedWebResearch = turn.UsedWebResearch,
                WebSourceCount = turn.WebSourceCount,
                UsedRag = turn.UsedRag,

                UsedMcp = turn.UsedMcp,

                DurationMs = turn.DurationMs,

                Status = turn.Status,

                CreationTime = turn.CreationTime

            })

            .ToList();

    }



    protected virtual async Task<HooshvareContextSessionDto> MapSessionAsync(HooshvareContextSession session)

    {

        return new HooshvareContextSessionDto

        {

            Id = session.Id,

            HooshvareId = session.HooshvareId,

            WorkspaceId = session.WorkspaceId,

            WorkspaceName = session.WorkspaceName,

            Model = session.Model,

            MaxContextTokens = session.MaxContextTokens,

            CurrentSummary = session.CurrentSummary,

            SummaryVersion = session.SummaryVersion,

            Usage = await BuildUsageAsync(session)

        };

    }



    protected virtual async Task<HooshvareContextUsageDto> BuildUsageAsync(HooshvareContextSession session)

    {

        return await HooshvareContextUsageBuilder.BuildAsync(

            session, _turnRepository, _segmentRepository, _options);

    }

}

