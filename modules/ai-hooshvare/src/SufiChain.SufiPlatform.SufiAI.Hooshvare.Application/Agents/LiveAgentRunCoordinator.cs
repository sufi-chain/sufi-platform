using System.Text.Json;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Features;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.SufiCom.Chat.Usage;
using Volo.Abp.Authorization;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using SufiChain.SufiPlatform.Features;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Users;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

public class LiveAgentTurn
{
    public string? HooshvareKey { get; set; }

    public Guid? SessionId { get; set; }

    public string? UserMessage { get; set; }

    public string? AssistantMessage { get; set; }

    public string? MetadataJson { get; set; }

    public string? WorkspaceName { get; set; }

    public string? ProviderName { get; set; }

    public int? InputTokens { get; set; }

    public int? OutputTokens { get; set; }

    public int? TotalTokens { get; set; }

    public Guid? RunId { get; set; }
}

/// <summary>
/// Opens a durable run for a live hooshvare turn, records the episode, and queues fact extraction.
/// Shared run memory is written through <see cref="IAgentMemoryAppService"/> when the caller is signed in.
/// </summary>
public class LiveAgentRunCoordinator : ITransientDependency
{
    private readonly IRepository<AgentRun, Guid> _runs;
    private readonly IFeatureChecker _features;
    private readonly IAgentMemoryAppService _memory;
    private readonly AgentMemoryWriter _writer;
    private readonly IBackgroundJobManager _jobs;
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IGuidGenerator _guids;
    private readonly IClock _clock;
    private readonly IChatAgentTurnEntitlement _entitlement;

    public LiveAgentRunCoordinator(
        IRepository<AgentRun, Guid> runs,
        IFeatureChecker features,
        IAgentMemoryAppService memory,
        AgentMemoryWriter writer,
        IBackgroundJobManager jobs,
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IGuidGenerator guids,
        IClock clock,
        IChatAgentTurnEntitlement entitlement)
    {
        _runs = runs;
        _features = features;
        _memory = memory;
        _writer = writer;
        _jobs = jobs;
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _guids = guids;
        _clock = clock;
        _entitlement = entitlement;
    }

    public virtual async Task<Guid?> BeginAsync(string? hooshvareKey, Guid? sessionId, string? message, CancellationToken cancellationToken = default)
    {
        await _entitlement.EnsureAgentInPlanAsync(cancellationToken);
        await _entitlement.EnsureQuotaAsync(sessionId ?? Guid.Empty, cancellationToken);

        var run = LiveAgentRunResume.Open(
            _guids.Create(),
            _currentTenant.Id,
            _currentUser.Id,
            Fit(message, AgentFoundationsConsts.MaxRequestLength),
            string.IsNullOrWhiteSpace(hooshvareKey) ? ProductAgentKeys.Chat : hooshvareKey,
            _guids,
            "live-" + _guids.Create().ToString("N"));
        await _runs.InsertAsync(run, autoSave: true, cancellationToken);
        await RememberAsync(run.Id, Subject(), LiveAgentRunResume.RequestMemoryKey, message ?? string.Empty, cancellationToken);
        return run.Id;
    }

    public virtual async Task<bool> TrySuspendAsync(
        Guid runId,
        string toolName,
        string workspaceName,
        string? accessLevel,
        string? sessionId,
        IReadOnlyDictionary<string, object?> parameters,
        CancellationToken cancellationToken = default)
    {
        if (!await _features.IsEnabledAsync(SufiAiHooshvaresFeatures.Agents))
        {
            return false;
        }

        string parametersJson;
        try
        {
            parametersJson = JsonSerializer.Serialize(parameters);
        }
        catch (NotSupportedException)
        {
            return false;
        }

        var payload = LiveAgentRunResume.BuildPayload(toolName, workspaceName, accessLevel, sessionId, parametersJson);
        if (payload == null)
        {
            return false;
        }

        var run = await _runs.FindAsync(runId, includeDetails: true, cancellationToken);
        if (run == null || !AgentMemoryCatalog.SameTenant(run.TenantId, _currentTenant.Id))
        {
            return false;
        }

        if (!LiveAgentRunResume.TrySuspend(run, toolName, payload, _clock.Now, _guids))
        {
            return false;
        }

        await _runs.UpdateAsync(run, autoSave: true, cancellationToken);
        await RememberAsync(run.Id, SubjectFor(run), LiveAgentRunResume.ToolResultMemoryKey, "paused:" + toolName, cancellationToken);
        return true;
    }

    public virtual async Task FinishAsync(Guid? runId, string? reply, CancellationToken cancellationToken = default)
    {
        if (runId is not Guid id)
        {
            return;
        }

        var run = await _runs.FindAsync(id, includeDetails: true, cancellationToken);
        if (run == null || !AgentMemoryCatalog.SameTenant(run.TenantId, _currentTenant.Id))
        {
            return;
        }

        if (LiveAgentRunResume.TryFinish(run, reply, _clock.Now, _guids))
        {
            await _runs.UpdateAsync(run, autoSave: true, cancellationToken);
            await RememberAsync(run.Id, SubjectFor(run), LiveAgentRunResume.ReplyMemoryKey, reply ?? string.Empty, cancellationToken);
        }
    }

    public virtual async Task AbandonAsync(Guid? runId, CancellationToken cancellationToken = default)
    {
        if (runId is not Guid id)
        {
            return;
        }

        var run = await _runs.FindAsync(id, includeDetails: true, cancellationToken);
        if (run == null || !AgentMemoryCatalog.SameTenant(run.TenantId, _currentTenant.Id))
        {
            return;
        }

        LiveAgentRunResume.Abandon(run);
        if (run.Status == AgentRunStatus.Cancelled)
        {
            await _runs.UpdateAsync(run, autoSave: true, cancellationToken);
        }
    }

    public virtual async Task RecordTurnAsync(LiveAgentTurn turn, CancellationToken cancellationToken = default)
    {
        if (!await _features.IsEnabledAsync(SufiAiHooshvaresFeatures.Agents))
        {
            return;
        }

        // Outer gates (inbox / runtime) set SuppressInner and record once. Direct live
        // paths without that scope still meter here on the Chat AI ledger.
        if (!ChatAgentTurnRecording.CallerRecords && turn.SessionId is Guid sessionId)
        {
            await _entitlement.RecordCompletedTurnAsync(
                sessionId,
                turn.InputTokens,
                turn.OutputTokens,
                turn.TotalTokens,
                turn.ProviderName,
                turn.WorkspaceName,
                cancellationToken);
        }

        var context = HooshvareRequestContextMetadata.TryParseContext(turn.MetadataJson);
        context.TryGetValue("ticketId", out var ticketId);
        var sourceKind = AgentMemoryRetention.EpisodeSourceKind(ticketId);
        var sourceId = sourceKind == AgentMemoryRetention.TicketSourceKind
            ? ticketId!
            : turn.SessionId?.ToString("D") ?? _guids.Create().ToString("N");
        var excerpt = Fit((turn.UserMessage ?? string.Empty) + "\n" + (turn.AssistantMessage ?? string.Empty), 4000);
        var subject = Subject();
        await _writer.WriteEpisodeAsync(_currentTenant.Id, subject, sourceKind, sourceId, excerpt, cancellationToken);

        if (string.IsNullOrWhiteSpace(turn.WorkspaceName) || string.IsNullOrWhiteSpace(excerpt))
        {
            return;
        }

        await _jobs.EnqueueAsync(new SemanticFactExtractionJobArgs
        {
            TenantId = _currentTenant.Id,
            WorkspaceName = turn.WorkspaceName,
            SubjectKind = subject.Kind,
            SubjectId = subject.Id,
            Transcript = excerpt,
            Provenance = Fit("extract:" + (turn.SessionId?.ToString("N") ?? "turn"), 256)
        });
    }

    private async Task RememberAsync(Guid runId, AgentMemorySubject subject, string key, string value, CancellationToken cancellationToken)
    {
        var input = new AgentRunMemoryInput
        {
            RunId = runId,
            SubjectKind = subject.Kind,
            SubjectId = subject.Id,
            Key = key,
            Value = Fit(value, 4000)
        };
        if (_currentUser.IsAuthenticated)
        {
            try
            {
                await _memory.SetRunMemoryAsync(input, cancellationToken);
                return;
            }
            catch (AbpAuthorizationException)
            {
            }
        }

        await _writer.SetRunMemoryAsync(_currentTenant.Id, runId, subject, key, input.Value, cancellationToken);
    }

    private AgentMemorySubject Subject()
    {
        return _currentUser.Id is Guid userId
            ? AgentMemorySubject.User(userId)
            : AgentMemorySubject.ForTenant(_currentTenant.Id);
    }

    private static AgentMemorySubject SubjectFor(AgentRun run)
    {
        return run.UserId is Guid userId
            ? AgentMemorySubject.User(userId)
            : AgentMemorySubject.ForTenant(run.TenantId);
    }

    private static string Fit(string? value, int max)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        return value.Length <= max ? value : value[..max];
    }
}
