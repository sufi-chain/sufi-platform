namespace SufiChain.SufiPlatform.SufiWorks.Settings;

public interface ILiveChatDefaultInboxGuard
{
    Task EnsureSelectableAsync(Guid inboxId);
}
