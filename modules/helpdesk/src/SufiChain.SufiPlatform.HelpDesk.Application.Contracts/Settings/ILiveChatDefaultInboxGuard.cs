namespace SufiChain.SufiPlatform.HelpDesk.Settings;

public interface ILiveChatDefaultInboxGuard
{
    Task EnsureSelectableAsync(Guid inboxId);
}
