using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.Features;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Features;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Permissions;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

[Authorize(AIHooshvarePermissions.Agents)]
[RequiresFeature(SufiAiHooshvaresFeatures.Enable, SufiAiHooshvaresFeatures.Agents, RequiresAll = true)]
public class AgentMemoryAppService : SufiApplicationService, IAgentMemoryAppService
{
    private readonly IRepository<AgentSemanticFactRecord, Guid> _facts;
    private readonly IRepository<AgentEpisodicMemoryRecord, Guid> _episodes;
    private readonly IRepository<AgentRunSharedMemoryRecord, Guid> _shared;
    private readonly IRepository<AgentWorkingMemoryRecord, Guid> _working;
    private readonly IRepository<AgentMemoryPolicyRecord, Guid> _policies;
    private readonly IRepository<AgentMemoryErasureRecord, Guid> _erasures;
    private readonly IHooshvareSessionMemoryStore _sessionMemory;

    public AgentMemoryAppService(
        IRepository<AgentSemanticFactRecord, Guid> facts,
        IRepository<AgentEpisodicMemoryRecord, Guid> episodes,
        IRepository<AgentRunSharedMemoryRecord, Guid> shared,
        IRepository<AgentWorkingMemoryRecord, Guid> working,
        IRepository<AgentMemoryPolicyRecord, Guid> policies,
        IRepository<AgentMemoryErasureRecord, Guid> erasures,
        IHooshvareSessionMemoryStore sessionMemory)
    {
        _facts = facts;
        _episodes = episodes;
        _shared = shared;
        _working = working;
        _policies = policies;
        _erasures = erasures;
        _sessionMemory = sessionMemory;
    }

    public virtual async Task<AgentMemoryFactDto> RecordFactAsync(RecordAgentMemoryFactInput input, CancellationToken cancellationToken = default)
    {
        EnsureDeskSubject(input.SubjectKind, input.SubjectId);
        var subject = Subject(input.SubjectKind, input.SubjectId);
        var catalog = await CatalogAsync();
        var fact = catalog.AddFact(
            CurrentTenant.Id,
            subject,
            input.Key,
            input.Value,
            input.Provenance,
            input.Confidence,
            input.ExpiresAt,
            Clock.Now);
        var row = new AgentSemanticFactRecord(
            fact.Id,
            CurrentTenant.Id,
            subject,
            fact.Key,
            fact.Value,
            fact.Provenance,
            fact.Confidence,
            fact.ExpiresAt);
        await _facts.InsertAsync(row, autoSave: true, cancellationToken);
        return new AgentMemoryFactDto
        {
            Id = row.Id,
            Key = row.FactKey,
            Value = row.FactValue,
            Provenance = row.Provenance,
            Confidence = row.Confidence,
            ExpiresAt = row.ExpiresAt
        };
    }

    public virtual async Task UpdateFactAsync(Guid id, string value, CancellationToken cancellationToken = default)
    {
        var row = await _facts.GetAsync(id, cancellationToken: cancellationToken);
        if (!AgentMemoryCatalog.SameTenant(row.TenantId, CurrentTenant.Id)
            || !CanEditFact(row.SubjectKind, row.SubjectId))
        {
            throw new BusinessException(AIHooshvareErrorCodes.MemoryEraseNotAllowed);
        }

        row.SetValue(value);
        await _facts.UpdateAsync(row, autoSave: true, cancellationToken);
    }

    public virtual async Task RecordEpisodeAsync(RecordAgentEpisodeInput input, CancellationToken cancellationToken = default)
    {
        var subject = Subject(input.SubjectKind, input.SubjectId);
        var catalog = await CatalogAsync();
        var episode = catalog.AddEpisode(CurrentTenant.Id, subject, input.SourceKind, input.SourceId, input.Excerpt, Clock.Now);
        await _episodes.InsertAsync(new AgentEpisodicMemoryRecord(
            episode.Id,
            CurrentTenant.Id,
            subject,
            episode.SourceKind,
            episode.SourceId,
            episode.Excerpt,
            episode.ExpiresAt), autoSave: true, cancellationToken);
    }

    public virtual async Task RememberWorkingAsync(
        Guid hooshvareId,
        Guid sessionId,
        string subjectKind,
        string subjectId,
        string summary,
        CancellationToken cancellationToken = default)
    {
        var subject = Subject(subjectKind, subjectId);
        var existing = await _working.FirstOrDefaultAsync(
            row => row.HooshvareId == hooshvareId && row.SessionId == sessionId && row.SubjectId == subject.Id,
            cancellationToken);
        if (existing == null)
        {
            await _working.InsertAsync(new AgentWorkingMemoryRecord(
                GuidGenerator.Create(),
                CurrentTenant.Id,
                subject,
                hooshvareId,
                sessionId,
                summary), autoSave: true, cancellationToken);
            return;
        }

        existing.SetSummary(summary);
        await _working.UpdateAsync(existing, autoSave: true, cancellationToken);
    }

    public virtual async Task<IReadOnlyList<AgentMemoryHitDto>> RetrieveAsync(
        string subjectKind,
        string subjectId,
        string? exactKey,
        CancellationToken cancellationToken = default)
    {
        EnsureDeskSubject(subjectKind, subjectId);
        var subject = Subject(subjectKind, subjectId);
        var catalog = await LoadSubjectAsync(subject, cancellationToken);
        return catalog.Retrieve(CurrentTenant.Id, subject, exactKey, Clock.Now)
            .Select(hit => new AgentMemoryHitDto
            {
                Id = hit.Id,
                Tier = hit.Tier,
                Key = hit.Key,
                Text = hit.Text,
                Confidence = hit.Confidence
            })
            .ToList();
    }

    public virtual async Task SetRunMemoryAsync(AgentRunMemoryInput input, CancellationToken cancellationToken = default)
    {
        var subject = Subject(input.SubjectKind, input.SubjectId);
        var existing = await _shared.FirstOrDefaultAsync(
            row => row.RunId == input.RunId && row.MemoryKey == input.Key,
            cancellationToken);
        if (existing == null)
        {
            await _shared.InsertAsync(new AgentRunSharedMemoryRecord(
                GuidGenerator.Create(),
                CurrentTenant.Id,
                input.RunId,
                subject,
                input.Key,
                input.Value), autoSave: true, cancellationToken);
            return;
        }

        if (!AgentMemoryCatalog.SameTenant(existing.TenantId, CurrentTenant.Id))
        {
            throw new BusinessException(AIHooshvareErrorCodes.MemoryEraseNotAllowed);
        }

        existing.SetValue(input.Value);
        await _shared.UpdateAsync(existing, autoSave: true, cancellationToken);
    }

    public virtual async Task<string?> GetRunMemoryAsync(Guid runId, string key, CancellationToken cancellationToken = default)
    {
        var row = await _shared.FirstOrDefaultAsync(item => item.RunId == runId && item.MemoryKey == key, cancellationToken);
        if (row == null || !AgentMemoryCatalog.SameTenant(row.TenantId, CurrentTenant.Id))
        {
            return null;
        }

        return row.MemoryValue;
    }

    public virtual async Task<int> EraseAsync(EraseAgentMemoryInput input, CancellationToken cancellationToken = default)
    {
        var subject = Subject(input.SubjectKind, input.SubjectId);
        var isAdmin = await AuthorizationService.IsGrantedAsync(AIHooshvarePermissions.Edit);
        if (!AgentMemoryCatalog.CallerMayErase(isAdmin, CurrentUser.Id, subject))
        {
            throw new BusinessException(AIHooshvareErrorCodes.MemoryEraseNotAllowed);
        }

        var catalog = await LoadSubjectAsync(subject, cancellationToken);
        var erased = catalog.Erase(CurrentTenant.Id, subject);
        await DeleteSubjectAsync(_facts, subject, cancellationToken);
        await DeleteSubjectAsync(_episodes, subject, cancellationToken);
        await DeleteSubjectAsync(_shared, subject, cancellationToken);
        await DeleteSubjectAsync(_working, subject, cancellationToken);
        foreach (var (hooshvareId, sessionId) in erased.WorkingSessions)
        {
            await _sessionMemory.RemoveAsync(hooshvareId, sessionId, cancellationToken);
        }

        await _erasures.InsertAsync(new AgentMemoryErasureRecord(
            GuidGenerator.Create(),
            CurrentTenant.Id,
            subject,
            CurrentUser.Id,
            erased.Removed), autoSave: true, cancellationToken);
        return erased.Removed;
    }

    public virtual async Task ForgetFactAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var row = await _facts.GetAsync(id, cancellationToken: cancellationToken);
        if (!AgentMemoryCatalog.SameTenant(row.TenantId, CurrentTenant.Id)
            || !CanEditFact(row.SubjectKind, row.SubjectId))
        {
            throw new BusinessException(AIHooshvareErrorCodes.MemoryEraseNotAllowed);
        }

        await _facts.DeleteAsync(row, autoSave: true, cancellationToken);
    }

    private async Task<AgentMemoryCatalog> CatalogAsync()
    {
        var catalog = new AgentMemoryCatalog();
        var policy = await _policies.FirstOrDefaultAsync();
        if (policy != null && AgentMemoryCatalog.SameTenant(policy.TenantId, CurrentTenant.Id))
        {
            catalog.SetPolicy(CurrentTenant.Id, new AgentMemoryPolicy
            {
                ExactFactsOnly = policy.ExactFactsOnly
            });
        }

        return catalog;
    }

    private async Task<AgentMemoryCatalog> LoadSubjectAsync(AgentMemorySubject subject, CancellationToken cancellationToken)
    {
        var catalog = await CatalogAsync();
        var facts = await _facts.GetListAsync(
            row => row.SubjectKind == subject.Kind && row.SubjectId == subject.Id,
            cancellationToken: cancellationToken);
        foreach (var row in facts.Where(row => AgentMemoryCatalog.SameTenant(row.TenantId, CurrentTenant.Id)))
        {
            catalog.AddFact(row.TenantId, subject, row.FactKey, row.FactValue, row.Provenance, row.Confidence, row.ExpiresAt, Clock.Now, row.Id);
        }

        var episodes = await _episodes.GetListAsync(
            row => row.SubjectKind == subject.Kind && row.SubjectId == subject.Id,
            cancellationToken: cancellationToken);
        foreach (var row in episodes.Where(row => AgentMemoryCatalog.SameTenant(row.TenantId, CurrentTenant.Id)))
        {
            catalog.AddEpisode(row.TenantId, subject, row.SourceKind, row.SourceId, row.Excerpt, Clock.Now, row.ExpiresAt);
        }

        var shared = await _shared.GetListAsync(
            row => row.SubjectKind == subject.Kind && row.SubjectId == subject.Id,
            cancellationToken: cancellationToken);
        foreach (var row in shared.Where(row => AgentMemoryCatalog.SameTenant(row.TenantId, CurrentTenant.Id)))
        {
            catalog.SetShared(row.TenantId, row.RunId, subject, row.MemoryKey, row.MemoryValue);
        }

        var working = await _working.GetListAsync(
            row => row.SubjectKind == subject.Kind && row.SubjectId == subject.Id,
            cancellationToken: cancellationToken);
        foreach (var row in working.Where(row => AgentMemoryCatalog.SameTenant(row.TenantId, CurrentTenant.Id)))
        {
            catalog.SetWorking(row.TenantId, subject, row.HooshvareId, row.SessionId, row.Summary);
        }

        return catalog;
    }

    private async Task DeleteSubjectAsync<T>(IRepository<T, Guid> repository, AgentMemorySubject subject, CancellationToken cancellationToken)
        where T : class, Volo.Abp.Domain.Entities.IEntity<Guid>
    {
        // Subject columns differ per record. Callers pass the matching repository through a local filter.
        if (repository is IRepository<AgentSemanticFactRecord, Guid> facts)
        {
            var rows = await facts.GetListAsync(row => row.SubjectKind == subject.Kind && row.SubjectId == subject.Id, cancellationToken: cancellationToken);
            await facts.DeleteManyAsync(rows.Where(row => AgentMemoryCatalog.SameTenant(row.TenantId, CurrentTenant.Id)).ToList(), autoSave: true, cancellationToken);
            return;
        }

        if (repository is IRepository<AgentEpisodicMemoryRecord, Guid> episodes)
        {
            var rows = await episodes.GetListAsync(row => row.SubjectKind == subject.Kind && row.SubjectId == subject.Id, cancellationToken: cancellationToken);
            await episodes.DeleteManyAsync(rows.Where(row => AgentMemoryCatalog.SameTenant(row.TenantId, CurrentTenant.Id)).ToList(), autoSave: true, cancellationToken);
            return;
        }

        if (repository is IRepository<AgentRunSharedMemoryRecord, Guid> shared)
        {
            var rows = await shared.GetListAsync(row => row.SubjectKind == subject.Kind && row.SubjectId == subject.Id, cancellationToken: cancellationToken);
            await shared.DeleteManyAsync(rows.Where(row => AgentMemoryCatalog.SameTenant(row.TenantId, CurrentTenant.Id)).ToList(), autoSave: true, cancellationToken);
            return;
        }

        if (repository is IRepository<AgentWorkingMemoryRecord, Guid> working)
        {
            var rows = await working.GetListAsync(row => row.SubjectKind == subject.Kind && row.SubjectId == subject.Id, cancellationToken: cancellationToken);
            await working.DeleteManyAsync(rows.Where(row => AgentMemoryCatalog.SameTenant(row.TenantId, CurrentTenant.Id)).ToList(), autoSave: true, cancellationToken);
        }
    }

    private bool CanEditFact(string kind, string id)
    {
        if (CurrentUser.Id is not Guid userId)
        {
            return false;
        }

        if (string.Equals(kind, AgentMemorySubjectKinds.ChatAgent, StringComparison.OrdinalIgnoreCase))
        {
            return id.StartsWith(userId.ToString("D") + ":", StringComparison.OrdinalIgnoreCase);
        }

        return string.Equals(kind, AgentMemorySubjectKinds.User, StringComparison.OrdinalIgnoreCase)
            && string.Equals(id, userId.ToString("D"), StringComparison.OrdinalIgnoreCase);
    }

    private void EnsureDeskSubject(string kind, string id)
    {
        if (!string.Equals(kind, AgentMemorySubjectKinds.ChatAgent, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (!CanEditFact(kind, id))
        {
            throw new BusinessException(AIHooshvareErrorCodes.MemoryEraseNotAllowed);
        }
    }

    private static AgentMemorySubject Subject(string kind, string id)
    {
        if (string.IsNullOrWhiteSpace(kind) || string.IsNullOrWhiteSpace(id))
        {
            throw new BusinessException(AIHooshvareErrorCodes.InvalidContextValue);
        }

        return new AgentMemorySubject(kind.Trim(), id.Trim());
    }
}
