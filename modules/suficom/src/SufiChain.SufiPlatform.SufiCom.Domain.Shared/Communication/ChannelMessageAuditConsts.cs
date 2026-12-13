namespace SufiChain.SufiPlatform.SufiCom.Communication;

/// <summary>
/// Constants for channel message audit entities.
/// </summary>
public static class ChannelMessageAuditConsts
{
    public const int MaxSourceLength = 128;
    public const int MaxCategoryLength = 128;
    public const int MaxRecipientAddressLength = 256;
    public const int MaxRecipientDisplayNameLength = 256;
    public const int MaxTemplateKeyLength = 128;
    public const int MaxCultureLength = 16;
    public const int MaxRenderedSubjectLength = 512;
    public const int MaxRenderedContentLength = 4000;
    public const int MaxProviderCodeLength = 50;
    public const int MaxExternalIdLength = 100;
    public const int MaxFailureReasonLength = 500;
    public const int MaxFailureCodeLength = 64;
    public const int MaxExceptionTypeLength = 256;
    public const int DefaultCleanupBatchSize = 500;
}
