using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Sessions;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Ticketing;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Services;

/// <summary>
/// Creates one ticket when a session closes with AutoCreateTicketOnClose.
/// A missing ticketing module or a ticket error leaves the close successful.
/// </summary>
public sealed class LiveChatAutoTicketOnClose
{
    public const string TicketIdKey = "LiveChat.AutoCreatedTicketId";

    private readonly ILiveChatTicketBridge _bridge;
    private readonly ILogger _logger;

    public LiveChatAutoTicketOnClose(ILiveChatTicketBridge bridge, ILogger logger)
    {
        _bridge = bridge;
        _logger = logger;
    }

    public static bool ShouldCreate(bool autoCreateTicketOnClose) => autoCreateTicketOnClose;

    public async Task TryAsync(LiveChatSessionProfile profile, CancellationToken cancellationToken = default)
    {
        if (profile.ExtraProperties.TryGetValue(TicketIdKey, out var linked) && linked is Guid)
        {
            return;
        }

        if (!_bridge.IsAvailable)
        {
            _logger.LogInformation(
                "LiveChat close skipped auto-ticket because ticketing is not available. SessionProfileId={SessionProfileId}",
                profile.Id);
            return;
        }

        try
        {
            var result = await _bridge.CreateFromChatAsync(
                new CreateTicketFromChatRequest
                {
                    SessionProfileId = profile.Id,
                    ChatSessionId = profile.ChatSessionId,
                    ProjectId = profile.ProjectId,
                    TenantId = profile.TenantId,
                    VisitorDisplayName = profile.VisitorDisplayName,
                    IsAnonymous = profile.IsAnonymous,
                    Subject = profile.VisitorDisplayName
                },
                cancellationToken);

            if (result.Created && result.TicketId is Guid ticketId && ticketId != Guid.Empty)
            {
                profile.ExtraProperties[TicketIdKey] = ticketId;
            }
        }
        catch (Exception exception)
        {
            _logger.LogWarning(
                exception,
                "LiveChat auto-ticket on close failed. The session stays closed. SessionProfileId={SessionProfileId}",
                profile.Id);
        }
    }
}
