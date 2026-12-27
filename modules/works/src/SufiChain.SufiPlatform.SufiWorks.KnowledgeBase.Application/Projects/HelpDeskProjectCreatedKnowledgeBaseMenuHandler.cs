using SufiChain.SufiPlatform.SufiWorks.Projects;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Projects;

public class HelpDeskProjectCreatedKnowledgeBaseMenuHandler :
    IDistributedEventHandler<HelpDeskProjectCreatedEto>,
    ITransientDependency
{
    private readonly KnowledgeBaseProjectMenuInitializer _initializer;

    public HelpDeskProjectCreatedKnowledgeBaseMenuHandler(KnowledgeBaseProjectMenuInitializer initializer)
    {
        _initializer = initializer;
    }

    [UnitOfWork]
    public virtual Task HandleEventAsync(HelpDeskProjectCreatedEto eventData)
        => _initializer.EnsureDefaultMenuAsync(eventData.ProjectId, eventData.Name, eventData.TenantId);
}
