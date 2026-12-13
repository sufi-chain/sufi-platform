using SufiChain.SufiPlatform.HelpDesk.LiveChat.Repositories;
using SufiChain.SufiPlatform.HelpDesk.Settings;
using Volo.Abp;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Inboxes;

public class LiveChatDefaultInboxGuard : ILiveChatDefaultInboxGuard, ITransientDependency
{
    private readonly ILiveChatInboxConfigRepository _repository;

    public LiveChatDefaultInboxGuard(ILiveChatInboxConfigRepository repository)
    {
        _repository = repository;
    }

    public virtual async Task EnsureSelectableAsync(Guid inboxId)
    {
        var inbox = await _repository.FindAsync(inboxId);
        var reason = LiveChatDefaultInboxRules.Reject(
            inbox != null,
            inbox?.IsActive == true,
            inbox?.AllowAnonymous == true,
            inbox != null && !string.IsNullOrWhiteSpace(inbox.EmbedToken));
        if (reason != null)
        {
            throw new BusinessException(reason);
        }
    }
}
