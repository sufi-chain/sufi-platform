using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Versions;

public class TicketVersion : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }

    public Guid ProjectId { get; protected set; }

    public string Name { get; protected set; } = string.Empty;

    public string? Description { get; protected set; }

    public DateTime? ReleaseDate { get; protected set; }

    public DateTime? ReleasedAt { get; protected set; }

    public TicketVersionState State { get; protected set; }

    public int SortOrder { get; protected set; }

    protected TicketVersion()
    {
    }

    public TicketVersion(
        Guid id,
        Guid? tenantId,
        Guid projectId,
        string name,
        string? description,
        DateTime? releaseDate,
        int sortOrder)
        : base(id)
    {
        TenantId = tenantId;
        ProjectId = RequireProject(projectId);
        Rename(name, description);
        Schedule(releaseDate);
        SortOrder = sortOrder;
        State = TicketVersionState.Unreleased;
    }

    public virtual void Rename(string name, string? description)
    {
        Name = Check.NotNullOrWhiteSpace(name, nameof(name), TicketingConsts.MaxVersionNameLength).Trim();
        Description = NormalizeDescription(description, TicketingConsts.MaxVersionDescriptionLength);
    }

    public virtual void Schedule(DateTime? releaseDate)
    {
        ReleaseDate = releaseDate.HasValue ? TicketTimeTrackingDate.UtcDate(releaseDate.Value) : null;
    }

    public virtual void Reorder(int sortOrder) => SortOrder = sortOrder;

    public virtual void Release(DateTime releasedAt)
    {
        var at = releasedAt.Kind == DateTimeKind.Utc
            ? releasedAt
            : releasedAt.Kind == DateTimeKind.Local
                ? releasedAt.ToUniversalTime()
                : DateTime.SpecifyKind(releasedAt, DateTimeKind.Utc);
        ReleasedAt = at;
        ReleaseDate ??= TicketTimeTrackingDate.UtcDate(at);
        State = TicketVersionState.Released;
    }

    public virtual void Archive() => State = TicketVersionState.Archived;

    public virtual void Reopen()
    {
        State = TicketVersionState.Unreleased;
        ReleasedAt = null;
    }

    internal static Guid RequireProject(Guid projectId)
    {
        if (projectId == Guid.Empty)
        {
            throw new BusinessException(TicketingErrorCodes.VersionProjectRequired);
        }

        return projectId;
    }

    internal static string? NormalizeDescription(string? description, int max)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            return null;
        }

        return Check.Length(description.Trim(), nameof(description), max);
    }
}
