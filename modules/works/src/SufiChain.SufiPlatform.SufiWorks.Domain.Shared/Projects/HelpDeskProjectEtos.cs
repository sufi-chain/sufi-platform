using SufiChain.SufiPlatform.EventBus;
using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiWorks.Projects;

[Serializable]
[EventName("SufiWorks.Project.Created")]
public class HelpDeskProjectCreatedEto : SufiIntegrationEto
{
    public Guid ProjectId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
}

[Serializable]
[EventName("SufiWorks.Project.Updated")]
public class HelpDeskProjectUpdatedEto : SufiIntegrationEto
{
    public Guid ProjectId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}

[Serializable]
[EventName("SufiWorks.Project.Deleted")]
public class HelpDeskProjectDeletedEto : SufiIntegrationEto
{
    public Guid ProjectId { get; set; }
}
