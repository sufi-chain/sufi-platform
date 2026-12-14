using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiCom.Connections;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCom.Application.Connections;

/// <summary>
/// In-process fake of <see cref="ITelegramForeignGateway"/> used when the real ForeignHost
/// HTTP edge is not configured (Phase 2 testing, local development). Produces deterministic
/// auth-state transitions (WaitPhone -&gt; WaitCode -&gt; Ready) and echoes outbound ids.
/// </summary>
public class FakeTelegramForeignGateway : ITelegramForeignGateway, ISingletonDependency
{
    private readonly Dictionary<Guid, TelegramAuthState> _states = new();
    private readonly ILogger<FakeTelegramForeignGateway> _logger;

    public FakeTelegramForeignGateway(ILogger<FakeTelegramForeignGateway> logger)
    {
        _logger = logger;
    }

    public Task<TelegramGatewayResult> PrepareConnectionAsync(PrepareTelegramConnectionRequest request, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("FakeTelegramForeignGateway.PrepareConnectionAsync {ConnectionId}", request.ConnectionId);
        _states[request.ConnectionId] = TelegramAuthState.WaitPhone;
        var foreignSessionKey = $"fake-{request.ConnectionId:N}";
        return Task.FromResult(new TelegramGatewayResult
        {
            Succeeded = true,
            AuthState = TelegramAuthState.WaitPhone,
            ForeignSessionKey = foreignSessionKey
        });
    }

    public Task<TelegramGatewayResult> SubmitPhoneAsync(PrepareTelegramConnectionRequest request, CancellationToken cancellationToken = default)
    {
        _states[request.ConnectionId] = TelegramAuthState.WaitCode;
        return Task.FromResult(Success(TelegramAuthState.WaitCode));
    }

    public Task<TelegramGatewayResult> SubmitCodeAsync(SubmitTelegramCodeRequest request, CancellationToken cancellationToken = default)
    {
        _states[request.ConnectionId] = TelegramAuthState.Ready;
        return Task.FromResult(Success(TelegramAuthState.Ready));
    }

    public Task<TelegramGatewayResult> SubmitPasswordAsync(SubmitTelegramPasswordRequest request, CancellationToken cancellationToken = default)
    {
        _states[request.ConnectionId] = TelegramAuthState.Ready;
        return Task.FromResult(Success(TelegramAuthState.Ready));
    }

    public Task<TelegramGatewayResult> SendOutboundAsync(SendTelegramOutboundRequest request, CancellationToken cancellationToken = default)
    {
        if (!_states.TryGetValue(request.ConnectionId, out var state) || state != TelegramAuthState.Ready)
        {
            return Task.FromResult(Failed(TelegramAuthState.Error, "Connection not ready", "NOT_READY"));
        }

        // Deterministic synthetic id. When attachments ride along, fold a short per-attachment
        // suffix in so callers can assert that the gateway observed the media references without
        // depending on randomness. Kept under ChannelConsts.MaxExternalIdLength.
        var hasAttachments = request.Attachments != null && request.Attachments.Count > 0;
        string externalMessageId;
        if (hasAttachments)
        {
            // "tg-out-" + attachment count suffix keeps the id deterministic and short.
            externalMessageId = $"tg-out-att{request.Attachments!.Count}-{request.ConnectionId:N}".Substring(0, 24);
        }
        else
        {
            externalMessageId = $"tg-out-{Guid.NewGuid():N}".Substring(0, 24);
        }

        return Task.FromResult(Success(TelegramAuthState.Ready, externalMessageId: externalMessageId));
    }

    public Task<TelegramGatewayResult> DisconnectAsync(DisconnectTelegramRequest request, CancellationToken cancellationToken = default)
    {
        _states.Remove(request.ConnectionId);
        return Task.FromResult(Success(TelegramAuthState.Disconnected));
    }

    public Task<TelegramGatewayResult> GetHealthAsync(Guid connectionId, CancellationToken cancellationToken = default)
    {
        var state = _states.TryGetValue(connectionId, out var s) ? s : TelegramAuthState.Disconnected;
        return Task.FromResult(Success(state));
    }

    private static TelegramGatewayResult Success(TelegramAuthState state, string? externalMessageId = null, string? foreignSessionKey = null)
    {
        return new TelegramGatewayResult
        {
            Succeeded = true,
            AuthState = state,
            ExternalMessageId = externalMessageId,
            ForeignSessionKey = foreignSessionKey
        };
    }

    private static TelegramGatewayResult Failed(TelegramAuthState state, string reason, string? code = null)
    {
        return new TelegramGatewayResult
        {
            Succeeded = false,
            AuthState = state,
            FailureReason = reason,
            ErrorCode = code
        };
    }
}
