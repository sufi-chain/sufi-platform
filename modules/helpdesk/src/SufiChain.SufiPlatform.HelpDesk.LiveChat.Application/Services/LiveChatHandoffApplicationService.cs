using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Ai;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Handoff;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Inboxes;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Repositories;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Sessions;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Ticketing;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Services;

/// <summary>
/// Application-layer handoff service that resolves AI workspace ids through the
/// HelpDesk hooshvare connector before delegating to the domain handoff manager.
/// </summary>
public class LiveChatHandoffApplicationService : LiveChatHandoffService, ITransientDependency
{
    private readonly ILiveChatInboxAiBindingResolver _aiBindingResolver;
    private readonly IRepository<LiveChatSessionProfile, Guid> _sessionRepository;
    private readonly LiveChatAutoTicketOnClose _autoTicket;

    public LiveChatHandoffApplicationService(
        LiveChatHandoffManager handoffManager,
        IRepository<LiveChatSessionProfile, Guid> sessionRepository,
        ILiveChatInboxConfigRepository inboxRepository,
        ILiveChatInboxAiBindingResolver aiBindingResolver,
        ILiveChatTicketBridge ticketBridge,
        ILogger<LiveChatHandoffApplicationService> logger)
        : base(handoffManager, sessionRepository, inboxRepository)
    {
        _aiBindingResolver = aiBindingResolver;
        _sessionRepository = sessionRepository;
        _autoTicket = new LiveChatAutoTicketOnClose(ticketBridge, logger);
    }

    protected override async Task OnSessionClosedWithAutoTicketAsync(
        LiveChatSessionProfile profile,
        LiveChatInboxConfig inbox,
        Guid? actorUserId,
        CancellationToken cancellationToken)
    {
        if (!LiveChatAutoTicketOnClose.ShouldCreate(inbox.AutoCreateTicketOnClose))
        {
            return;
        }

        await _autoTicket.TryAsync(profile, cancellationToken);
        if (profile.ExtraProperties.ContainsKey(LiveChatAutoTicketOnClose.TicketIdKey))
        {
            await _sessionRepository.UpdateAsync(profile, autoSave: true, cancellationToken: cancellationToken);
        }
    }

    public override async Task<LiveChatSessionProfile> TransferToAiAsync(
        Guid sessionProfileId,
        Guid? workspaceId = null,
        Guid? actorUserId = null,
        CancellationToken cancellationToken = default)
    {
        if (!workspaceId.HasValue || workspaceId == Guid.Empty)
        {
            var profile = await GetSessionAsync(sessionProfileId, cancellationToken);
            var inbox = await GetInboxAsync(profile.InboxId, cancellationToken);
            var binding = await _aiBindingResolver.ResolveAsync(
                inbox.ProjectId,
                inbox.DefaultAiHooshvareId,
                cancellationToken);

            workspaceId = binding.IsReady ? binding.WorkspaceId : null;
        }

        return await base.TransferToAiAsync(sessionProfileId, workspaceId, actorUserId, cancellationToken);
    }
}
