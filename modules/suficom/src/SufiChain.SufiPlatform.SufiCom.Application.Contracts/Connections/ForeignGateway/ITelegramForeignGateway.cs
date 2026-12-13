namespace SufiChain.SufiPlatform.SufiCom.Connections;

/// <summary>
/// Iran-side abstraction over the ForeignHost Telegram TDLib edge. The Iran host is the
/// system of record; this gateway forwards connect / auth / send / disconnect calls to the
/// ForeignHost and reports the resulting auth state back. The ForeignHost never owns Chat
/// sessions or the primary business DB.
/// </summary>
public interface ITelegramForeignGateway
{
    /// <summary>Prepares a TDLib client on the ForeignHost and returns the foreign session key.</summary>
    Task<TelegramGatewayResult> PrepareConnectionAsync(PrepareTelegramConnectionRequest request, CancellationToken cancellationToken = default);

    /// <summary>Submits the phone number to the prepared TDLib client (transitions toward WaitCode).</summary>
    Task<TelegramGatewayResult> SubmitPhoneAsync(PrepareTelegramConnectionRequest request, CancellationToken cancellationToken = default);

    /// <summary>Submits the SMS/login code.</summary>
    Task<TelegramGatewayResult> SubmitCodeAsync(SubmitTelegramCodeRequest request, CancellationToken cancellationToken = default);

    /// <summary>Submits the 2FA cloud password when required.</summary>
    Task<TelegramGatewayResult> SubmitPasswordAsync(SubmitTelegramPasswordRequest request, CancellationToken cancellationToken = default);

    /// <summary>Sends an outbound message through the connection's TDLib client.</summary>
    Task<TelegramGatewayResult> SendOutboundAsync(SendTelegramOutboundRequest request, CancellationToken cancellationToken = default);

    /// <summary>Logs out and wipes the local TDLib session for the connection.</summary>
    Task<TelegramGatewayResult> DisconnectAsync(DisconnectTelegramRequest request, CancellationToken cancellationToken = default);

    /// <summary>Reports the current health/auth state for a connection (used by status callbacks).</summary>
    Task<TelegramGatewayResult> GetHealthAsync(Guid connectionId, CancellationToken cancellationToken = default);
}
