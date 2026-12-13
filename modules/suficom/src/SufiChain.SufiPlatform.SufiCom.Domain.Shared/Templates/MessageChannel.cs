namespace SufiChain.SufiPlatform.SufiCom.Templates;

/// <summary>
/// Message channel types for template targeting
/// </summary>
public enum MessageChannel
{
    /// <summary>
    /// SMS text messages
    /// </summary>
    SMS = 1,
    
    /// <summary>
    /// Email messages
    /// </summary>
    Email = 2,
    
    /// <summary>
    /// Telegram messages
    /// </summary>
    Telegram = 3,
    
    /// <summary>
    /// Voice call messages
    /// </summary>
    Voice = 4,
    
    /// <summary>
    /// Push notifications
    /// </summary>
    Push = 5
}

