using SufiChain.SufiPlatform.EventBus;
using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.HelpDesk.Projects;

[Serializable]
[EventName("SufiHelpDesk.Project.Created")]
public class HelpDeskProjectCreatedEto : SufiIntegrationEto
{
    public Guid ProjectId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
}

[Serializable]
[EventName("SufiHelpDesk.Project.Updated")]
public class HelpDeskProjectUpdatedEto : SufiIntegrationEto
{
    public Guid ProjectId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}

[Serializable]
[EventName("SufiHelpDesk.Project.Deleted")]
public class HelpDeskProjectDeletedEto : SufiIntegrationEto
{
    public Guid ProjectId { get; set; }
}
