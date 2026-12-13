using System;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCom.Inbox;

/// <summary>
/// No-op real-time notifier used when no push transport (e.g. SignalR) is registered.
/// </summary>
[Dependency(TryRegister = true)]
public class NullInboxRealTimeNotifier : IInboxRealTimeNotifier, ITransientDependency
{
    public Task NotifyAsync(InboxNotification notification, long unreadCount)
    {
        return Task.CompletedTask;
    }

    public Task NotifyUnreadCountAsync(Guid userId, long unreadCount)
    {
        return Task.CompletedTask;
    }
}
