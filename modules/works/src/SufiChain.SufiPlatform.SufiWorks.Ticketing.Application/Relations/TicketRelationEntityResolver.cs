using SufiChain.SufiPlatform.SufiWorks.Features;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Permissions;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.Relations;
using SufiChain.SufiPlatform.Tags.Relations;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Features;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Users;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Relations;

/// <summary>
/// Pilot adapter for authenticated agents with the ticket read permission.
/// Requester-only access and ticket comments are outside this adapter.
/// Relation commands must separately check Tags permissions and human approval.
/// </summary>
[ExposeServices(typeof(ITagRelationEntityResolver), typeof(TicketRelationEntityResolver))]
public class TicketRelationEntityResolver : ITagRelationEntityResolver, ITransientDependency
{
    private readonly ITicketRepository _tickets;
    private readonly IHelpDeskProjectRepository _projects;
    private readonly ICurrentTenant _tenant;
    private readonly ICurrentUser _user;
    private readonly IPermissionChecker _permissions;
    private readonly IFeatureChecker _features;
    private readonly IAbpLazyServiceProvider _lazyServiceProvider;

    public string EntityType => HelpDeskRelationEntityTypes.Ticket;

    public TicketRelationEntityResolver(
        ITicketRepository tickets,
        IHelpDeskProjectRepository projects,
        ICurrentTenant tenant,
        ICurrentUser user,
        IPermissionChecker permissions,
        IFeatureChecker features,
        IAbpLazyServiceProvider lazyServiceProvider)
    {
        _tickets = tickets;
        _projects = projects;
        _tenant = tenant;
        _user = user;
        _permissions = permissions;
        _features = features;
        _lazyServiceProvider = lazyServiceProvider;
    }

    public virtual async Task<IReadOnlyList<TagRelationEntityResolution>> ResolveAsync(
        IReadOnlyList<TagEntityReference> references,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(references);
        cancellationToken.ThrowIfCancellationRequested();
        if (references.Count > 100 || references.Any(x => x == null || x.EntityType != EntityType))
        {
            throw new ArgumentException("Expected at most 100 ticket references.", nameof(references));
        }

        if (references.Count == 0 || !_user.IsAuthenticated ||
            !await _permissions.IsGrantedAsync(TicketingPermissions.Tickets.Default) ||
            !await _features.IsEnabledAsync(HelpDeskFeatures.Names.Ticketing))
        {
            return Array.Empty<TagRelationEntityResolution>();
        }

        var tenantId = _tenant.Id;
        var ids = references.Select(x => x.EntityId).Distinct().ToArray();
        var tickets = await _tickets.GetListAsync(
            x => ids.Contains(x.Id) && x.TenantId == tenantId && !x.IsDeleted &&
                x.ProjectId != null,
            includeDetails: false, cancellationToken: cancellationToken);
        var projectIds = tickets.Where(x => x.ProjectId.HasValue).Select(x => x.ProjectId!.Value).Distinct().ToArray();
        if (projectIds.Length == 0)
        {
            return Array.Empty<TagRelationEntityResolution>();
        }

        var projects = await _projects.GetListAsync(
            x => projectIds.Contains(x.Id) && x.TenantId == tenantId && !x.IsDeleted && x.IsActive,
            includeDetails: false, cancellationToken: cancellationToken);
        var scope = await HelpDeskProjectAccessLookup.GetScopeAsync(_lazyServiceProvider, cancellationToken);
        var canRelate = await _permissions.IsGrantedAsync(TicketingPermissions.Tickets.Update);
        cancellationToken.ThrowIfCancellationRequested();
        if (_tenant.Id != tenantId)
        {
            return Array.Empty<TagRelationEntityResolution>();
        }

        var scopes = projects.Where(x => x.TenantId == tenantId && x.IsActive && !x.IsDeleted && scope.Allows(x.Id))
            .Select(x => x.Id).ToHashSet();
        return tickets.Where(x => ids.Contains(x.Id) && x.TenantId == tenantId && !x.IsDeleted &&
                x.ProjectId != null && scopes.Contains(x.ProjectId!.Value))
            .Select(x => new TagRelationEntityResolution(
                new TagEntityReference(EntityType, x.Id), tenantId,
                new TagEntityReference(HelpDeskRelationEntityTypes.Project, x.ProjectId!.Value), canRead: true, canRelate))
            .ToList();
    }
}
