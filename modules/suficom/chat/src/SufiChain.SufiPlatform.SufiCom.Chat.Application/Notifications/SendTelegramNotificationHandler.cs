using System.Linq;
using SufiChain.SufiPlatform.SufiCom.Channels;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiPlatform.SufiCom.Communication;
using SufiChain.SufiPlatform.SufiCom.Communication.Repositories;
using SufiChain.SufiPlatform.SufiCom.Notifications;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Notifications;

/// <summary>
/// Delivers a composer Telegram body only when the contact already has a chat thread.
/// A missing thread is an audit skip. This handler does not open a new Telegram chat.
/// </summary>
public class SendTelegramNotificationHandler :
    IDistributedEventHandler<SendTelegramNotificationEto>,
    ITransientDependency
{
    public const string MissingThreadReason = "No existing Telegram conversation for this contact.";

    private readonly ICurrentTenant _currentTenant;
    private readonly IChatSessionRepository _sessions;
    private readonly ChatMessageManager _messages;
    private readonly ChatOutboundMessageDispatcher _dispatcher;
    private readonly ChannelMessageAuditManager _auditManager;
    private readonly IChannelMessageAuditRepository _audits;

    public SendTelegramNotificationHandler(
        ICurrentTenant currentTenant,
        IChatSessionRepository sessions,
        ChatMessageManager messages,
        ChatOutboundMessageDispatcher dispatcher,
        ChannelMessageAuditManager auditManager,
        IChannelMessageAuditRepository audits)
    {
        _currentTenant = currentTenant;
        _sessions = sessions;
        _messages = messages;
        _dispatcher = dispatcher;
        _auditManager = auditManager;
        _audits = audits;
    }

    public virtual async Task HandleEventAsync(SendTelegramNotificationEto eventData)
    {
        var address = eventData.TelegramUserId?.Trim();
        if (string.IsNullOrEmpty(address) || string.IsNullOrWhiteSpace(eventData.Body))
        {
            return;
        }

        using (_currentTenant.Change(eventData.TenantId))
        {
            var existing = await _audits.GetListAsync(audit =>
                audit.NotificationId == eventData.NotificationId &&
                audit.Channel == NotificationChannels.Telegram &&
                audit.RecipientAddress == address);
            if (existing.Count > 0)
            {
                return;
            }

            var session = await _sessions.FindTelegramSessionAsync(
                eventData.TenantId,
                eventData.ContactId,
                address);
            if (session == null)
            {
                await SkipAsync(eventData, address, MissingThreadReason, "TelegramThreadMissing");
                return;
            }

            try
            {
                var message = await _messages.SendAsync(
                    session,
                    eventData.Body,
                    ChatMessageSenderKind.Operator,
                    isAuthorizedOperator: true);
                var result = await _dispatcher.TryDispatchAsync(session, message);
                if (!result.Succeeded)
                {
                    await SkipAsync(
                        eventData,
                        address,
                        string.IsNullOrWhiteSpace(result.FailureReason)
                            ? "Telegram send was not accepted."
                            : result.FailureReason,
                        "TelegramSendRejected");
                    return;
                }
            }
            catch (BusinessException ex)
            {
                await SkipAsync(eventData, address, ex.Code ?? ex.Message, ex.Code);
                return;
            }

            await _auditManager.CreateDeliveredAsync(
                eventData.NotificationId,
                NotificationChannels.Telegram,
                eventData.TenantId,
                recipientAddress: address,
                recipientDisplayName: eventData.DisplayName,
                source: eventData.Source,
                category: eventData.Category,
                renderedContent: eventData.Body);
        }
    }

    private Task SkipAsync(SendTelegramNotificationEto eventData, string address, string reason, string? failureCode)
    {
        return _auditManager.CreateSkippedAsync(
            eventData.NotificationId,
            NotificationChannels.Telegram,
            reason,
            eventData.TenantId,
            address,
            eventData.Source,
            eventData.Category,
            failureCode);
    }
}
