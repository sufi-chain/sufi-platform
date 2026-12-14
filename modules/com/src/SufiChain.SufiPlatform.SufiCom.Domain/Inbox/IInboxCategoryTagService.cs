namespace SufiChain.SufiPlatform.SufiCom.Inbox;

public interface IInboxCategoryTagService
{
    Task EnsureCategoryAsync(string category);

    Task LinkCategoryAsync(Guid notificationId, string category);
}
