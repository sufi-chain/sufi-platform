using Volo.Abp.Authorization;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.HelpDesk.Projects;

public static class HelpDeskProjectAccessLookup
{
    public static async Task<HelpDeskProjectAccessScope> GetScopeAsync(
        IAbpLazyServiceProvider? lazyServiceProvider,
        CancellationToken cancellationToken = default)
    {
        if (lazyServiceProvider == null)
        {
            return HelpDeskProjectAccessScope.Unrestricted;
        }

        var checker = lazyServiceProvider.LazyGetService<IHelpDeskProjectAccessChecker>();
        if (checker == null)
        {
            return HelpDeskProjectAccessScope.Unrestricted;
        }

        return await checker.GetScopeAsync(cancellationToken) ?? HelpDeskProjectAccessScope.Unrestricted;
    }

    public static async Task EnsureAsync(
        IAbpLazyServiceProvider? lazyServiceProvider,
        Guid? projectId,
        bool allowUnscoped = false,
        CancellationToken cancellationToken = default)
    {
        var scope = await GetScopeAsync(lazyServiceProvider, cancellationToken);
        scope.Ensure(projectId, allowUnscoped);
    }

    /// <summary>
    /// Keeps tenant-wide rows (no project) and rows for granted projects.
    /// A named project that the actor cannot open is forbidden.
    /// </summary>
    public static async Task<IEnumerable<T>> WhereConfiguredAsync<T>(
        IAbpLazyServiceProvider? lazyServiceProvider,
        IEnumerable<T> source,
        Func<T, Guid?> projectId,
        Guid? requestedProjectId = null,
        CancellationToken cancellationToken = default)
    {
        var scope = await GetScopeAsync(lazyServiceProvider, cancellationToken);
        if (requestedProjectId is { } requested && requested != Guid.Empty)
        {
            scope.Ensure(requested);
        }

        return source.WhereAllowed(scope, projectId, allowUnscoped: true);
    }
}

public static class HelpDeskProjectAccessScopeExtensions
{
    public static void Ensure(this HelpDeskProjectAccessScope scope, Guid? projectId, bool allowUnscoped = false)
    {
        if (scope.Allows(projectId, allowUnscoped))
        {
            return;
        }

        throw new AbpAuthorizationException(HelpDeskErrorCodes.ProjectAccessDenied, HelpDeskErrorCodes.ProjectAccessDenied);
    }

    public static void Ensure(this HelpDeskProjectAccessScope scope, Guid projectId) =>
        scope.Ensure(projectId, allowUnscoped: false);

    public static IEnumerable<T> WhereAllowed<T>(
        this IEnumerable<T> source,
        HelpDeskProjectAccessScope scope,
        Func<T, Guid?> projectId,
        bool allowUnscoped = false)
    {
        if (scope.IsUnrestricted)
        {
            return source;
        }

        return source.Where(item => scope.Allows(projectId(item), allowUnscoped));
    }
}
