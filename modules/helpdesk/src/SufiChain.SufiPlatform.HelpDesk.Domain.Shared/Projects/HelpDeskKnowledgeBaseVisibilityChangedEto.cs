namespace SufiChain.SufiPlatform.HelpDesk.Projects;

public class HelpDeskKnowledgeBaseVisibilityChangedEto
{
    public Guid ProjectId { get; set; }

    public Guid? TenantId { get; set; }
}

public class HelpDeskKnowledgeBaseVisibilityRefreshJobArgs
{
    public Guid ProjectId { get; set; }

    public Guid? TenantId { get; set; }

    /// <summary>1-based try count. The first queue write leaves this at 1.</summary>
    public int Attempt { get; set; } = 1;
}
