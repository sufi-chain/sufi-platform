using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

/// <summary>
/// Writes memory rows without an interactive permission check.
/// The background job has no user. Live runs use the same tables as <see cref="IAgentMemoryAppService"/>.
/// </summary>
public class AgentMemoryWriter : ITransientDependency
{
    private readonly IRepository<AgentSemanticFactRecord, Guid> _facts;
    private readonly IRepository<AgentEpisodicMemoryRecord, Guid> _episodes;
    private readonly IRepository<AgentRunSharedMemoryRecord, Guid> _shared;
    private readonly ICurrentTenant _currentTenant;
    private readonly IGuidGenerator _guids;
    private readonly IClock _clock;

    public AgentMemoryWriter(
        IRepository<AgentSemanticFactRecord, Guid> facts,
        IRepository<AgentEpisodicMemoryRecord, Guid> episodes,
        IRepository<AgentRunSharedMemoryRecord, Guid> shared,
        ICurrentTenant currentTenant,
        IGuidGenerator guids,
        IClock clock)
    {
        _facts = facts;
        _episodes = episodes;
        _shared = shared;
        _currentTenant = currentTenant;
        _guids = guids;
        _clock = clock;
    }

    public virtual async Task<int> WriteFactsAsync(
        Guid? tenantId,
        AgentMemorySubject subject,
        IReadOnlyList<ExtractedSemanticFact> facts,
        string provenance,
        CancellationToken cancellationToken = default)
    {
        if (!SemanticFactExtraction.ScopeMatches(tenantId, _currentTenant.Id))
        {
            return 0;
        }

        var accepted = SemanticFactExtraction.ForTenant(tenantId, facts);
        var catalog = new AgentMemoryCatalog();
        var written = 0;
        foreach (var fact in accepted)
        {
            var stored = catalog.AddFact(
                _currentTenant.Id,
                subject,
                fact.Key,
                fact.Value,
                Fit(provenance, 256),
                fact.Confidence,
                expiresAt: null,
                _clock.Now);
            await _facts.InsertAsync(new AgentSemanticFactRecord(
                stored.Id,
                _currentTenant.Id,
                subject,
                stored.Key,
                stored.Value,
                stored.Provenance,
                stored.Confidence,
                stored.ExpiresAt), autoSave: true, cancellationToken);
            written++;
        }

        return written;
    }

    public virtual async Task WriteEpisodeAsync(
        Guid? tenantId,
        AgentMemorySubject subject,
        string sourceKind,
        string sourceId,
        string excerpt,
        CancellationToken cancellationToken = default)
    {
        if (!SemanticFactExtraction.ScopeMatches(tenantId, _currentTenant.Id) || string.IsNullOrWhiteSpace(excerpt))
        {
            return;
        }

        var catalog = new AgentMemoryCatalog();
        var episode = catalog.AddEpisode(
            _currentTenant.Id,
            subject,
            sourceKind,
            Fit(sourceId, 64),
            Fit(excerpt.Trim(), 4000),
            _clock.Now);
        await _episodes.InsertAsync(new AgentEpisodicMemoryRecord(
            episode.Id,
            _currentTenant.Id,
            subject,
            episode.SourceKind,
            episode.SourceId,
            episode.Excerpt,
            episode.ExpiresAt), autoSave: true, cancellationToken);
    }

    public virtual async Task SetRunMemoryAsync(
        Guid? tenantId,
        Guid runId,
        AgentMemorySubject subject,
        string key,
        string value,
        CancellationToken cancellationToken = default)
    {
        if (!SemanticFactExtraction.ScopeMatches(tenantId, _currentTenant.Id) || string.IsNullOrWhiteSpace(key))
        {
            return;
        }

        var memoryKey = Fit(key.Trim(), 128);
        var existing = await _shared.FirstOrDefaultAsync(
            row => row.RunId == runId && row.MemoryKey == memoryKey,
            cancellationToken);
        if (existing == null)
        {
            await _shared.InsertAsync(new AgentRunSharedMemoryRecord(
                _guids.Create(),
                _currentTenant.Id,
                runId,
                subject,
                memoryKey,
                Fit(value, 4000)), autoSave: true, cancellationToken);
            return;
        }

        if (!AgentMemoryCatalog.SameTenant(existing.TenantId, _currentTenant.Id))
        {
            return;
        }

        existing.SetValue(Fit(value, 4000));
        await _shared.UpdateAsync(existing, autoSave: true, cancellationToken);
    }

    private static string Fit(string? value, int max)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        var trimmed = value.Trim();
        return trimmed.Length <= max ? trimmed : trimmed[..max];
    }
}
