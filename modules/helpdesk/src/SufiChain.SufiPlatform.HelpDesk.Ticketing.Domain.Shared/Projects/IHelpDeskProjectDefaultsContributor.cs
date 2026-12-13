namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Projects;

/// <summary>
/// Optional piece of the defaults a new HelpDesk project receives.
/// The workflow seeder always runs. Board and issue-type lanes implement this
/// when their models are present. A missing implementation is a no-op.
/// </summary>
public interface IHelpDeskProjectDefaultsContributor
{
    Task EnsureAsync(HelpDeskProjectDefaultsRequest request, CancellationToken cancellationToken = default);
}

public sealed class HelpDeskProjectDefaultsRequest
{
    public Guid ProjectId { get; init; }

    public string ProjectName { get; init; } = string.Empty;

    public Guid? TenantId { get; init; }
}
