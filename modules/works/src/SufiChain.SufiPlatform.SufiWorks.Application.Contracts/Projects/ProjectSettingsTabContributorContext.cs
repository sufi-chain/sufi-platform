namespace SufiChain.SufiPlatform.SufiWorks.Projects;

/// <summary>
/// Context passed to each <see cref="IProjectSettingsTabContributor"/> during tab registration.
/// </summary>
public class ProjectSettingsTabContributorContext
{
    public Guid ProjectId { get; set; }

    public ICollection<ProjectSettingsTabDefinition> Tabs { get; } = new List<ProjectSettingsTabDefinition>();
}
