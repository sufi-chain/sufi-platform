namespace SufiChain.SufiPlatform.SufiCom.Communication;

/// <summary>
/// Message type discriminator for unified log viewing
/// </summary>
public enum MessageType
{
    /// <summary>
    /// SMS message
    /// </summary>
    Sms = 1,
    
    /// <summary>
    /// Voice call message
    /// </summary>
    Voice = 2,
    
    /// <summary>
    /// Email message (future)
    /// </summary>
    Email = 3,
    
    /// <summary>
    /// Telegram message (future)
    /// </summary>
    Telegram = 4,
    
    /// <summary>
    /// Push notification (future)
    /// </summary>
    Push = 5,

    /// <summary>
    /// In-app inbox notification
    /// </summary>
    InApp = 6
}

