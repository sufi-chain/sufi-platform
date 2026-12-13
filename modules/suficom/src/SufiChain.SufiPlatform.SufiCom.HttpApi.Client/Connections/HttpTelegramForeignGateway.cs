using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiCom.Connections;
using Volo.Abp;
using Volo.Abp.Http.Client;

namespace SufiChain.SufiPlatform.SufiCom.Connections;

/// <summary>
/// Relay implementation of <see cref="ITelegramForeignGateway"/>. Calls the ForeignHost through
/// the HttpApi.Client proxy of <see cref="IForeignHostTelegramAppService"/>. TDLib stays on the
/// edge; this type never opens an MTProto session. Direct deployments keep
/// <c>FakeTelegramForeignGateway</c> instead.
/// </summary>
public class HttpTelegramForeignGateway : ITelegramForeignGateway
{
    private const int MaxTransientRetries = 3;

    protected IForeignHostTelegramAppService AppService { get; }
    protected ILogger<HttpTelegramForeignGateway> Logger { get; }

    public HttpTelegramForeignGateway(
        IForeignHostTelegramAppService appService,
        ILogger<HttpTelegramForeignGateway> logger)
    {
        AppService = appService;
        Logger = logger;
    }

    public virtual Task<TelegramGatewayResult> PrepareConnectionAsync(
        PrepareTelegramConnectionRequest request,
        CancellationToken cancellationToken = default)
    {
        return CallAsync(
            () => AppService.PrepareAsync(new ForeignHostPrepareRequest
            {
                ConnectionId = request.ConnectionId,
                TenantId = request.TenantId,
                PhoneNumber = request.PhoneNumber
            }),
            "prepare",
            cancellationToken);
    }

    public virtual Task<TelegramGatewayResult> SubmitPhoneAsync(
        PrepareTelegramConnectionRequest request,
        CancellationToken cancellationToken = default)
    {
        return CallAsync(
            () => AppService.SubmitPhoneAsync(new ForeignHostPrepareRequest
            {
                ConnectionId = request.ConnectionId,
                TenantId = request.TenantId,
                PhoneNumber = request.PhoneNumber
            }),
            "submit-phone",
            cancellationToken);
    }

    public virtual Task<TelegramGatewayResult> SubmitCodeAsync(
        SubmitTelegramCodeRequest request,
        CancellationToken cancellationToken = default)
    {
        return CallAsync(
            () => AppService.SubmitCodeAsync(new ForeignHostCodeRequest
            {
                ConnectionId = request.ConnectionId,
                Code = request.Code
            }),
            "submit-code",
            cancellationToken);
    }

    public virtual Task<TelegramGatewayResult> SubmitPasswordAsync(
        SubmitTelegramPasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        return CallAsync(
            () => AppService.SubmitPasswordAsync(new ForeignHostPasswordRequest
            {
                ConnectionId = request.ConnectionId,
                Password = request.Password
            }),
            "submit-password",
            cancellationToken);
    }

    public virtual Task<TelegramGatewayResult> SendOutboundAsync(
        SendTelegramOutboundRequest request,
        CancellationToken cancellationToken = default)
    {
        return CallAsync(
            () => AppService.SendAsync(new ForeignHostSendRequest
            {
                MessageId = request.MessageId,
                ConnectionId = request.ConnectionId,
                ExternalThreadId = request.ExternalThreadId,
                Body = request.Body,
                ReplyToExternalMessageId = request.ReplyToExternalMessageId,
                Attachments = (request.Attachments ?? new List<TelegramOutboundAttachment>())
                    .Select(attachment => new ForeignHostOutboundAttachment
                    {
                        FileId = attachment.FileId,
                        FileName = attachment.FileName,
                        MimeType = attachment.MimeType,
                        Size = attachment.Size,
                        AccessToken = attachment.AccessToken
                    })
                    .ToList()
            }),
            "send",
            cancellationToken);
    }

    public virtual Task<TelegramGatewayResult> DisconnectAsync(
        DisconnectTelegramRequest request,
        CancellationToken cancellationToken = default)
    {
        return CallAsync(
            () => AppService.DisconnectAsync(new ForeignHostDisconnectRequest
            {
                ConnectionId = request.ConnectionId
            }),
            "disconnect",
            cancellationToken);
    }

    public virtual Task<TelegramGatewayResult> GetHealthAsync(
        Guid connectionId,
        CancellationToken cancellationToken = default)
    {
        return CallAsync(
            () => AppService.GetHealthAsync(new ForeignHostHealthRequest
            {
                ConnectionId = connectionId
            }),
            "health",
            cancellationToken);
    }

    protected virtual async Task<TelegramGatewayResult> CallAsync(
        Func<Task<ForeignHostResult>> action,
        string operation,
        CancellationToken cancellationToken)
    {
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                var result = await action();
                if (result == null)
                {
                    return Failed("ForeignHost returned an empty body.", "ForeignHostEmptyBody");
                }

                return Map(result);
            }
            catch (AbpRemoteCallException ex) when (IsBusinessError(ex))
            {
                Logger.LogWarning(
                    "ForeignHost {Operation} returned business error {Status}",
                    operation,
                    ex.HttpStatusCode);
                return Failed($"ForeignHost responded {ex.HttpStatusCode}.", "ForeignHostHttpError");
            }
            catch (Exception ex) when (ex is not OperationCanceledException && IsTransient(ex) && attempt < MaxTransientRetries)
            {
                Logger.LogWarning(
                    ex,
                    "ForeignHost {Operation} failed transiently on attempt {Attempt}",
                    operation,
                    attempt + 1);
                await Task.Delay(TimeSpan.FromMilliseconds(200 * Math.Pow(2, attempt)), cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                Logger.LogError(ex, "ForeignHost {Operation} failed", operation);
                return Failed(ex.Message, "ForeignHostUnavailable");
            }
        }
    }

    protected virtual bool IsBusinessError(AbpRemoteCallException exception) =>
        exception.HttpStatusCode >= 400 && exception.HttpStatusCode < 500;

    protected virtual bool IsTransient(Exception exception)
    {
        if (exception is AbpRemoteCallException remote)
        {
            return remote.HttpStatusCode >= 500 || remote.HttpStatusCode == 0;
        }

        return exception is HttpRequestException or TaskCanceledException;
    }

    protected virtual TelegramGatewayResult Map(ForeignHostResult result)
    {
        Enum.TryParse<TelegramAuthState>(result.AuthState, ignoreCase: true, out var state);
        return new TelegramGatewayResult
        {
            Succeeded = result.Succeeded,
            ForeignSessionKey = result.ForeignSessionKey,
            AuthState = state,
            ExternalMessageId = result.ExternalMessageId,
            ErrorCode = result.ErrorCode,
            FloodWaitUntil = result.FloodWaitUntil,
            SpamRestricted = result.SpamRestricted,
            FailureReason = result.FailureReason,
            SessionWiped = result.SessionWiped
        };
    }

    protected virtual TelegramGatewayResult Failed(string reason, string? code = null)
    {
        return new TelegramGatewayResult
        {
            Succeeded = false,
            AuthState = TelegramAuthState.Error,
            ErrorCode = code,
            FailureReason = reason
        };
    }
}
