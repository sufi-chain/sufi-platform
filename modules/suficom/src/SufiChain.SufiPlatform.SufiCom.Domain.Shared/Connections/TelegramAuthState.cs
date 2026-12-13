namespace SufiChain.SufiPlatform.SufiCom.Connections;

/// <summary>
/// Lifecycle state of a Telegram user-account connection, mirrored from the ForeignHost TDLib runtime.
/// </summary>
public enum TelegramAuthState
{
    /// <summary>
    /// No TDLib session; the connection has not been prepared or has been disconnected.
    /// </summary>
    Disconnected,

    /// <summary>
    /// ForeignHost has prepared a TDLib client and is waiting for the phone number to be submitted.
    /// </summary>
    WaitPhone,

    /// <summary>
    /// Phone submitted; waiting for the SMS/login code.
    /// </summary>
    WaitCode,

    /// <summary>
    /// Code submitted and 2FA is enabled; waiting for the cloud password.
    /// </summary>
    WaitPassword,

    /// <summary>
    /// Authenticated and ready to send/receive.
    /// </summary>
    Ready,

    /// <summary>
    /// TDLib reported an error (FloodWait, PeerFlood, auth failure, etc.).
    /// </summary>
    Error
}
