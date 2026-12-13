namespace SufiChain.SufiPlatform.HelpDesk.Projects;

/// <summary>
/// Projects the current actor may open. Administrators and anonymous callers are unrestricted.
/// A restricted scope lists only granted project ids. Project access never widens permissions.
/// </summary>
public sealed class HelpDeskProjectAccessScope
{
    private static readonly IReadOnlySet<Guid> Empty = new HashSet<Guid>();

    private HelpDeskProjectAccessScope(bool isUnrestricted, IReadOnlySet<Guid> projectIds)
    {
        IsUnrestricted = isUnrestricted;
        ProjectIds = projectIds;
    }

    public static HelpDeskProjectAccessScope Unrestricted { get; } = new(true, Empty);

    public bool IsUnrestricted { get; }

    public IReadOnlySet<Guid> ProjectIds { get; }

    /// <summary>
    /// Null when every project is visible. An empty collection when the actor has no grants.
    /// </summary>
    public IReadOnlyCollection<Guid>? RestrictToProjectIds => IsUnrestricted ? null : ProjectIds;

    public static HelpDeskProjectAccessScope Restricted(IEnumerable<Guid> projectIds)
    {
        var ids = projectIds?.Where(id => id != Guid.Empty).ToHashSet() ?? [];
        return new HelpDeskProjectAccessScope(false, ids);
    }

    public bool Allows(Guid projectId) => IsUnrestricted || ProjectIds.Contains(projectId);

    public bool Allows(Guid? projectId, bool allowUnscoped = false)
    {
        if (IsUnrestricted)
        {
            return true;
        }

        if (projectId is null || projectId == Guid.Empty)
        {
            return allowUnscoped;
        }

        return ProjectIds.Contains(projectId.Value);
    }
}
