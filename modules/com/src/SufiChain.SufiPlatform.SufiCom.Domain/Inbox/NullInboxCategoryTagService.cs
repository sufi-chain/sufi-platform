using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCom.Inbox;

[Dependency(TryRegister = true)]
[ExposeServices(typeof(IInboxCategoryTagService))]
public class NullInboxCategoryTagService : IInboxCategoryTagService, ITransientDependency
{
    public virtual Task EnsureCategoryAsync(string category)
    {
        return Task.CompletedTask;
    }

    public virtual Task LinkCategoryAsync(Guid notificationId, string category)
    {
        return Task.CompletedTask;
    }
}
