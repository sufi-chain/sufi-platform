using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiCom;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiPlatform.SufiCom.Chat.Settings;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Messages;

/// <summary>
/// Warns when an assistant conversation accepts a visitor or operator message and no assistant
/// reply is stored before <see cref="ChatSettingNames.Ai.ResponseWaitSeconds"/>. The tenant
/// outbox can stall without the turn handler ever logging, so this watch is independent of that handler.
/// </summary>
public class ChatAssistantReplyWatchdog : ITransientDependency
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IHostApplicationLifetime? _applicationLifetime;
    private readonly ISettingProvider _settingProvider;
    private readonly IChatMessageRepository _messageRepository;
    private readonly ICurrentTenant _currentTenant;
    private readonly IUnitOfWorkManager _unitOfWorkManager;
    private readonly ILogger<ChatAssistantReplyWatchdog> _logger;

    public ChatAssistantReplyWatchdog(
        IServiceScopeFactory scopeFactory,
        IServiceProvider serviceProvider,
        ISettingProvider settingProvider,
        IChatMessageRepository messageRepository,
        ICurrentTenant currentTenant,
        IUnitOfWorkManager unitOfWorkManager,
        ILogger<ChatAssistantReplyWatchdog> logger)
    {
        _scopeFactory = scopeFactory;
        _applicationLifetime = serviceProvider.GetService<IHostApplicationLifetime>();
        _settingProvider = settingProvider;
        _messageRepository = messageRepository;
        _currentTenant = currentTenant;
        _unitOfWorkManager = unitOfWorkManager;
        _logger = logger;
    }

    public virtual async Task ArmAsync(ChatSession session, ChatMessage message)
    {
        if (session.ConversationKind != ConversationKind.Assistant || message.IsInternal)
        {
            return;
        }

        if (message.SenderKind is not (ChatMessageSenderKind.Visitor or ChatMessageSenderKind.Operator))
        {
            return;
        }

        int seconds;
        try
        {
            seconds = ChatAiResponseWait.ResolveSeconds(
                await _settingProvider.GetOrNullAsync(ChatSettingNames.Ai.ResponseWaitSeconds));
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Assistant reply watchdog could not read the wait setting. Using the default.");
            seconds = ChatAiResponseWait.DefaultSeconds;
        }

        if (_applicationLifetime == null)
        {
            return;
        }

        var tenantId = session.TenantId;
        var sessionId = session.Id;
        var messageId = message.Id;
        var sentAt = message.CreationTime;
        _ = ObserveAsync(tenantId, sessionId, messageId, sentAt, seconds);
    }

    /// <summary>
    /// Returns true when the session still has no assistant reply at or after <paramref name="sentAt"/>.
    /// </summary>
    public virtual async Task<bool> LogIfUnansweredAsync(
        Guid? tenantId,
        Guid sessionId,
        Guid userMessageId,
        DateTime sentAt,
        int waitSeconds,
        CancellationToken cancellationToken = default)
    {
        using (_currentTenant.Change(tenantId))
        {
            if (_unitOfWorkManager.Current != null)
            {
                return await QueryUnansweredAsync(
                    sessionId, userMessageId, sentAt, waitSeconds, tenantId, cancellationToken);
            }

            using var unitOfWork = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: false);
            var unanswered = await QueryUnansweredAsync(
                sessionId, userMessageId, sentAt, waitSeconds, tenantId, cancellationToken);
            await unitOfWork.CompleteAsync(cancellationToken);
            return unanswered;
        }
    }

    protected virtual async Task<bool> QueryUnansweredAsync(
        Guid sessionId,
        Guid userMessageId,
        DateTime sentAt,
        int waitSeconds,
        Guid? tenantId,
        CancellationToken cancellationToken)
    {
        var messages = await _messageRepository.GetListBySessionAsync(
            sessionId,
            includeInternal: false,
            skipCount: 0,
            maxResultCount: 50,
            cancellationToken: cancellationToken);

        var answered = messages.Any(item =>
            item.Id != userMessageId &&
            item.SenderKind == ChatMessageSenderKind.Assistant &&
            item.CreationTime >= sentAt);

        if (!answered)
        {
            _logger.LogWarning(
                "Assistant chat produced no reply within {WaitSeconds} seconds. SessionId={SessionId} TenantId={TenantId} UserMessageId={UserMessageId}",
                waitSeconds,
                sessionId,
                tenantId,
                userMessageId);
        }

        return !answered;
    }

    private async Task ObserveAsync(
        Guid? tenantId,
        Guid sessionId,
        Guid userMessageId,
        DateTime sentAt,
        int waitSeconds)
    {
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(_applicationLifetime!.ApplicationStopping);
            await Task.Delay(TimeSpan.FromSeconds(waitSeconds), timeout.Token);

            using var scope = _scopeFactory.CreateScope();
            var watchdog = scope.ServiceProvider.GetRequiredService<ChatAssistantReplyWatchdog>();
            await watchdog.LogIfUnansweredAsync(tenantId, sessionId, userMessageId, sentAt, waitSeconds);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            _logger.LogDebug(
                ex,
                "Assistant reply watchdog stopped. SessionId={SessionId} UserMessageId={UserMessageId}",
                sessionId,
                userMessageId);
        }
    }
}
