using SufiChain.SufiPlatform.SufiWorks.Features;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Permissions;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.Relations;
using SufiChain.SufiPlatform.Tags.Relations;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Features;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Users;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Relations;

/// <summary>
/// First pilot adapter: currently published public articles only. Internal and
/// private articles stay unavailable until their audience policies are integrated.
/// Relation commands must separately check Tags permissions and human approval.
/// </summary>
[ExposeServices(typeof(ITagRelationEntityResolver), typeof(KBArticleRelationEntityResolver))]
public class KBArticleRelationEntityResolver : ITagRelationEntityResolver, ITransientDependency
{
    private readonly IKBArticleRepository _articles;
    private readonly IHelpDeskProjectRepository _projects;
    private readonly ICurrentTenant _tenant;
    private readonly ICurrentUser _user;
    private readonly IPermissionChecker _permissions;
    private readonly IFeatureChecker _features;

    public string EntityType => HelpDeskRelationEntityTypes.Article;

    public KBArticleRelationEntityResolver(
        IKBArticleRepository articles,
        IHelpDeskProjectRepository projects,
        ICurrentTenant tenant,
        ICurrentUser user,
        IPermissionChecker permissions,
        IFeatureChecker features)
    {
        _articles = articles;
        _projects = projects;
        _tenant = tenant;
        _user = user;
        _permissions = permissions;
        _features = features;
    }

    public virtual async Task<IReadOnlyList<TagRelationEntityResolution>> ResolveAsync(
        IReadOnlyList<TagEntityReference> references,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(references);
        cancellationToken.ThrowIfCancellationRequested();
        if (references.Count > 100 || references.Any(x => x == null || x.EntityType != EntityType))
        {
            throw new ArgumentException("Expected at most 100 article references.", nameof(references));
        }

        if (references.Count == 0 || !_user.IsAuthenticated ||
            !await _permissions.IsGrantedAsync(KnowledgeBasePermissions.Articles.Default) ||
            !await _features.IsEnabledAsync(HelpDeskFeatures.Names.KnowledgeBase))
        {
            return Array.Empty<TagRelationEntityResolution>();
        }

        var tenantId = _tenant.Id;
        var ids = references.Select(x => x.EntityId).Distinct().ToArray();
        var articles = await _articles.GetListAsync(
            x => ids.Contains(x.Id) && x.TenantId == tenantId && !x.IsDeleted &&
                x.Status == ArticleStatus.Published && x.Visibility == ArticleVisibility.Public,
            includeDetails: false, cancellationToken: cancellationToken);
        var projectIds = articles.Select(x => x.ProjectId).Distinct().ToArray();
        if (projectIds.Length == 0)
        {
            return Array.Empty<TagRelationEntityResolution>();
        }

        var projects = await _projects.GetListAsync(
            x => projectIds.Contains(x.Id) && x.TenantId == tenantId && !x.IsDeleted && x.IsActive,
            includeDetails: false, cancellationToken: cancellationToken);
        var canRelate = await _permissions.IsGrantedAsync(KnowledgeBasePermissions.Articles.Edit);
        cancellationToken.ThrowIfCancellationRequested();
        if (_tenant.Id != tenantId)
        {
            return Array.Empty<TagRelationEntityResolution>();
        }

        var scopes = projects.Where(x => x.TenantId == tenantId && x.IsActive && !x.IsDeleted)
            .Select(x => x.Id).ToHashSet();
        return articles.Where(x => ids.Contains(x.Id) && x.TenantId == tenantId && !x.IsDeleted &&
                x.Status == ArticleStatus.Published && x.Visibility == ArticleVisibility.Public && scopes.Contains(x.ProjectId))
            .Select(x => new TagRelationEntityResolution(
                new TagEntityReference(EntityType, x.Id), tenantId,
                new TagEntityReference(HelpDeskRelationEntityTypes.Project, x.ProjectId), canRead: true, canRelate))
            .ToList();
    }
}
