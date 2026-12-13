namespace SufiChain.SufiPlatform.SufiCom;

/// <summary>
/// Constants for Communication module
/// </summary>
public static class SufiComConsts
{
    /// <summary>
    /// Maximum phone number length
    /// </summary>
    public const int MaxPhoneNumberLength = 20;
    
    /// <summary>
    /// Maximum SMS content length
    /// </summary>
    public const int MaxSmsContentLength = 1000;
    
    /// <summary>
    /// Maximum voice call content length (TTS text)
    /// </summary>
    public const int MaxVoiceCallContentLength = 500;
    
    /// <summary>
    /// Maximum template key length
    /// </summary>
    public const int MaxTemplateKeyLength = 128;
    
    /// <summary>
    /// Maximum provider code length
    /// </summary>
    public const int MaxProviderCodeLength = 50;
    
    /// <summary>
    /// Maximum external message ID length
    /// </summary>
    public const int MaxExternalIdLength = 100;
    
    /// <summary>
    /// Maximum failure reason length
    /// </summary>
    public const int MaxFailureReasonLength = 500;
    
    /// <summary>
    /// Default message retention days
    /// </summary>
    public const int DefaultMessageRetentionDays = 90;
}
