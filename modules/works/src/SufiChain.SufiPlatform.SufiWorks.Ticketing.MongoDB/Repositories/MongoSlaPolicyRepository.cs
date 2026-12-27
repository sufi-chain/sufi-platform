using MongoDB.Driver;
using MongoDB.Driver.Linq;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.MongoDB;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Sla;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;

public class MongoSlaPolicyRepository :
    MongoDbRepository<ITicketingMongoDbContext, SlaPolicy, Guid>,
    ISlaPolicyRepository
{
    public MongoSlaPolicyRepository(IMongoDbContextProvider<ITicketingMongoDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public override async Task<SlaPolicy> GetAsync(
        Guid id,
        bool includeDetails = true,
        CancellationToken cancellationToken = default)
    {
        var policy = await base.GetAsync(id, includeDetails, GetCancellationToken(cancellationToken));
        return includeDetails
            ? await IncludeTargetsAsync(policy, GetCancellationToken(cancellationToken))
            : policy;
    }

    public override async Task<List<SlaPolicy>> GetListAsync(
        bool includeDetails = false,
        CancellationToken cancellationToken = default)
    {
        var policies = await base.GetListAsync(false, GetCancellationToken(cancellationToken));
        if (!includeDetails || policies.Count == 0)
        {
            return policies;
        }

        return await IncludeTargetsAsync(policies, GetCancellationToken(cancellationToken));
    }

    public override async Task<SlaPolicy?> FindAsync(
        Guid id,
        bool includeDetails = true,
        CancellationToken cancellationToken = default)
    {
        var policy = await base.FindAsync(id, includeDetails, GetCancellationToken(cancellationToken));
        return policy != null && includeDetails
            ? await IncludeTargetsAsync(policy, GetCancellationToken(cancellationToken))
            : policy;
    }

    public override async Task<SlaPolicy> InsertAsync(
        SlaPolicy entity,
        bool autoSave = false,
        CancellationToken cancellationToken = default)
    {
        var targets = entity.Targets.ToList();
        entity.Targets.Clear();

        var policy = await base.InsertAsync(entity, autoSave, GetCancellationToken(cancellationToken));

        if (targets.Count > 0)
        {
            var dbContext = await GetDbContextAsync(GetCancellationToken(cancellationToken));
            await dbContext.SlaTargets.InsertManyAsync(targets, cancellationToken: GetCancellationToken(cancellationToken));
            foreach (var target in targets)
            {
                policy.Targets.Add(target);
            }
        }

        return policy;
    }

    public override Task<SlaPolicy> UpdateAsync(
        SlaPolicy entity,
        bool autoSave = false,
        CancellationToken cancellationToken = default)
    {
        return UpdateWithTargetsAsync(entity, autoSave, cancellationToken);
    }

    public virtual async Task<SlaPolicy?> FindBestAsync(
        TicketPriority priority,
        Guid? projectId,
        Guid? categoryId,
        Guid? tenantId = null,
        CancellationToken cancellationToken = default)
    {
        var policies = await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
            .Where(x => x.IsActive)
            .ToListAsync(GetCancellationToken(cancellationToken));

        foreach (var policy in policies)
        {
            await IncludeTargetsAsync(policy, GetCancellationToken(cancellationToken));
        }

        return policies
            .Where(p => p.FindTarget(priority) != null)
            .Select(p => new { Policy = p, Score = GetSpecificityScore(p, projectId, categoryId) })
            .Where(x => x.Score > 0)
            .OrderByDescending(x => x.Score)
            .ThenBy(x => x.Policy.Name)
            .Select(x => x.Policy)
            .FirstOrDefault();
    }

    public virtual async Task<List<SlaPolicy>> GetActiveListAsync(
        Guid? tenantId = null,
        CancellationToken cancellationToken = default)
    {
        var policies = await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
            .Where(x => x.IsActive)
            .OrderBy(x => x.Name)
            .ToListAsync(GetCancellationToken(cancellationToken));

        foreach (var policy in policies)
        {
            await IncludeTargetsAsync(policy, GetCancellationToken(cancellationToken));
        }

        return policies;
    }

    protected virtual async Task<SlaPolicy> UpdateWithTargetsAsync(
        SlaPolicy entity,
        bool autoSave,
        CancellationToken cancellationToken)
    {
        var targets = entity.Targets.ToList();
        entity.Targets.Clear();

        var policy = await base.UpdateAsync(entity, autoSave, GetCancellationToken(cancellationToken));

        var dbContext = await GetDbContextAsync(GetCancellationToken(cancellationToken));
        await dbContext.SlaTargets.DeleteManyAsync(
            x => x.SlaPolicyId == entity.Id,
            GetCancellationToken(cancellationToken));

        if (targets.Count > 0)
        {
            await dbContext.SlaTargets.InsertManyAsync(targets, cancellationToken: GetCancellationToken(cancellationToken));
            foreach (var target in targets)
            {
                policy.Targets.Add(target);
            }
        }

        return policy;
    }

    protected virtual async Task<SlaPolicy> IncludeTargetsAsync(SlaPolicy policy, CancellationToken cancellationToken)
    {
        await IncludeTargetsAsync([policy], cancellationToken);
        return policy;
    }

    protected virtual async Task<List<SlaPolicy>> IncludeTargetsAsync(
        List<SlaPolicy> policies,
        CancellationToken cancellationToken)
    {
        var dbContext = await GetDbContextAsync(cancellationToken);
        var policyIds = policies.Select(policy => policy.Id).ToList();
        var targets = await dbContext.SlaTargets
            .AsQueryable()
            .Where(target => policyIds.Contains(target.SlaPolicyId))
            .ToListAsync(cancellationToken);
        var targetsByPolicy = targets
            .GroupBy(target => target.SlaPolicyId)
            .ToDictionary(group => group.Key, group => group.ToList());

        foreach (var policy in policies)
        {
            policy.Targets.Clear();
            if (!targetsByPolicy.TryGetValue(policy.Id, out var policyTargets))
            {
                continue;
            }

            foreach (var target in policyTargets)
            {
                policy.Targets.Add(target);
            }
        }

        return policies;
    }

    protected virtual int GetSpecificityScore(SlaPolicy policy, Guid? projectId, Guid? categoryId)
    {
        if (policy.ProjectId != null && policy.CategoryId != null)
        {
            return policy.ProjectId == projectId && policy.CategoryId == categoryId ? 3 : 0;
        }

        if (policy.ProjectId != null && policy.CategoryId == null)
        {
            return policy.ProjectId == projectId ? 2 : 0;
        }

        if (policy.ProjectId == null && policy.CategoryId == null)
        {
            return 1;
        }

        return 0;
    }
}
